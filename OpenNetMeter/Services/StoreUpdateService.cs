using System;
using System.Threading.Tasks;
using OpenNetMeter.Utilities;

namespace OpenNetMeter.Services;

internal enum StoreUpdateStatus
{
    /// <summary>Nothing to show.</summary>
    None,
    Checking,
    UpToDate,
    /// <summary>An update is waiting for the user: it wasn't, or couldn't be, installed without them.</summary>
    Available,
    /// <summary>The update is being downloaded and installed. Windows closes the app to install it.</summary>
    Installing,
    InstallFailed,
    CheckFailed,
}

internal enum StoreInstallOutcome
{
    Completed,
    Canceled,
    Failed,
}

/// <param name="Version">The update's version.</param>
/// <param name="CanInstallSilently">False when the user turned off automatic app updates in the Store, or is on a
/// metered network: then only an install the user confirms is allowed.</param>
internal sealed record StoreUpdateCheck(Version Version, bool CanInstallSilently);

/// <summary>The Microsoft Store, as far as updating this app goes. Call on the UI thread.</summary>
internal interface IStoreUpdateClient
{
    /// <returns>Null when the Store has no newer version of this app.</returns>
    Task<StoreUpdateCheck?> CheckAsync();

    /// <summary>Downloads the update found by the last check, without any Store dialog. The app keeps running.</summary>
    Task<StoreInstallOutcome> DownloadSilentlyAsync();

    /// <summary>Installs what <see cref="DownloadSilentlyAsync"/> downloaded. Windows closes the app to install, so
    /// normally this never returns.</summary>
    Task<StoreInstallOutcome> InstallDownloadedAsync();

    /// <summary>Downloads and installs behind the Store's own dialog, which the user can cancel. Normally this never
    /// returns either.</summary>
    Task<StoreInstallOutcome> InstallWithPromptAsync();
}

/// <summary>
/// Starts the app again after an update. Windows closes the app to install one and does not start it again: its
/// request to close doesn't reach an app that runs as administrator, so it ends the process, and the restart an app
/// can register for (see <see cref="AppRestart"/>) did not happen either when tried on Windows 10.
/// </summary>
internal interface IAppRelaunch
{
    /// <summary>From now on, and for a limited time, keeps starting the app until a copy is running.</summary>
    void Schedule();

    void Cancel();
}

/// <summary>What has to be remembered about updates from one run to the next.</summary>
internal interface IStoreUpdateMemory
{
    /// <summary>The version the user was last told about; empty for none.</summary>
    string NotifiedVersion { get; set; }

    /// <summary>The version last installed without asking; empty for none.</summary>
    string AttemptedVersion { get; set; }
}

/// <summary>
/// Updates the Store (MSIX) build while it runs. The Store updates apps by itself, but only once they are closed, and
/// this one sits in the tray from sign-in to shutdown. So the app looks for an update itself: on its own schedule it
/// installs one without asking when that is allowed and nothing is on screen to interrupt, and otherwise tells the
/// user once per version and leaves an install button in Settings. UI thread only.
/// </summary>
internal sealed class StoreUpdateService
{
    private readonly IStoreUpdateClient client;
    private readonly IAppRelaunch relaunch;
    private readonly IStoreUpdateMemory memory;
    private readonly Func<bool> canRestartNow;
    private bool isBusy;

    /// <param name="canRestartNow">False while closing the app would interrupt the user (its window is open, a
    /// recording is running).</param>
    public StoreUpdateService(IStoreUpdateClient client, IAppRelaunch relaunch, IStoreUpdateMemory memory, Func<bool> canRestartNow)
    {
        this.client = client;
        this.relaunch = relaunch;
        this.memory = memory;
        this.canRestartNow = canRestartNow;
    }

    public StoreUpdateStatus Status { get; private set; }

    /// <summary>The update's version while <see cref="Status"/> is about one; otherwise null.</summary>
    public Version? AvailableVersion { get; private set; }

    public event Action? Changed;

    /// <summary>An update needs the user to install it. Raised once per version, across runs.</summary>
    public event Action<Version>? UserActionNeeded;

    /// <summary>Call at startup: whatever restart an earlier run scheduled has done its work. Any thread.</summary>
    public void ForgetRelaunch() => relaunch.Cancel();

    /// <param name="automatic">True for the app's own scheduled check, which installs without asking when it may and
    /// says nothing when there is no update. False for the user's "Check for updates", which only reports.</param>
    public async Task CheckAsync(bool automatic)
    {
        if (isBusy)
            return;

        isBusy = true;
        try
        {
            if (!automatic)
                Set(StoreUpdateStatus.Checking, null);

            StoreUpdateCheck? update;
            try
            {
                update = await client.CheckAsync();
            }
            catch (Exception ex)
            {
                EventLogger.Error("Failed to check the Microsoft Store for an update", ex);
                // A check nobody asked for fails quietly, and keeps what an earlier one found.
                if (!automatic)
                    Set(StoreUpdateStatus.CheckFailed, null);
                return;
            }

            if (update == null)
            {
                Set(automatic ? StoreUpdateStatus.None : StoreUpdateStatus.UpToDate, null);
                return;
            }

            if (!automatic)
            {
                Set(StoreUpdateStatus.Available, update.Version);
                return;
            }

            // An install that was tried and didn't take (the same version is on offer again) is left to the user:
            // every try closes the app.
            string version = update.Version.ToString();
            if (update.CanInstallSilently && memory.AttemptedVersion != version && canRestartNow())
            {
                Set(StoreUpdateStatus.Installing, update.Version);
                await InstallSilentlyAsync(update.Version);
            }

            Set(StoreUpdateStatus.Available, update.Version);
            if (memory.NotifiedVersion != version)
            {
                memory.NotifiedVersion = version;
                UserActionNeeded?.Invoke(update.Version);
            }
        }
        finally
        {
            isBusy = false;
        }
    }

    /// <summary>The user's "Install update": installs the update found by the last check, behind the Store's dialog.</summary>
    public async Task InstallAsync()
    {
        if (isBusy || AvailableVersion is not { } version)
            return;

        isBusy = true;
        try
        {
            Set(StoreUpdateStatus.Installing, version);
            relaunch.Schedule();
            StoreInstallOutcome outcome = await Try(client.InstallWithPromptAsync);
            if (outcome == StoreInstallOutcome.Completed)
                return;

            relaunch.Cancel();
            Set(outcome == StoreInstallOutcome.Canceled ? StoreUpdateStatus.Available : StoreUpdateStatus.InstallFailed, version);
        }
        finally
        {
            isBusy = false;
        }
    }

    /// <summary>Returns only if the update was not installed, or not yet.</summary>
    private async Task InstallSilentlyAsync(Version version)
    {
        EventLogger.Info($"Downloading update {version} from the Microsoft Store");
        StoreInstallOutcome outcome = await Try(client.DownloadSilentlyAsync);
        if (outcome != StoreInstallOutcome.Completed)
            return;

        // The download took a while: the user may have opened the window since.
        if (!canRestartNow())
            return;

        EventLogger.Info($"Installing update {version}; Windows closes the app to do it");
        // Saved before the install, which ends the process without warning.
        memory.AttemptedVersion = version.ToString();
        relaunch.Schedule();
        outcome = await Try(client.InstallDownloadedAsync);

        EventLogger.Warn($"The install of update {version} returned {outcome} with the app still running");
        if (outcome != StoreInstallOutcome.Completed)
            relaunch.Cancel();
    }

    private static async Task<StoreInstallOutcome> Try(Func<Task<StoreInstallOutcome>> step)
    {
        try
        {
            return await step();
        }
        catch (Exception ex)
        {
            EventLogger.Error("Failed to download or install an update from the Microsoft Store", ex);
            return StoreInstallOutcome.Failed;
        }
    }

    private void Set(StoreUpdateStatus status, Version? version)
    {
        if (Status == status && AvailableVersion == version)
            return;

        Status = status;
        AvailableVersion = version;
        Changed?.Invoke();
    }
}
