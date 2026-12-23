using System;

namespace OpenNetMeter.Models;

/// <summary>How far usage has got towards the limit. Ordered, so a higher value is a later alert.</summary>
internal enum UsageLimitLevel
{
    None = 0,
    Warning = 1,
    Reached = 2
}

/// <summary>
/// The rules of the usage limit: how much data it is, when its period starts and which alert is due. The values come
/// from settings.json, so <see cref="Create"/> puts hand-edited ones back in range.
/// </summary>
internal sealed record UsageLimit
{
    public const int PeriodDaily = 0;
    public const int PeriodMonthly = 1;
    public const int UnitMegabytes = 0;
    public const int UnitGigabytes = 1;

    public const double MinAmount = 0.01;
    public const double MaxAmount = 1_000_000;
    public const int MinWarningPercent = 1;
    public const int MaxWarningPercent = 99;

    private UsageLimit()
    {
    }

    public bool Enabled { get; private init; }

    /// <summary>The network the limit applies to: an adapter name as stored in the database (includes the SSID for Wi-Fi).</summary>
    public string Profile { get; private init; } = string.Empty;

    public double Amount { get; private init; }
    public int Unit { get; private init; }

    /// <summary>True when 1 GB is 1,000 MB (how some providers count) rather than 1,024 MB (how the rest of the app does).</summary>
    public bool DecimalUnits { get; private init; }

    public int Period { get; private init; }
    public int ResetDay { get; private init; }
    public bool WarningEnabled { get; private init; }
    public int WarningPercent { get; private init; }

    /// <summary>Enabled and with a network to count.</summary>
    public bool IsActive => Enabled && Profile.Length > 0;

    public long LimitBytes
    {
        get
        {
            double unitSize = DecimalUnits ? 1000 : 1024;
            // MB is the second power of the unit size, GB the third.
            return (long)Math.Round(Amount * Math.Pow(unitSize, Unit == UnitMegabytes ? 2 : 3));
        }
    }

    public static UsageLimit Create(
        bool enabled, string? profile, double amount, int unit, bool decimalUnits,
        int period, int resetDay, bool warningEnabled, int warningPercent) => new()
        {
            Enabled = enabled,
            Profile = profile ?? string.Empty,
            Amount = NormalizeAmount(amount),
            Unit = NormalizeUnit(unit),
            DecimalUnits = decimalUnits,
            Period = NormalizePeriod(period),
            ResetDay = NormalizeResetDay(resetDay),
            WarningEnabled = warningEnabled,
            WarningPercent = NormalizeWarningPercent(warningPercent)
        };

    public static double NormalizeAmount(double amount) =>
        double.IsFinite(amount) ? Math.Clamp(Math.Round(amount, 2), MinAmount, MaxAmount) : MinAmount;

    public static int NormalizeUnit(int unit) => unit == UnitMegabytes ? UnitMegabytes : UnitGigabytes;

    public static int NormalizePeriod(int period) => period == PeriodDaily ? PeriodDaily : PeriodMonthly;

    public static int NormalizeResetDay(int day) => Math.Clamp(day, 1, 31);

    public static int NormalizeWarningPercent(int percent) => Math.Clamp(percent, MinWarningPercent, MaxWarningPercent);

    /// <summary>The first day of the period <paramref name="today"/> falls in.</summary>
    public DateTime GetPeriodStart(DateTime today)
    {
        today = today.Date;
        if (Period == PeriodDaily)
            return today;

        var start = ResetDateIn(today.Year, today.Month);
        if (today >= start)
            return start;

        var previous = new DateTime(today.Year, today.Month, 1).AddMonths(-1);
        return ResetDateIn(previous.Year, previous.Month);
    }

    /// <summary>The first day of the period after the one starting on <paramref name="periodStart"/>.</summary>
    public DateTime GetNextReset(DateTime periodStart)
    {
        if (Period == PeriodDaily)
            return periodStart.Date.AddDays(1);

        var next = new DateTime(periodStart.Year, periodStart.Month, 1).AddMonths(1);
        return ResetDateIn(next.Year, next.Month);
    }

    public UsageLimitLevel GetLevel(long usedBytes)
    {
        var limit = LimitBytes;
        if (usedBytes >= limit)
            return UsageLimitLevel.Reached;

        return WarningEnabled && usedBytes >= limit * (WarningPercent / 100.0)
            ? UsageLimitLevel.Warning
            : UsageLimitLevel.None;
    }

    // A reset day the month doesn't have (31 in April) means its last day.
    private DateTime ResetDateIn(int year, int month) =>
        new(year, month, Math.Min(ResetDay, DateTime.DaysInMonth(year, month)));
}
