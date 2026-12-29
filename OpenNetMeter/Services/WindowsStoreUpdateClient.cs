using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Versioning;
using System.Threading.Tasks;
using OpenNetMeter.Utilities;
using Windows.Services.Store;

namespace OpenNetMeter.Services;

/// <summary>
/// The Store's own update API (Windows.Services.Store). It only answers for a copy installed from the Store: a
/// package registered for testing has no Store licence, and gets no updates or an error.
/// </summary>
[SupportedOSPlatform("windows10.0.17763.0")]
internal sealed class WindowsStoreUpdateClient : IStoreUpdateClient
{
    private readonly Func<IntPtr> getOwnerWindow;
    private StoreContext? context;
    private IReadOnlyList<StorePackageUpdate> updates = [];

    /// <param name="getOwnerWindow">The window the Store's dialog belongs to; zero while there is none.</param>
    public WindowsStoreUpdateClient(Func<IntPtr> getOwnerWindow)
    {
        this.getOwnerWindow = getOwnerWindow;
    }

    public async Task<StoreUpdateCheck?> CheckAsync()
    {
        StoreContext store = GetContext();
        updates = await store.GetAppAndOptionalStorePackageUpdatesAsync();
        if (updates.Count == 0)
            return null;

        Version version = updates.Max(update => ToVersion(update.Package.Id.Version))!;
        bool canInstallSilently = store.CanSilentlyDownloadStorePackageUpdates;
        EventLogger.Info($"The Microsoft Store has update {version} (silent install allowed: {canInstallSilently})");
        return new StoreUpdateCheck(version, canInstallSilently);
    }

    public async Task<StoreInstallOutcome> DownloadSilentlyAsync()
    {
        StorePackageUpdateResult result = await GetContext().TrySilentDownloadStorePackageUpdatesAsync(updates);
        return ToOutcome(result.OverallState);
    }

    /// <summary>The same call downloads too, if it has to; after the download above it only installs.</summary>
    public async Task<StoreInstallOutcome> InstallDownloadedAsync()
    {
        StorePackageUpdateResult result = await GetContext().TrySilentDownloadAndInstallStorePackageUpdatesAsync(updates);
        return ToOutcome(result.OverallState);
    }

    public async Task<StoreInstallOutcome> InstallWithPromptAsync()
    {
        StorePackageUpdateResult result = await GetContext().RequestDownloadAndInstallStorePackageUpdatesAsync(updates);
        return ToOutcome(result.OverallState);
    }

    /// <summary>
    /// A desktop app has to say which window the Store's dialogs belong to. The window may not exist at the first
    /// check (a start in the tray), so this is repeated until there is one.
    /// </summary>
    private StoreContext GetContext()
    {
        context ??= StoreContext.GetDefault();

        IntPtr owner = getOwnerWindow();
        if (owner != IntPtr.Zero)
            WinRT.Interop.InitializeWithWindow.Initialize(context, owner);

        return context;
    }

    private static Version ToVersion(Windows.ApplicationModel.PackageVersion version) =>
        new(version.Major, version.Minor, version.Build, version.Revision);

    private static StoreInstallOutcome ToOutcome(StorePackageUpdateState state)
    {
        switch (state)
        {
            case StorePackageUpdateState.Completed:
                return StoreInstallOutcome.Completed;
            case StorePackageUpdateState.Canceled:
                return StoreInstallOutcome.Canceled;
            default:
                EventLogger.Warn($"The Microsoft Store did not install the update: {state}");
                return StoreInstallOutcome.Failed;
        }
    }
}
