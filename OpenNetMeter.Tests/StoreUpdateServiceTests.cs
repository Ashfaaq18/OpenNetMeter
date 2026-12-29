using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using OpenNetMeter.Services;

namespace OpenNetMeter.Tests;

/// <summary>When the Store build installs an update by itself, and when it tells the user instead.</summary>
public class StoreUpdateServiceTests
{
    private static readonly Version NewVersion = new(0, 17, 1, 0);

    private sealed class FakeStore : IStoreUpdateClient
    {
        public StoreUpdateCheck? Update { get; set; }
        public Exception? CheckError { get; set; }
        public StoreInstallOutcome DownloadOutcome { get; set; } = StoreInstallOutcome.Completed;
        public StoreInstallOutcome InstallOutcome { get; set; } = StoreInstallOutcome.Completed;
        public StoreInstallOutcome PromptOutcome { get; set; } = StoreInstallOutcome.Completed;
        public Exception? InstallError { get; set; }
        public Action? OnDownloaded { get; set; }
        public List<string> Calls { get; } = [];

        public Task<StoreUpdateCheck?> CheckAsync()
        {
            Calls.Add("check");
            return CheckError != null ? Task.FromException<StoreUpdateCheck?>(CheckError) : Task.FromResult(Update);
        }

        public Task<StoreInstallOutcome> DownloadSilentlyAsync()
        {
            Calls.Add("download");
            OnDownloaded?.Invoke();
            return Task.FromResult(DownloadOutcome);
        }

        public Task<StoreInstallOutcome> InstallDownloadedAsync()
        {
            Calls.Add("install");
            return InstallError != null ? Task.FromException<StoreInstallOutcome>(InstallError) : Task.FromResult(InstallOutcome);
        }

        public Task<StoreInstallOutcome> InstallWithPromptAsync()
        {
            Calls.Add("prompt");
            return InstallError != null ? Task.FromException<StoreInstallOutcome>(InstallError) : Task.FromResult(PromptOutcome);
        }
    }

    private sealed class FakeRelaunch(List<string> calls) : IAppRelaunch
    {
        public bool IsScheduled { get; private set; }

        public void Schedule()
        {
            calls.Add("schedule restart");
            IsScheduled = true;
        }

        public void Cancel()
        {
            calls.Add("cancel restart");
            IsScheduled = false;
        }
    }

    private sealed class Memory : IStoreUpdateMemory
    {
        public string NotifiedVersion { get; set; } = string.Empty;
        public string AttemptedVersion { get; set; } = string.Empty;
    }

    private sealed class Setup
    {
        public FakeStore Store { get; }
        public FakeRelaunch Relaunch { get; }
        public Memory Memory { get; } = new();
        public bool CanRestartNow { get; set; } = true;
        public StoreUpdateService Service { get; }
        public List<Version> Notified { get; } = [];
        public List<StoreUpdateStatus> Seen { get; } = [];

        public Setup(FakeStore store)
        {
            Store = store;
            Relaunch = new FakeRelaunch(store.Calls);
            Service = new StoreUpdateService(store, Relaunch, Memory, () => CanRestartNow);
            Service.UserActionNeeded += Notified.Add;
            Service.Changed += () => Seen.Add(Service.Status);
        }
    }

    private static FakeStore StoreWithUpdate(bool canInstallSilently = true) =>
        new() { Update = new StoreUpdateCheck(NewVersion, canInstallSilently) };

    [Fact]
    public async Task AutomaticCheck_WithNoUpdate_SaysNothing()
    {
        var s = new Setup(new FakeStore());

        await s.Service.CheckAsync(automatic: true);

        Assert.Equal(StoreUpdateStatus.None, s.Service.Status);
        Assert.Empty(s.Seen);
        Assert.Empty(s.Notified);
    }

    [Fact]
    public async Task ManualCheck_WithNoUpdate_ReportsUpToDate()
    {
        var s = new Setup(new FakeStore());

        await s.Service.CheckAsync(automatic: false);

        Assert.Equal([StoreUpdateStatus.Checking, StoreUpdateStatus.UpToDate], s.Seen);
        Assert.Empty(s.Notified);
    }

    [Fact]
    public async Task AutomaticCheck_InstallsWithoutAsking_AndSchedulesTheRestartBeforeWindowsClosesTheApp()
    {
        var s = new Setup(StoreWithUpdate());

        await s.Service.CheckAsync(automatic: true);

        Assert.Equal(["check", "download", "schedule restart", "install"], s.Store.Calls);
        Assert.Equal(StoreUpdateStatus.Installing, s.Seen[0]);
        Assert.True(s.Relaunch.IsScheduled);
    }

    [Fact]
    public async Task TheAttemptIsRememberedBeforeTheInstall_WhichEndsTheProcess()
    {
        var store = StoreWithUpdate();
        var s = new Setup(store);
        string? rememberedAtInstall = null;
        store.InstallError = null;
        store.OnDownloaded = () => Assert.Equal(string.Empty, s.Memory.AttemptedVersion);
        s.Service.Changed += () => rememberedAtInstall = s.Memory.AttemptedVersion;

        await s.Service.CheckAsync(automatic: true);

        Assert.Equal(NewVersion.ToString(), s.Memory.AttemptedVersion);
        Assert.Equal(NewVersion.ToString(), rememberedAtInstall);
    }

    [Fact]
    public async Task AnInstallThatDidNotTake_IsNotTriedAgain_AndTheUserIsToldInstead()
    {
        // The next run: the same version is still on offer.
        var s = new Setup(StoreWithUpdate());
        s.Memory.AttemptedVersion = NewVersion.ToString();

        await s.Service.CheckAsync(automatic: true);

        Assert.Equal(["check"], s.Store.Calls);
        Assert.Equal(StoreUpdateStatus.Available, s.Service.Status);
        Assert.Equal([NewVersion], s.Notified);
    }

    [Fact]
    public async Task ANewerVersionIsInstalledWithoutAskingAgain()
    {
        var s = new Setup(StoreWithUpdate());
        s.Memory.AttemptedVersion = "0.17.0.0";

        await s.Service.CheckAsync(automatic: true);

        Assert.Contains("install", s.Store.Calls);
    }

    [Fact]
    public async Task AutomaticCheck_TellsTheUser_WhenTheInstallComesBackWithTheAppStillRunning()
    {
        var store = StoreWithUpdate();
        store.InstallOutcome = StoreInstallOutcome.Failed;
        var s = new Setup(store);

        await s.Service.CheckAsync(automatic: true);

        Assert.Equal(StoreUpdateStatus.Available, s.Service.Status);
        Assert.Equal(NewVersion, s.Service.AvailableVersion);
        Assert.Equal([NewVersion], s.Notified);
        Assert.False(s.Relaunch.IsScheduled);
    }

    [Fact]
    public async Task AFailedDownload_InstallsNothing_AndIsTriedAgainNextTime()
    {
        var store = StoreWithUpdate();
        store.DownloadOutcome = StoreInstallOutcome.Failed;
        var s = new Setup(store);

        await s.Service.CheckAsync(automatic: true);
        Assert.Equal(["check", "download"], store.Calls);
        Assert.Equal(string.Empty, s.Memory.AttemptedVersion);
        Assert.Equal([NewVersion], s.Notified);

        store.DownloadOutcome = StoreInstallOutcome.Completed;
        await s.Service.CheckAsync(automatic: true);

        Assert.Contains("install", store.Calls);
        Assert.Single(s.Notified);
    }

    [Fact]
    public async Task AutomaticCheck_OnlyNotifies_WhenTheStoreForbidsSilentInstalls()
    {
        var s = new Setup(StoreWithUpdate(canInstallSilently: false));

        await s.Service.CheckAsync(automatic: true);

        Assert.Equal(["check"], s.Store.Calls);
        Assert.Equal(StoreUpdateStatus.Available, s.Service.Status);
        Assert.Equal([NewVersion], s.Notified);
    }

    [Fact]
    public async Task AutomaticCheck_OnlyNotifies_WhileClosingTheAppWouldInterruptTheUser()
    {
        var s = new Setup(StoreWithUpdate()) { CanRestartNow = false };

        await s.Service.CheckAsync(automatic: true);

        Assert.Equal(["check"], s.Store.Calls);
        Assert.Equal(StoreUpdateStatus.Available, s.Service.Status);
        Assert.Equal([NewVersion], s.Notified);
    }

    [Fact]
    public async Task TheAppIsNotClosed_IfTheUserOpenedItDuringTheDownload()
    {
        var store = StoreWithUpdate();
        var s = new Setup(store);
        store.OnDownloaded = () => s.CanRestartNow = false;

        await s.Service.CheckAsync(automatic: true);

        Assert.Equal(["check", "download"], store.Calls);
        Assert.Equal(string.Empty, s.Memory.AttemptedVersion);
        Assert.Equal(StoreUpdateStatus.Available, s.Service.Status);
    }

    [Fact]
    public async Task AutomaticCheck_InstallsLater_OnceNothingIsInterrupted()
    {
        var s = new Setup(StoreWithUpdate()) { CanRestartNow = false };

        await s.Service.CheckAsync(automatic: true);
        s.CanRestartNow = true;
        await s.Service.CheckAsync(automatic: true);

        Assert.Contains("install", s.Store.Calls);
    }

    [Fact]
    public async Task TheUserIsToldOncePerVersion_AcrossRuns()
    {
        var s = new Setup(StoreWithUpdate(canInstallSilently: false));
        s.Memory.NotifiedVersion = NewVersion.ToString();

        await s.Service.CheckAsync(automatic: true);
        await s.Service.CheckAsync(automatic: true);

        Assert.Empty(s.Notified);
        Assert.Equal(StoreUpdateStatus.Available, s.Service.Status);
    }

    [Fact]
    public async Task ANewerVersionIsAnnouncedAgain()
    {
        var s = new Setup(StoreWithUpdate(canInstallSilently: false));
        s.Memory.NotifiedVersion = "0.17.0.0";

        await s.Service.CheckAsync(automatic: true);

        Assert.Equal([NewVersion], s.Notified);
        Assert.Equal(NewVersion.ToString(), s.Memory.NotifiedVersion);
    }

    [Fact]
    public async Task ManualCheck_ReportsTheUpdate_WithoutInstallingOrNotifying()
    {
        var s = new Setup(StoreWithUpdate());

        await s.Service.CheckAsync(automatic: false);

        Assert.Equal(StoreUpdateStatus.Available, s.Service.Status);
        Assert.Equal(NewVersion, s.Service.AvailableVersion);
        Assert.Equal(["check"], s.Store.Calls);
        Assert.Empty(s.Notified);
    }

    [Fact]
    public async Task ManualCheck_ThatFails_SaysSo()
    {
        var s = new Setup(new FakeStore { CheckError = new InvalidOperationException("no Store") });

        await s.Service.CheckAsync(automatic: false);

        Assert.Equal(StoreUpdateStatus.CheckFailed, s.Service.Status);
    }

    [Fact]
    public async Task AutomaticCheck_ThatFails_KeepsWhatAnEarlierCheckFound()
    {
        var store = StoreWithUpdate(canInstallSilently: false);
        var s = new Setup(store);
        await s.Service.CheckAsync(automatic: true);

        store.CheckError = new InvalidOperationException("offline");
        await s.Service.CheckAsync(automatic: true);

        Assert.Equal(StoreUpdateStatus.Available, s.Service.Status);
        Assert.Equal(NewVersion, s.Service.AvailableVersion);
    }

    [Fact]
    public async Task Install_UsesTheStoreDialog_AndSchedulesTheRestartFirst()
    {
        var s = new Setup(StoreWithUpdate());
        await s.Service.CheckAsync(automatic: false);

        await s.Service.InstallAsync();

        Assert.Equal(["check", "schedule restart", "prompt"], s.Store.Calls);
        // Windows closes the app to install, so the status stays on installing.
        Assert.Equal(StoreUpdateStatus.Installing, s.Service.Status);
        Assert.True(s.Relaunch.IsScheduled);
    }

    [Fact]
    public async Task Install_ThatTheUserCancels_LeavesTheUpdateAvailable_AndNoRestartBehind()
    {
        var store = StoreWithUpdate();
        store.PromptOutcome = StoreInstallOutcome.Canceled;
        var s = new Setup(store);
        await s.Service.CheckAsync(automatic: false);

        await s.Service.InstallAsync();

        Assert.Equal(StoreUpdateStatus.Available, s.Service.Status);
        Assert.Equal(NewVersion, s.Service.AvailableVersion);
        Assert.False(s.Relaunch.IsScheduled);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Install_ThatFails_SaysSo(bool throws)
    {
        var store = StoreWithUpdate();
        store.PromptOutcome = StoreInstallOutcome.Failed;
        if (throws)
            store.InstallError = new InvalidOperationException("Store error");
        var s = new Setup(store);
        await s.Service.CheckAsync(automatic: false);

        await s.Service.InstallAsync();

        Assert.Equal(StoreUpdateStatus.InstallFailed, s.Service.Status);
        Assert.Equal(NewVersion, s.Service.AvailableVersion);
        Assert.False(s.Relaunch.IsScheduled);
    }

    [Fact]
    public async Task Install_WithNothingFound_DoesNothing()
    {
        var s = new Setup(new FakeStore());

        await s.Service.InstallAsync();

        Assert.Empty(s.Store.Calls);
        Assert.Equal(StoreUpdateStatus.None, s.Service.Status);
    }

    [Fact]
    public async Task ASecondCheck_WhileOneIsRunning_IsIgnored()
    {
        var gate = new TaskCompletionSource<StoreUpdateCheck?>();
        var store = new SlowStore(gate.Task);
        var service = new StoreUpdateService(store, new FakeRelaunch([]), new Memory(), () => true);

        Task first = service.CheckAsync(automatic: false);
        await service.CheckAsync(automatic: false);
        gate.SetResult(null);
        await first;

        Assert.Equal(1, store.Checks);
        Assert.Equal(StoreUpdateStatus.UpToDate, service.Status);
    }

    private sealed class SlowStore(Task<StoreUpdateCheck?> check) : IStoreUpdateClient
    {
        public int Checks { get; private set; }

        public Task<StoreUpdateCheck?> CheckAsync()
        {
            Checks++;
            return check;
        }

        public Task<StoreInstallOutcome> DownloadSilentlyAsync() => Task.FromResult(StoreInstallOutcome.Completed);
        public Task<StoreInstallOutcome> InstallDownloadedAsync() => Task.FromResult(StoreInstallOutcome.Completed);
        public Task<StoreInstallOutcome> InstallWithPromptAsync() => Task.FromResult(StoreInstallOutcome.Completed);
    }
}
