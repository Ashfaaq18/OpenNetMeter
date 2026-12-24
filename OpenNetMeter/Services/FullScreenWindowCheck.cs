using System;
using Avalonia;

namespace OpenNetMeter.Services;

/// <summary>
/// Decides whether a window is a full-screen app (a video, a game, a presentation) covering a monitor, as opposed to
/// the desktop, a shell overlay or an ordinary maximized window. The floating mini widget hides while one is showing.
/// </summary>
internal static class FullScreenWindowCheck
{
    // Shell windows that span a whole monitor without being a full-screen app: the desktop, the taskbars, and the
    // Alt+Tab, Task View and Start surfaces (which are only up for a moment).
    private static readonly string[] ShellClasses =
    [
        "Progman",
        "WorkerW",
        "Shell_TrayWnd",
        "Shell_SecondaryTrayWnd",
        "XamlExplorerHostIslandWindow",
        "MultitaskingViewFrame",
        "ForegroundStaging",
        "Windows.UI.Core.CoreWindow",
    ];

    /// <param name="className">The window's class name.</param>
    /// <param name="window">The window's bounds on the virtual screen.</param>
    /// <param name="monitor">The whole monitor (not just its work area).</param>
    /// <param name="maximizedWithFrame">
    /// A maximized window that still has its caption or sizing frame. It only reaches the monitor's edges when the
    /// taskbar hides itself, and it is not a full-screen app then either.
    /// </param>
    public static bool IsFullScreen(string className, PixelRect window, PixelRect monitor, bool maximizedWithFrame)
    {
        if (maximizedWithFrame || monitor.Width <= 0 || monitor.Height <= 0)
            return false;

        if (Array.IndexOf(ShellClasses, className) >= 0)
            return false;

        return window.X <= monitor.X &&
               window.Y <= monitor.Y &&
               window.Right >= monitor.Right &&
               window.Bottom >= monitor.Bottom;
    }
}
