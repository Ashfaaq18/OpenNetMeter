using OpenNetMeter.Models;
using OpenNetMeter.PlatformAbstractions;
using OpenNetMeter.Services;
using OpenNetMeter.ViewModels;

namespace OpenNetMeter.Tests;

/// <summary>
/// The limit in these tests is 1000 MB (of 1000^2 bytes) with a warning at 80%, unless a test says otherwise. The
/// database read, the date and the "UI thread" are the test's own.
/// </summary>
public class UsageLimitMonitorTests
{
    private const string Home = "Wi-Fi(Home)";
    private const long MB = 1_000_000;

    private sealed class NoLinks : IExternalLinkService
    {
        public void Open(string uri) { }
    }

    private sealed class FakeCapture : INetworkCaptureService
    {
        public event EventHandler<NetworkSnapshotChangedEventArgs>? NetworkChanged { add { } remove { } }
        public event EventHandler<NetworkTrafficBatchEventArgs>? TrafficBatchObserved;
        public NetworkSnapshotChangedEventArgs? CurrentSnapshot => null;
        public void Start() { }
        public void Stop() { }
        public IReadOnlyList<NetworkAdapterOption> GetAvailableAdapters() => [];
        public void RefreshAdapterSelection() { }
        public void Dispose() { }
        public void RaiseBatch(params ProcessTraffic[] traffic) =>
            TrafficBatchObserved?.Invoke(this, new NetworkTrafficBatchEventArgs(traffic));
    }

    private sealed class Harness
    {
        private readonly List<Action> summaryPosts = [];
        private readonly List<Action> monitorPosts = [];
        private readonly FakeCapture capture = new();

        public Harness(long storedMegabytes = 0, UsageLimitAlertRecord record = default)
        {
            Stored = (storedMegabytes * MB, 0);
            Record = record;
            Summary = new SummaryViewModel(
                capture, new PlaceholderProcessIconService(), new NoLinks(), new PlaceholderFileSaveDialogService(),
                new PlaceholderFileRevealService(), Add(summaryPosts), () => 1_000_000, startFallbackTimer: false,
                (_, _, _) => (0, 0), (_, _, _) => []);
            Monitor = new UsageLimitMonitor(
                Summary,
                (profile, from, to) => { Reads.Add((profile, from, to)); return Stored; },
                () => Today,
                Add(monitorPosts),
                record,
                saved => Record = saved);
            Monitor.AlertRaised += Alerts.Add;
        }

        public SummaryViewModel Summary { get; }
        public UsageLimitMonitor Monitor { get; }
        public DateTime Today { get; set; } = new(2026, 12, 23);
        public (long, long)? Stored { get; set; }
        public UsageLimitAlertRecord Record { get; private set; }
        public List<(string Profile, DateTime From, DateTime To)> Reads { get; } = [];
        public List<UsageLimitAlert> Alerts { get; } = [];

        private static Action<Action> Add(List<Action> posts) => action =>
        {
            lock (posts)
                posts.Add(action);
        };

        private static void Run(List<Action> posts)
        {
            Action[] toRun;
            lock (posts)
            {
                toRun = [.. posts];
                posts.Clear();
            }

            foreach (var action in toRun)
                action();
        }

        public async Task LandRead()
        {
            await Monitor.PendingRead;
            Run(monitorPosts);
        }

        public async Task Configure(UsageLimit limit)
        {
            Monitor.Configure(limit);
            await LandRead();
        }

        public void Flush(long megabytes = 0)
        {
            capture.RaiseBatch(new ProcessTraffic("app", megabytes * MB, 0));
            Run(summaryPosts);
        }
    }

    private static UsageLimit Limit(double amount = 1000, string profile = Home, int resetDay = 1, int period = UsageLimit.PeriodMonthly, bool enabled = true) =>
        UsageLimitTests.Limit(enabled: enabled, amount: amount, profile: profile, resetDay: resetDay, period: period);

    [Fact]
    public async Task WarnsOnce_ThenAlertsOnceAtTheLimit()
    {
        var h = new Harness(storedMegabytes: 700);
        await h.Configure(Limit());
        h.Summary.SetActiveAdapter(Home);

        h.Flush(50);
        Assert.Empty(h.Alerts);
        h.Flush(50);
        h.Flush(10);
        var warning = Assert.Single(h.Alerts);
        Assert.Equal("Data usage at 80%", warning.Title);
        Assert.StartsWith("Wi-Fi(Home): 800 MB of 1000 MB used this month. Resets on ", warning.Message);

        h.Flush(190);
        h.Flush(100);
        h.Flush();
        Assert.Equal(2, h.Alerts.Count);
        Assert.Equal("Data limit reached", h.Alerts[1].Title);
        Assert.Equal([false, true], h.Alerts.Select(a => a.IsLimitReached));
    }

    [Fact]
    public async Task UploadsCountToo()
    {
        var h = new Harness { Stored = (500 * MB, 500 * MB) };
        await h.Configure(Limit());
        h.Flush();
        Assert.Equal("Data limit reached", Assert.Single(h.Alerts).Title);
    }

    [Fact]
    public async Task PassingBothLevelsAtOnce_AlertsOnlyForTheLimit()
    {
        var h = new Harness(storedMegabytes: 100);
        await h.Configure(Limit());
        h.Summary.SetActiveAdapter(Home);
        h.Flush(5000);
        Assert.Equal("Data limit reached", Assert.Single(h.Alerts).Title);
    }

    [Fact]
    public async Task OnlyTheLimitedNetworksTrafficCounts_AndItsTotalHoldsMeanwhile()
    {
        var h = new Harness(storedMegabytes: 700);
        await h.Configure(Limit());
        h.Summary.SetActiveAdapter("Wi-Fi(Hotspot)");
        h.Flush(5000);
        Assert.Empty(h.Alerts);
        Assert.StartsWith("700 MB of 1000 MB", h.Monitor.State.StatusText);

        h.Summary.ClearOnDisconnect();
        h.Flush();
        h.Summary.SetActiveAdapter(Home);
        h.Flush(60);
        h.Summary.ClearOnDisconnect();
        h.Flush();
        Assert.StartsWith("760 MB of 1000 MB", h.Monitor.State.StatusText);
        // Switching networks never needs the database again.
        Assert.Single(h.Reads);
    }

    [Fact]
    public async Task TheWarningTextShowsOnlyWhileTheLimitedNetworkIsConnected()
    {
        var h = new Harness(storedMegabytes: 1000);
        await h.Configure(Limit());
        h.Flush();
        Assert.Equal(UsageLimitLevel.Reached, h.Monitor.State.Level);
        Assert.Equal(string.Empty, h.Monitor.State.WarningText);

        h.Summary.SetActiveAdapter(Home);
        h.Flush();
        Assert.Equal("Data limit reached: 1000 MB of 1000 MB", h.Monitor.State.WarningText);

        h.Summary.ClearOnDisconnect();
        h.Flush();
        Assert.Equal(string.Empty, h.Monitor.State.WarningText);
    }

    [Fact]
    public async Task NothingIsJudgedBeforeTheReadLands_AndTrafficMeanwhileIsKept()
    {
        var h = new Harness(storedMegabytes: 990);
        h.Summary.SetActiveAdapter(Home);
        h.Monitor.Configure(Limit());
        h.Flush(20);
        Assert.Empty(h.Alerts);

        await h.LandRead();
        h.Flush();
        Assert.Single(h.Alerts);
        Assert.StartsWith("1010 MB", h.Monitor.State.StatusText);
    }

    [Fact]
    public async Task ARestartDoesNotRepeatTheAlert()
    {
        var first = new Harness(storedMegabytes: 1000);
        await first.Configure(Limit());
        first.Flush();
        Assert.Single(first.Alerts);

        // Offline this time: the network the limit is for isn't connected.
        var second = new Harness(storedMegabytes: 1000, first.Record);
        second.Monitor.Configure(Limit());
        second.Flush();
        await second.LandRead();
        second.Flush();
        Assert.Empty(second.Alerts);
        Assert.Equal(first.Record, second.Record);
    }

    [Fact]
    public async Task ANewPeriodStartsOver()
    {
        var h = new Harness(storedMegabytes: 1000);
        await h.Configure(Limit(resetDay: 24));
        h.Flush();
        Assert.Single(h.Alerts);
        Assert.Equal(new DateTime(2026, 11, 24), h.Reads[0].From);

        h.Today = new DateTime(2026, 12, 24);
        h.Stored = (0, 0);
        h.Flush();
        await h.LandRead();
        h.Flush();
        Assert.Equal(2, h.Reads.Count);
        Assert.Equal((Home, h.Today, h.Today), h.Reads[1]);
        Assert.Single(h.Alerts);
        Assert.StartsWith("0 B of 1000 MB used since ", h.Monitor.State.StatusText);

        h.Summary.SetActiveAdapter(Home);
        h.Flush(1000);
        Assert.Equal(2, h.Alerts.Count);
    }

    [Fact]
    public async Task ADailyLimitRollsOverAtMidnight()
    {
        var h = new Harness(storedMegabytes: 10);
        await h.Configure(Limit(period: UsageLimit.PeriodDaily));
        h.Flush();
        Assert.Equal("10 MB of 1000 MB used today. Resets at midnight.", h.Monitor.State.StatusText);

        h.Today = h.Today.AddDays(1);
        h.Flush();
        // The read for the new day is started once, not again by every flush that passes before it lands.
        h.Flush();
        h.Flush();
        await h.LandRead();
        Assert.Equal(2, h.Reads.Count);
        Assert.Equal(h.Today, h.Reads[1].From);
    }

    [Fact]
    public async Task RaisingTheLimitAboveUsage_RearmsTheAlert_WithoutReadingAgain()
    {
        var h = new Harness(storedMegabytes: 1000);
        await h.Configure(Limit());
        h.Summary.SetActiveAdapter(Home);
        h.Flush();
        Assert.Single(h.Alerts);

        await h.Configure(Limit(amount: 2000));
        h.Flush();
        Assert.Single(h.Alerts);
        h.Flush(1000);
        Assert.Equal(2, h.Alerts.Count);
        Assert.Single(h.Reads);
    }

    [Fact]
    public async Task ChangingALimitThatStaysExceeded_DoesNotAlertAgain()
    {
        var h = new Harness(storedMegabytes: 1000);
        await h.Configure(Limit());
        h.Flush();
        await h.Configure(Limit(amount: 500));
        h.Flush();
        Assert.Single(h.Alerts);
    }

    [Fact]
    public async Task LoweringTheLimitBelowUsage_AlertsAtTheNextFlush()
    {
        var h = new Harness(storedMegabytes: 300);
        await h.Configure(Limit());
        h.Flush();
        await h.Configure(Limit(amount: 200));
        Assert.Empty(h.Alerts);
        h.Flush();
        Assert.Single(h.Alerts);
    }

    [Fact]
    public async Task ChoosingAnotherNetwork_ReadsItsUsage_AndDropsALateResultForTheOldOne()
    {
        var h = new Harness(storedMegabytes: 900);
        h.Monitor.Configure(Limit());
        await h.Monitor.PendingRead;
        h.Stored = (5 * MB, 0);
        await h.Configure(Limit(profile: "Ethernet"));

        Assert.Equal(["Wi-Fi(Home)", "Ethernet"], h.Reads.Select(r => r.Profile));
        Assert.StartsWith("5 MB", h.Monitor.State.StatusText);
    }

    [Fact]
    public async Task DeletingHistory_CountsFromZeroAndCanAlertAgain()
    {
        var h = new Harness(storedMegabytes: 1000);
        await h.Configure(Limit());
        h.Summary.SetActiveAdapter(Home);
        h.Flush();

        h.Stored = (0, 0);
        h.Monitor.OnHistoryDeleted();
        await h.LandRead();
        h.Flush(999);
        Assert.StartsWith("999 MB", h.Monitor.State.StatusText);
        h.Flush(1);
        Assert.Equal(["Data limit reached", "Data usage at 99%", "Data limit reached"], h.Alerts.Select(a => a.Title));
    }

    [Fact]
    public async Task AFailedRead_IsRetried_RatherThanTakenForNoUsage()
    {
        var h = new Harness { Stored = null };
        await h.Configure(Limit());
        h.Flush();
        Assert.Equal("Reading usage...", h.Monitor.State.StatusText);
        Assert.Empty(h.Alerts);

        h.Stored = (1000 * MB, 0);
        for (var i = 1; i < UsageLimitMonitor.ReadRetryFlushes; i++)
            h.Flush();
        await h.LandRead();
        Assert.Equal(2, h.Reads.Count);
        h.Flush();
        Assert.Single(h.Alerts);
    }

    [Fact]
    public async Task WhileOff_NothingIsReadOrShown()
    {
        var h = new Harness(storedMegabytes: 5000);
        await h.Configure(Limit(enabled: false));
        h.Flush(5000);
        Assert.Empty(h.Reads);
        Assert.Empty(h.Alerts);
        Assert.Equal(UsageLimitState.Off, h.Monitor.State);

        await h.Configure(Limit(profile: ""));
        h.Flush();
        Assert.Empty(h.Reads);
        Assert.Equal("Choose a network to start counting.", h.Monitor.State.StatusText);
    }

    [Fact]
    public void TryReadDbTotals_TellsAFailedReadFromNoUsage()
    {
        using var db = new TestUsageDb();
        db.AddUsage(new DateTime(2026, 12, 1), Home, "a.exe", 100, 10);
        var day = new DateTime(2026, 12, 1);

        Assert.Equal((100, 10), UsageSinceTracker.TryReadDbTotals(db.Path, Home, day, day));
        Assert.Equal((0, 0), UsageSinceTracker.TryReadDbTotals(db.Path, "Ethernet", day, day));
        Assert.Equal((0, 0), UsageSinceTracker.TryReadDbTotals(db.Path + ".missing", Home, day, day));
        Assert.Equal([Home], UsageDatabase.ReadProfiles(db.Path));
        Assert.Empty(UsageDatabase.ReadProfiles(db.Path + ".missing"));
    }
}
