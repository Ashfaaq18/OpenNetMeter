using System;
using System.Globalization;
using System.Threading.Tasks;
using OpenNetMeter.Localization;
using OpenNetMeter.Models;
using OpenNetMeter.Utilities;

namespace OpenNetMeter.ViewModels;

/// <summary>
/// The highest alert already shown, and the period and network it was shown for. Persisted, so restarting the app
/// doesn't repeat an alert.
/// </summary>
internal readonly record struct UsageLimitAlertRecord(string Key, UsageLimitLevel Level);

/// <summary>What the UI shows about the limit.</summary>
/// <param name="StatusText">The Settings page's line; empty while the limit is off.</param>
/// <param name="WarningText">Set only from the early warning on, and only while the limited network is the connected one.</param>
internal sealed record UsageLimitState(UsageLimitLevel Level, string StatusText, string WarningText)
{
    public static readonly UsageLimitState Off = new(UsageLimitLevel.None, string.Empty, string.Empty);
}

/// <summary>A notification to show. Raised once per level, network and period.</summary>
/// <param name="Title">First line.</param>
/// <param name="Message">Text below it.</param>
/// <param name="IsLimitReached">The limit itself, rather than its early warning.</param>
public sealed record UsageLimitAlert(string Title, string Message, bool IsLimitReached);

/// <summary>
/// Counts one network's usage in the current period against the usage limit. The persisted usage is read once (at
/// startup, when the network or period changes, at the start of a new period); from then on every Summary flush that
/// happens while that network is connected is added to it, and the total simply holds while another one is. Like the
/// mini widget it follows <see cref="SummaryViewModel.Flushed"/>, so it works with the main window hidden.
/// UI thread only, apart from the read itself.
/// </summary>
internal sealed class UsageLimitMonitor : IDisposable
{
    /// <summary>Flushes (one per second) to wait after a failed read before trying again.</summary>
    internal const int ReadRetryFlushes = 60;

    private readonly SummaryViewModel summary;
    private readonly Func<string, DateTime, DateTime, (long download, long upload)?> readTotals;
    private readonly Func<DateTime> getToday;
    private readonly Action<Action> postToUi;
    private readonly Action<UsageLimitAlertRecord> saveAlertRecord;
    private UsageLimitAlertRecord alertRecord;
    private UsageLimit? limit;
    private DateTime periodStart;
    private long persistedBytes;
    private long liveBytes;
    // False until the persisted usage has been read: the total means nothing yet, so nothing is judged by it.
    private bool isTotalKnown;
    private int flushesUntilRetry;
    private int readStamp;
    // The limit was changed: if usage is now below a level that was already alerted, that alert is due again later.
    private bool rearmBelowCurrentLevel;
    private bool disposed;

    public UsageLimitMonitor(
        SummaryViewModel summary,
        Func<string, DateTime, DateTime, (long download, long upload)?> readTotals,
        Func<DateTime> getToday,
        Action<Action> postToUi,
        UsageLimitAlertRecord alertRecord,
        Action<UsageLimitAlertRecord> saveAlertRecord)
    {
        this.summary = summary;
        this.readTotals = readTotals;
        this.getToday = getToday;
        this.postToUi = postToUi;
        this.alertRecord = alertRecord;
        this.saveAlertRecord = saveAlertRecord;
        summary.Flushed += OnFlushed;
    }

    public UsageLimitState State { get; private set; } = UsageLimitState.Off;

    public event Action<UsageLimitState>? StateChanged;
    public event Action<UsageLimitAlert>? AlertRaised;

    /// <summary>Completes once the latest read's result has been handed to the UI thread. For tests.</summary>
    internal Task PendingRead { get; private set; } = Task.CompletedTask;

    public void Dispose()
    {
        disposed = true;
        summary.Flushed -= OnFlushed;
    }

    /// <summary>
    /// Applies the limit from Settings. The alerts it may lead to wait for the next flush. The usage is only read again
    /// when a different network or period is to be counted, not when just the amount changed.
    /// </summary>
    public void Configure(UsageLimit newLimit)
    {
        var old = limit;
        if (newLimit == old)
            return;

        limit = newLimit;
        if (!newLimit.IsActive)
        {
            // Drops a read that is still running.
            readStamp++;
            isTotalKnown = false;
        }
        else
        {
            // Not on the first call: that is the saved limit being loaded, not the user changing it.
            rearmBelowCurrentLevel |= old != null;

            if (old is not { IsActive: true } ||
                old.Profile != newLimit.Profile ||
                newLimit.GetPeriodStart(getToday()) != periodStart)
            {
                StartRead();
            }
        }

        PublishState();
    }

    /// <summary>The usage history was deleted: count from zero again, and alert again.</summary>
    public void OnHistoryDeleted()
    {
        SetAlertRecord(default);
        if (limit is not { IsActive: true })
            return;

        StartRead();
        PublishState();
    }

    /// <summary>Rebuilds the texts after the app's language changed.</summary>
    public void RefreshLanguage() => PublishState();

    private void OnFlushed(object? sender, EventArgs e)
    {
        if (limit is not { IsActive: true } active)
            return;

        if (active.GetPeriodStart(getToday()) != periodStart)
            StartRead();
        else if (flushesUntilRetry > 0 && --flushesUntilRetry == 0)
            StartRead();

        if (IsLimitedNetworkConnected(active))
            liveBytes += summary.LastFlushBytes;

        RaiseDueAlert(active);
        PublishState();
    }

    private bool IsLimitedNetworkConnected(UsageLimit active) =>
        string.Equals(summary.ActiveAdapterName, active.Profile, StringComparison.Ordinal);

    private void StartRead()
    {
        if (limit is not { } active)
            return;

        var stamp = ++readStamp;
        var today = getToday().Date;
        var from = active.GetPeriodStart(today);
        periodStart = from;
        persistedBytes = 0;
        liveBytes = 0;
        isTotalKnown = false;
        flushesUntilRetry = 0;

        PendingRead = Task.Run(() =>
        {
            (long download, long upload)? totals;
            try
            {
                totals = readTotals(active.Profile, from, today);
            }
            catch (Exception ex)
            {
                EventLogger.Error("Failed to read usage for the usage limit", ex);
                totals = null;
            }

            postToUi(() => ApplyRead(stamp, totals));
        });
    }

    private void ApplyRead(int stamp, (long download, long upload)? totals)
    {
        if (disposed || stamp != readStamp)
            return;

        if (totals is not { } read)
        {
            // Taking a failed read for "nothing used" would silently disable the limit until the next period.
            flushesUntilRetry = ReadRetryFlushes;
            return;
        }

        persistedBytes = read.download + read.upload;
        isTotalKnown = true;
        PublishState();
    }

    private long UsedBytes => persistedBytes + liveBytes;

    private void RaiseDueAlert(UsageLimit active)
    {
        if (!isTotalKnown)
            return;

        var level = active.GetLevel(UsedBytes);
        var key = string.Create(CultureInfo.InvariantCulture, $"{active.Period}|{periodStart:yyyy-MM-dd}|{active.Profile}");
        var alerted = alertRecord.Key == key ? alertRecord.Level : UsageLimitLevel.None;

        if (rearmBelowCurrentLevel)
        {
            rearmBelowCurrentLevel = false;
            if (alerted > level)
            {
                alerted = level;
                SetAlertRecord(new UsageLimitAlertRecord(key, level));
            }
        }

        if (level <= alerted)
            return;

        // Recorded first, so whatever happens to the notification it isn't repeated every second.
        SetAlertRecord(new UsageLimitAlertRecord(key, level));
        AlertRaised?.Invoke(new UsageLimitAlert(
            LevelText(active, level),
            Localizer.Format(Strings.Format_LabelValue, active.Profile, UsageText(active)),
            level == UsageLimitLevel.Reached));
    }

    private void SetAlertRecord(UsageLimitAlertRecord record)
    {
        if (alertRecord == record)
            return;

        alertRecord = record;
        saveAlertRecord(record);
    }

    private void PublishState()
    {
        var state = BuildState();
        if (state == State)
            return;

        State = state;
        StateChanged?.Invoke(state);
    }

    private UsageLimitState BuildState()
    {
        if (limit is not { Enabled: true } active)
            return UsageLimitState.Off;

        if (!active.IsActive)
            return new UsageLimitState(UsageLimitLevel.None, Strings.UsageLimit_ChooseNetwork, string.Empty);

        if (!isTotalKnown)
            return new UsageLimitState(UsageLimitLevel.None, Strings.UsageLimit_Reading, string.Empty);

        var level = active.GetLevel(UsedBytes);
        var warning = level != UsageLimitLevel.None && IsLimitedNetworkConnected(active)
            ? Localizer.Format(Strings.Format_LabelValue, LevelText(active, level), AmountText(active))
            : string.Empty;
        return new UsageLimitState(level, UsageText(active), warning);
    }

    private string LevelText(UsageLimit active, UsageLimitLevel level) =>
        level == UsageLimitLevel.Reached
            ? Strings.UsageLimit_Reached
            : Localizer.Format(Strings.UsageLimit_AtPercent, (int)(UsedBytes * 100.0 / active.LimitBytes));

    /// <summary>For example "40 GB of 50 GB", in the limit's own units.</summary>
    private string AmountText(UsageLimit active)
    {
        var isMegabytes = active.Unit == UsageLimit.UnitMegabytes;
        var used = ByteSizeFormatter.FormatBytes(UsedBytes, active.DecimalUnits, isMegabytes ? "MB" : "GB");
        return Localizer.Format(Strings.UsageLimit_Amount, used, $"{active.Amount:0.##} {(isMegabytes ? "MB" : "GB")}");
    }

    private string UsageText(UsageLimit active)
    {
        var amount = AmountText(active);
        if (active.Period == UsageLimit.PeriodDaily)
            return Localizer.Format(Strings.UsageLimit_UsedToday, amount);

        var nextReset = DisplayDateFormat.DayMonth(active.GetNextReset(periodStart));
        return active.ResetDay == 1
            ? Localizer.Format(Strings.UsageLimit_UsedThisMonth, amount, nextReset)
            : Localizer.Format(Strings.UsageLimit_UsedSince, amount, DisplayDateFormat.DayMonth(periodStart), nextReset);
    }
}
