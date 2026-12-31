using OpenNetMeter.Services;

namespace OpenNetMeter.Tests;

/// <summary>The icons kept on disk for programs that are not running, and the icon service's use of them.</summary>
public class ProcessIconStoreTests : IDisposable
{
    private static readonly object DefaultIcon = new();

    private readonly string directory = Path.Combine(Path.GetTempPath(), "onm-icon-store-" + Guid.NewGuid().ToString("N"));
    private readonly List<string> errors = [];
    private DateTime now = new(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);

    public void Dispose()
    {
        if (Directory.Exists(directory))
            Directory.Delete(directory, recursive: true);
    }

    // Icons are byte arrays here, so no image codec is involved. A first byte of 0xFF stands for "not an image".
    private ProcessIconFileStore FileStore() => new(
        directory,
        icon => (byte[])icon,
        bytes => bytes.Length > 0 && bytes[0] == 0xFF ? null : bytes,
        (message, _) => errors.Add(message),
        () => now);

    // ---------------------------------------------------------------- the files

    [Fact]
    public void AKeptIconComesBackWhateverTheCaseOfTheName()
    {
        var store = FileStore();
        store.Save("Chrome", new byte[] { 1, 2, 3 });

        Assert.Equal(new byte[] { 1, 2, 3 }, (byte[]?)store.Load("chrome"));
        Assert.Null(store.Load("firefox"));
        Assert.Empty(errors);
    }

    [Fact]
    public void ANewerIconReplacesTheKeptOne()
    {
        var store = FileStore();
        store.Save("chrome", new byte[] { 1 });
        store.Save("chrome", new byte[] { 2, 2 });

        Assert.Equal(new byte[] { 2, 2 }, (byte[]?)store.Load("chrome"));
        Assert.Single(Directory.GetFiles(directory));
    }

    [Fact]
    public void AFileThatIsNotAnImageIsRemoved()
    {
        var store = FileStore();
        store.Save("chrome", new byte[] { 0xFF });

        Assert.Null(store.Load("chrome"));
        Assert.Empty(Directory.GetFiles(directory));
    }

    [Fact]
    public void PruneRemovesOnlyTheIconsNothingHasUsedSinceTheCutoff()
    {
        var store = FileStore();
        store.Save("old", new byte[] { 1 });
        store.Save("shown-in-history", new byte[] { 2 });
        store.Save("seen-running-again", new byte[] { 3 });

        now = now.AddDays(70);
        store.Load("shown-in-history");
        store.Save("seen-running-again", new byte[] { 3 });

        store.Prune(now.AddDays(-60));

        Assert.Null(store.Load("old"));
        Assert.NotNull(store.Load("shown-in-history"));
        Assert.NotNull(store.Load("seen-running-again"));
    }

    [Fact]
    public void ClearRemovesEveryIconAndAMissingFolderIsFine()
    {
        var store = FileStore();
        store.Clear();
        store.Prune(now);

        store.Save("a", new byte[] { 1 });
        store.Save("b", new byte[] { 2 });
        store.Clear();

        Assert.Empty(Directory.GetFiles(directory));
        Assert.Empty(errors);
    }

    // ---------------------------------------------------------------- the service

    private sealed class FakeStore : IProcessIconStore
    {
        public Dictionary<string, object> Icons { get; } = new(StringComparer.OrdinalIgnoreCase);
        public List<DateTime> Prunes { get; } = [];
        public int Clears { get; private set; }

        public object? Load(string processName) => Icons.GetValueOrDefault(processName);

        public void Save(string processName, object icon)
        {
            lock (Icons)
                Icons[processName] = icon;
        }

        public void Clear()
        {
            Clears++;
            Icons.Clear();
        }

        public void Prune(DateTime cutoffUtc) => Prunes.Add(cutoffUtc);
    }

    /// <param name="running">The programs that are running, with the icon their file gives.</param>
    private WindowsProcessIconService Service(FakeStore store, Dictionary<string, object> running, Func<DateTime?>? cutoff = null) => new(
        wanted => wanted.Where(running.ContainsKey).ToDictionary(name => name, name => $@"C:\fake\{name}.exe", StringComparer.OrdinalIgnoreCase),
        path => running[Path.GetFileNameWithoutExtension(path)],
        () => DefaultIcon,
        waitForBatch: null,
        iconParallelism: 1,
        (message, _) => { lock (errors) errors.Add(message); },
        store,
        cutoff);

    private static Dictionary<string, object> Running(params (string Name, object Icon)[] programs) =>
        programs.ToDictionary(p => p.Name, p => p.Icon, StringComparer.OrdinalIgnoreCase);

    [Fact]
    public async Task TheIconOfARunningProgramIsKept()
    {
        var icon = new object();
        var store = new FakeStore();
        var service = Service(store, Running(("chrome", icon)));

        Assert.Same(icon, await service.LoadIconAsync("chrome"));
        Assert.Same(icon, store.Icons["chrome"]);
    }

    [Fact]
    public async Task AProgramThatIsNotRunningGetsItsKeptIcon()
    {
        var kept = new object();
        var store = new FakeStore { Icons = { ["telegram"] = kept } };
        var service = Service(store, Running());

        Assert.Same(kept, await service.LoadIconAsync("Telegram"));
        Assert.Same(kept, service.GetCachedIcon("telegram"));
    }

    [Fact]
    public async Task AProgramNeverSeenRunningGetsTheDefaultIconAndNothingIsKept()
    {
        var store = new FakeStore();
        var service = Service(store, Running());

        Assert.Same(DefaultIcon, await service.LoadIconAsync("never-seen"));
        Assert.Empty(store.Icons);
    }

    [Fact]
    public async Task AFileWithoutAnIconDoesNotReplaceTheKeptIcon()
    {
        var kept = new object();
        var store = new FakeStore { Icons = { ["chrome"] = kept } };
        var service = Service(store, Running(("chrome", DefaultIcon)));

        Assert.Same(kept, await service.LoadIconAsync("chrome"));
        Assert.Same(kept, store.Icons["chrome"]);
    }

    [Fact]
    public async Task OldKeptIconsAreRemovedOncePerRun()
    {
        var cutoff = new DateTime(2026, 10, 1, 0, 0, 0, DateTimeKind.Utc);
        var store = new FakeStore();
        var service = Service(store, Running(("a", new object()), ("b", new object())), () => cutoff);

        await service.LoadIconAsync("a");
        await service.LoadIconAsync("b");

        Assert.Equal([cutoff], store.Prunes);
    }

    [Fact]
    public async Task NothingIsRemovedWhenHistoryIsKeptForever()
    {
        var store = new FakeStore();
        var service = Service(store, Running(("a", new object())), () => null);

        await service.LoadIconAsync("a");

        Assert.Empty(store.Prunes);
    }

    [Fact]
    public async Task ClearingForgetsTheKeptIconsAndKeepsARunningProgramAgain()
    {
        var icon = new object();
        var store = new FakeStore();
        var service = Service(store, Running(("chrome", icon)));
        await service.LoadIconAsync("chrome");

        service.ClearStoredIcons();

        Assert.Equal(1, store.Clears);
        Assert.Empty(store.Icons);

        // The loaded icon was forgotten too, so the next row asks again and the icon is kept again.
        Assert.Same(icon, await service.LoadIconAsync("chrome"));
        Assert.Same(icon, store.Icons["chrome"]);
    }
}
