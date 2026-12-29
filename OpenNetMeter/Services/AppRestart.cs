using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using OpenNetMeter.Utilities;

namespace OpenNetMeter.Services;

/// <summary>
/// Asks Windows to start the app again after it closed it to install an update, which is what Microsoft documents
/// for a packaged desktop app. Windows only does so for an app that had been running for a minute, and on Windows 10
/// 22H2 it did not restart this one at all (see Installer/Msix/README.md), so an update the app starts itself does
/// not rely on it: <see cref="IAppRelaunch"/> does that job. This stays for the Windows versions where it works, and
/// for updates the app did not start (the user's own "Update" in the Store).
/// </summary>
[SupportedOSPlatform("windows")]
internal static class AppRestart
{
    // Not after a crash, a hang or a restart of the PC (the Start-with-Windows task covers that one): updates only.
    private const int RestartNoCrash = 1;
    private const int RestartNoHang = 2;
    private const int RestartNoReboot = 8;

    /// <summary>The arguments of the restarted copy: back in the tray, as after sign-in.</summary>
    internal const string Arguments = "/StartMinimized";

    public static void RegisterForUpdates()
    {
        try
        {
            int result = RegisterApplicationRestart(Arguments, RestartNoCrash | RestartNoHang | RestartNoReboot);
            if (result != 0)
                EventLogger.Warn($"Could not register the app for a restart after an update (0x{result:X8})");
        }
        catch (Exception ex)
        {
            EventLogger.Error("Failed to register the app for a restart after an update", ex);
        }
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern int RegisterApplicationRestart(string? commandLine, int flags);
}
