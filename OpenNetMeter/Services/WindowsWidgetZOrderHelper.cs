using System;
using System.Runtime.InteropServices;
using Avalonia.Controls;
using Avalonia.Threading;
using OpenNetMeter.Utilities;

namespace OpenNetMeter.Services;

internal sealed class WindowsWidgetZOrderHelper : IDisposable
{
    private static readonly IntPtr HwndTopMost = new(-1);
    private const int GwlpHwndParent = -8;
    private const string ShellTrayWindowClass = "Shell_TrayWnd";

    private readonly Window window;
    private readonly DispatcherTimer timer;
    // Hidden by this helper because a full-screen app is showing. The window stays "shown" to the rest of the app.
    private bool cloaked;

    /// <summary>
    /// Hide the widget while a full-screen app (a video, a game) covers its monitor, the way the taskbar does.
    /// </summary>
    public bool HideInFullScreen { get; set; } = true;

    public WindowsWidgetZOrderHelper(Window window)
    {
        this.window = window;
        timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        timer.Tick += Timer_Tick;
    }

    public void Start()
    {
        timer.Start();
    }

    public void Stop()
    {
        timer.Stop();
        SetCloaked(false);
    }

    public void Dispose()
    {
        timer.Stop();
        timer.Tick -= Timer_Tick;
    }

    private void SetCloaked(bool value)
    {
        if (cloaked == value)
            return;

        var windowHandle = window.TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
        // Cloaked rather than hidden: the widget's own state (and the setting that shows it) doesn't change.
        if (WindowsDwmCloak.TrySetCloaked(windowHandle, value) || !value)
            cloaked = value;
    }

    private bool IsFullScreenAppShowing(IntPtr windowHandle)
    {
        var monitor = WidgetNative.GetMonitorRect(windowHandle);
        if (monitor.Width <= 0 || monitor.Height <= 0)
            return false;

        // The foreground window is the usual case. The window in the middle of the widget's monitor covers a video
        // left playing full screen there while the user works on another monitor.
        var centre = new WidgetNative.Point { X = monitor.X + monitor.Width / 2, Y = monitor.Y + monitor.Height / 2 };
        var atCentre = WidgetNative.GetAncestor(WidgetNative.WindowFromPoint(centre), WidgetNative.GaRoot);
        return CoversMonitor(WidgetNative.GetForegroundWindow(), monitor) || CoversMonitor(atCentre, monitor);
    }

    private static bool CoversMonitor(IntPtr candidate, Avalonia.PixelRect monitor)
    {
        if (candidate == IntPtr.Zero || WidgetNative.IsOwnWindow(candidate))
            return false;

        var style = WidgetNative.GetStyle(candidate, WidgetNative.GwlStyle);
        var hasFrame = (style & WidgetNative.WsCaption) == WidgetNative.WsCaption || (style & WidgetNative.WsThickFrame) != 0;
        return FullScreenWindowCheck.IsFullScreen(
            WidgetNative.GetClassName(candidate),
            WidgetNative.GetScreenRect(candidate),
            monitor,
            maximizedWithFrame: hasFrame && WidgetNative.IsZoomed(candidate));
    }

    private void Timer_Tick(object? sender, EventArgs e)
    {
        try
        {
            var windowHandle = window.TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
            if (windowHandle == IntPtr.Zero)
                return;

            SetCloaked(HideInFullScreen && IsFullScreenAppShowing(windowHandle));
            if (cloaked)
                return;

            var shellTray = FindWindowEx(IntPtr.Zero, IntPtr.Zero, ShellTrayWindowClass, string.Empty);
            if (shellTray == IntPtr.Zero)
                return;

            var owner = GetWindowLongPtr(windowHandle, GwlpHwndParent);
            if (owner != shellTray)
                SetWindowLongPtr(windowHandle, GwlpHwndParent, shellTray);

            for (var current = windowHandle; current != IntPtr.Zero; current = GetWindow(current, 3))
            {
                if (current != shellTray)
                    continue;

                SetWindowPos(
                    windowHandle,
                    HwndTopMost,
                    0,
                    0,
                    0,
                    0,
                    0x4000 | 0x0010 | 0x0002 | 0x0001);
                break;
            }
        }
        catch (Exception ex)
        {
            EventLogger.Error("Failed to maintain mini widget z-order", ex);
        }
    }

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern IntPtr FindWindowEx(IntPtr hwndParent, IntPtr hwndChildAfter, string lpszClass, string lpszWindow);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr GetWindow(IntPtr hwnd, uint cmd);

    [DllImport("user32.dll", EntryPoint = "SetWindowPos")]
    private static extern IntPtr SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, int wFlags);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW", SetLastError = true)]
    private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW", SetLastError = true)]
    private static extern int SetWindowLong32(IntPtr hWnd, int nIndex, int dwNewLong);

    private static IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex)
    {
        return IntPtr.Size == 8
            ? GetWindowLongPtr64(hWnd, nIndex)
            : new IntPtr(GetWindowLong32(hWnd, nIndex));
    }

    private static IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong)
    {
        return IntPtr.Size == 8
            ? SetWindowLongPtr64(hWnd, nIndex, dwNewLong)
            : new IntPtr(SetWindowLong32(hWnd, nIndex, dwNewLong.ToInt32()));
    }
}

