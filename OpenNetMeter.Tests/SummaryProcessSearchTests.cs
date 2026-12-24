using OpenNetMeter.PlatformAbstractions;
using OpenNetMeter.Services;
using OpenNetMeter.ViewModels;

namespace OpenNetMeter.Tests;

/// <summary>
/// The Summary's "Find process" box narrows the list to the processes whose name contains the text. It only hides
/// rows: every process keeps counting, is still sorted and still counts towards the total, and is back when the box
/// is cleared.
/// </summary>
public class SummaryProcessSearchTests
{
    private sealed class NoLinks : IExternalLinkService
    {
        public void Open(string uri) { }
    }

    private sealed class FakeCapture : INetworkCaptureService
    {
        public event EventHandler<NetworkSnapshotChangedEventArgs>? NetworkChanged
        {
            add { }
            remove { }
        }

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
        private readonly List<Action> posted = [];

        public Harness()
        {
            Summary = new SummaryViewModel(
                Capture,
                new PlaceholderProcessIconService(),
                new NoLinks(),
                new PlaceholderFileSaveDialogService(),
                new PlaceholderFileRevealService(),
                posted.Add,
                () => 1_000_000,
                startFallbackTimer: false,
                (_, _, _) => (0, 0),
                (_, _, _) => []);
            Summary.PropertyChanged += (_, e) => Raised.Add(e.PropertyName);
        }

        public FakeCapture Capture { get; } = new();
        public SummaryViewModel Summary { get; }
        public List<string?> Raised { get; } = [];
        /// <summary>The listed processes, top to bottom.</summary>
        public IEnumerable<string> Shown => Summary.ActiveProcesses.Select(p => p.ProcessName);
        /// <summary>The listed processes by name, for tests that are about which ones are listed, not their order.</summary>
        public IEnumerable<string> ShownByName => Shown.Order(StringComparer.OrdinalIgnoreCase);

        /// <summary>One capture tick with this traffic, applied by the flush it posts.</summary>
        public void Flush(params ProcessTraffic[] traffic)
        {
            Capture.RaiseBatch(traffic);
            var toRun = posted.ToArray();
            posted.Clear();
            foreach (var action in toRun)
                action();
        }
    }

    private static Harness WithChromeSvchostAndTeams()
    {
        var h = new Harness();
        // One tick each. The list is ranked by live speed, so the last one to send anything is on top.
        h.Flush(new ProcessTraffic("chrome", 100, 10));
        h.Flush(new ProcessTraffic("svchost", 20, 2));
        h.Flush(new ProcessTraffic("teams", 5, 1));
        return h;
    }

    [Fact]
    public void Search_ShowsTheProcessesWhoseNameContainsTheText_AndClearingBringsTheRestBack()
    {
        var h = WithChromeSvchostAndTeams();

        h.Summary.ProcessSearchText = "CH";

        Assert.Equal(["chrome", "svchost"], h.ShownByName);

        h.Summary.ProcessSearchText = string.Empty;

        Assert.Equal(["chrome", "svchost", "teams"], h.ShownByName);
    }

    [Fact]
    public void Search_IgnoresTheSpacesAroundTheText_AndOnlySpacesShowEverything()
    {
        var h = WithChromeSvchostAndTeams();

        h.Summary.ProcessSearchText = "  teams ";
        Assert.Equal(["teams"], h.Shown);

        h.Summary.ProcessSearchText = "   ";
        Assert.Equal(["chrome", "svchost", "teams"], h.ShownByName);
        Assert.False(h.Summary.HasNoProcessMatch);
        Assert.Equal("3 processes", h.Summary.ProcessCountText);
    }

    [Fact]
    public void AProcessThatAppearsDuringASearch_IsListedOnlyIfItMatches()
    {
        var h = WithChromeSvchostAndTeams();
        h.Summary.ProcessSearchText = "ch";

        h.Flush(new ProcessTraffic("SearchHost", 7, 0));
        h.Flush(new ProcessTraffic("firefox", 9, 0));

        Assert.Equal(["chrome", "SearchHost", "svchost"], h.ShownByName);
        Assert.Equal(5, h.Summary.ProcessCount);
        Assert.Equal("3 of 5 processes", h.Summary.ProcessCountText);

        h.Summary.ProcessSearchText = string.Empty;

        // The ones that appeared while they were hidden included.
        Assert.Equal(["chrome", "firefox", "SearchHost", "svchost", "teams"], h.ShownByName);
    }

    [Fact]
    public void AProcessHiddenByTheSearch_KeepsCounting()
    {
        var h = WithChromeSvchostAndTeams();
        h.Summary.ProcessSearchText = "chrome";

        h.Flush(new ProcessTraffic("teams", 40, 4));
        h.Flush(new ProcessTraffic("teams", 2, 0));
        h.Summary.ProcessSearchText = string.Empty;

        var teams = Assert.Single(h.Summary.ActiveProcesses, p => p.ProcessName == "teams");
        Assert.Equal((47L, 5L), (teams.TotalDownloadBytes, teams.TotalUploadBytes));
        Assert.Equal((2L, 0L), (teams.CurrentDownloadBytes, teams.CurrentUploadBytes));
    }

    [Fact]
    public void Sorting_DuringASearch_SortsTheHiddenProcessesToo()
    {
        var h = WithChromeSvchostAndTeams();
        h.Summary.ProcessSearchText = "ch";

        // Descending on the second click.
        h.Summary.SortProcessesCommand.Execute("TotalDownload");
        h.Summary.SortProcessesCommand.Execute("TotalDownload");
        Assert.Equal(["chrome", "svchost"], h.Shown);

        h.Summary.SortProcessesCommand.Execute("TotalDownload");
        Assert.Equal(["svchost", "chrome"], h.Shown);

        h.Summary.ProcessSearchText = string.Empty;

        Assert.Equal(["teams", "svchost", "chrome"], h.Shown);
    }

    [Fact]
    public void TheLiveRanking_CoversTheHiddenProcesses_SoTheListIsInOrderAsSoonAsTheSearchChanges()
    {
        var h = WithChromeSvchostAndTeams();
        h.Summary.ProcessSearchText = "ch";

        // teams is the busiest but hidden; of the two that are shown, svchost is the busier.
        h.Flush(new ProcessTraffic("teams", 900, 0), new ProcessTraffic("svchost", 50, 0), new ProcessTraffic("chrome", 10, 0));

        Assert.Equal(["svchost", "chrome"], h.Shown);

        // No tick in between: the hidden process was ranked with the others, so it comes back in its place.
        h.Summary.ProcessSearchText = string.Empty;

        Assert.Equal(["teams", "svchost", "chrome"], h.Shown);

        h.Summary.ProcessSearchText = "s";

        Assert.Equal(["teams", "svchost"], h.Shown);

        // The ranking goes on during a search, for the shown and the hidden alike.
        h.Flush(new ProcessTraffic("svchost", 5, 0), new ProcessTraffic("chrome", 70, 0));

        Assert.Equal(["svchost", "teams"], h.Shown);

        h.Summary.ProcessSearchText = string.Empty;

        Assert.Equal(["chrome", "svchost", "teams"], h.Shown);
    }

    [Fact]
    public void AColumnSort_DuringASearch_IsNotUndoneByTheLiveRanking()
    {
        var h = WithChromeSvchostAndTeams();
        h.Summary.ProcessSearchText = "ch";
        h.Summary.SortProcessesCommand.Execute("Name");

        h.Flush(new ProcessTraffic("svchost", 5000, 0));

        Assert.Equal(["chrome", "svchost"], h.Shown);

        h.Summary.ProcessSearchText = string.Empty;

        Assert.Equal(["chrome", "svchost", "teams"], h.Shown);
    }

    [Fact]
    public void CountText_SaysHowManyOfTheProcessesMatch_WhileSearching()
    {
        var h = WithChromeSvchostAndTeams();
        Assert.Equal("3 processes", h.Summary.ProcessCountText);

        h.Summary.ProcessSearchText = "ch";
        Assert.Equal("2 of 3 processes", h.Summary.ProcessCountText);
        // The count is of every process, so nothing that reads it (or sorts by it) changes with the search.
        Assert.Equal(3, h.Summary.ProcessCount);

        h.Summary.ProcessSearchText = "nothing";
        Assert.Equal("0 of 3 processes", h.Summary.ProcessCountText);
    }

    [Fact]
    public void CountText_UsesTheSingularForOneProcessInTotal()
    {
        var h = new Harness();
        h.Flush(new ProcessTraffic("chrome", 1, 0));

        h.Summary.ProcessSearchText = "chr";

        Assert.Equal("1 of 1 process", h.Summary.ProcessCountText);
    }

    [Fact]
    public void NoMatch_IsSaidWithTheTextThatWasTyped_UntilSomethingMatches()
    {
        var h = WithChromeSvchostAndTeams();
        Assert.False(h.Summary.HasNoProcessMatch);

        h.Summary.ProcessSearchText = " firefox ";

        Assert.Empty(h.Summary.ActiveProcesses);
        Assert.True(h.Summary.HasNoProcessMatch);
        Assert.Equal("No processes match \"firefox\"", h.Summary.NoProcessMatchText);

        h.Raised.Clear();
        h.Flush(new ProcessTraffic("firefox", 3, 0));

        Assert.Equal(["firefox"], h.Shown);
        Assert.False(h.Summary.HasNoProcessMatch);
        Assert.Contains(nameof(SummaryViewModel.HasNoProcessMatch), h.Raised);
    }

    [Fact]
    public void AnEmptyList_WithNoSearch_IsNotANoMatch()
    {
        var h = new Harness();

        Assert.False(h.Summary.HasNoProcessMatch);

        h.Summary.ProcessSearchText = "chrome";

        // Nothing has used the network yet, and nothing matches: the list says so instead of sitting empty.
        Assert.True(h.Summary.HasNoProcessMatch);
    }

    [Fact]
    public void ChangingTheSearch_AnnouncesTheTextTheCountAndTheNoMatchState()
    {
        var h = WithChromeSvchostAndTeams();
        h.Raised.Clear();

        h.Summary.ProcessSearchText = "ch";

        Assert.Contains(nameof(SummaryViewModel.ProcessSearchText), h.Raised);
        Assert.Contains(nameof(SummaryViewModel.ProcessCountText), h.Raised);
        Assert.Contains(nameof(SummaryViewModel.HasNoProcessMatch), h.Raised);
        Assert.Contains(nameof(SummaryViewModel.NoProcessMatchText), h.Raised);

        // Typing a space after it searches for the same thing: the box keeps the text, the list is left alone.
        var rows = h.Summary.ActiveProcesses.ToList();
        var listChanges = 0;
        h.Summary.ActiveProcesses.CollectionChanged += (_, _) => listChanges++;
        h.Raised.Clear();

        h.Summary.ProcessSearchText = "ch ";

        Assert.Equal("ch ", h.Summary.ProcessSearchText);
        Assert.Equal([nameof(SummaryViewModel.ProcessSearchText)], h.Raised);
        Assert.Equal(0, listChanges);
        Assert.Equal(rows, h.Summary.ActiveProcesses);
    }

    [Fact]
    public void AHiddenProcess_IsHeldBackAndRefreshedWithThePage_LikeTheShownOnes()
    {
        var h = WithChromeSvchostAndTeams();
        var teams = h.Summary.ActiveProcesses.Single(p => p.ProcessName == "teams");
        h.Summary.ProcessSearchText = "chrome";
        var teamsRaised = new List<string?>();
        teams.PropertyChanged += (_, e) => teamsRaised.Add(e.PropertyName);

        h.Summary.SetUiActive(false);
        h.Flush(new ProcessTraffic("teams", 40, 4));

        Assert.Empty(teamsRaised);

        h.Summary.SetUiActive(true);

        // Current again, so it shows the right values the moment the search brings it back.
        Assert.Contains(nameof(SummaryProcessRowViewModel.TotalDownload), teamsRaised);
        Assert.Equal(45, teams.TotalDownloadBytes);
    }

    [Fact]
    public void ADisconnect_EmptiesTheList_AndTheSearchStillAppliesToWhatComesNext()
    {
        var h = WithChromeSvchostAndTeams();
        h.Summary.ProcessSearchText = "ch";

        h.Summary.ClearOnDisconnect();

        Assert.Empty(h.Summary.ActiveProcesses);
        Assert.Equal(0, h.Summary.ProcessCount);
        Assert.Equal("ch", h.Summary.ProcessSearchText);

        h.Flush(new ProcessTraffic("teams", 1, 0));
        h.Flush(new ProcessTraffic("chrome", 1, 0));

        Assert.Equal(["chrome"], h.Shown);
        Assert.Equal("1 of 2 processes", h.Summary.ProcessCountText);

        h.Summary.ProcessSearchText = string.Empty;

        // Only the processes of the new session: the ones from before the disconnect are gone for good.
        Assert.Equal(["chrome", "teams"], h.ShownByName);
    }
}
