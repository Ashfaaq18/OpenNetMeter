using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Threading;
using OpenNetMeter.Localization;
using OpenNetMeter.Utilities;
using OpenNetMeter.ViewModels;

namespace OpenNetMeter.Services;

[SupportedOSPlatform("windows")]
public sealed class WindowsTrayNotificationService : ITrayNotificationService
{
    private const uint NIM_ADD = 0x00000000;
    private const uint NIM_MODIFY = 0x00000001;
    private const uint NIM_DELETE = 0x00000002;

    private const uint NIF_MESSAGE = 0x00000001;
    private const uint NIF_ICON = 0x00000002;
    private const uint NIF_TIP = 0x00000004;
    private const uint NIF_INFO = 0x00000010;

    private const uint NIIF_NONE = 0x00000000;

    // Sent to the window as the callback message's lParam.
    private const int NIN_BALLOONUSERCLICK = 0x0405;
    private const int WM_LBUTTONUP = 0x0202;

    // WM_APP range, so it can't clash with a system message.
    private const uint CallbackMessage = 0x8000 + 0x4F4E;

    // Each notification has an icon of its own: they can be up at the same time, and removing one's icon must not
    // take the other's notification with it.
    private readonly Balloon minimizedHint = new(0x4F4E4D);
    private readonly Balloon usageLimitAlert = new(0x4F4E4E);

    private bool hasShownMinimizedNotification;
    private bool isListeningForClicks;
#if WINDOWS
    private WindowsToastNotifier? toastNotifier;
#endif

    public void ShowMinimizedToTrayOnce(Window mainWindow)
    {
        if (hasShownMinimizedNotification)
            return;

        hasShownMinimizedNotification = Show(
            minimizedHint, mainWindow, string.Empty, Strings.Tray_Minimized, TimeSpan.FromSeconds(5), onClick: null);
    }

    /// <summary>
    /// A Windows toast; the limit's stays on screen until it is dismissed, the early warning's for the usual few
    /// seconds. Falls back to a tray icon's notification, like the hint above, if Windows can't show it.
    /// </summary>
    public void ShowUsageLimitAlert(Window mainWindow, UsageLimitAlert alert, Action onClick) =>
        ShowAlert(mainWindow, alert.Title, alert.Message, alert.IsLimitReached, onClick);

    /// <summary>Shown like the usage limit's and in the same place, so one replaces the other. Stays until dismissed.</summary>
    public void ShowUpdateAvailable(Window mainWindow, string title, string message, Action onClick) =>
        ShowAlert(mainWindow, title, message, untilDismissed: true, onClick);

    private async void ShowAlert(Window mainWindow, string title, string message, bool untilDismissed, Action onClick)
    {
        try
        {
            // Off the UI thread: the first toast loads the Windows Runtime and writes the app's registration.
            if (!await Task.Run(TryShowToast))
                ShowFallback();
        }
        catch (Exception ex)
        {
            EventLogger.Error("Failed to show a notification", ex);
        }

        bool TryShowToast()
        {
#if WINDOWS
            if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763))
            {
                toastNotifier ??= new WindowsToastNotifier();
                return toastNotifier.TryShow(
                    title,
                    message,
                    untilDismissed,
                    onClick: () => Dispatcher.UIThread.Post(onClick),
                    onFailed: () => Dispatcher.UIThread.Post(ShowFallback));
            }
#endif
            return false;
        }

        // Windows drops this kind of notification when its icon goes, so the icon stays longer than the hint's.
        void ShowFallback() =>
            Show(usageLimitAlert, mainWindow, title, message, TimeSpan.FromSeconds(60), onClick);
    }

    public void Dispose()
    {
        // Without this an icon that is still up would stay in the tray after the app has gone.
        Remove(minimizedHint);
        Remove(usageLimitAlert);
#if WINDOWS
        if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763))
            toastNotifier?.Dispose();
#endif
    }

    private bool Show(Balloon balloon, Window mainWindow, string title, string message, TimeSpan duration, Action? onClick)
    {
        try
        {
            var handle = mainWindow.TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
            if (handle == IntPtr.Zero)
                return false;

            // An earlier notification of the same kind may still be up.
            Remove(balloon);
            if (onClick != null)
                ListenForClicks(mainWindow);

            balloon.Icon = LoadNotificationIcon();
            balloon.Handle = handle;
            balloon.OnClick = onClick;

            var addData = CreateNotifyIconData(balloon);
            addData.uFlags = NIF_ICON | NIF_TIP | NIF_MESSAGE;
            addData.uCallbackMessage = CallbackMessage;
            addData.szTip = "OpenNetMeter";

            if (!Shell_NotifyIcon(NIM_ADD, ref addData))
            {
                balloon.Release();
                return false;
            }

            var infoData = CreateNotifyIconData(balloon);
            infoData.uFlags = NIF_INFO;
            infoData.szInfo = message;
            infoData.szInfoTitle = title;
            infoData.dwInfoFlags = NIIF_NONE;
            infoData.uTimeoutOrVersion = 1000;

            Shell_NotifyIcon(NIM_MODIFY, ref infoData);

            _ = RemoveLaterAsync(balloon, balloon.Version, duration);
            return true;
        }
        catch (Exception ex)
        {
            EventLogger.Error("Failed to show a tray notification", ex);
            return false;
        }
    }

    private void ListenForClicks(Window mainWindow)
    {
        if (isListeningForClicks)
            return;

        Win32Properties.AddWndProcHookCallback(mainWindow, OnWindowMessage);
        isListeningForClicks = true;
    }

    private IntPtr OnWindowMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg != CallbackMessage)
            return IntPtr.Zero;

        handled = true;
        var isClick = (int)lParam.ToInt64() is NIN_BALLOONUSERCLICK or WM_LBUTTONUP;
        if (isClick && (uint)wParam.ToInt64() == usageLimitAlert.Id && usageLimitAlert.OnClick is { } onClick)
        {
            // Not from inside the window procedure: opening the window sends it messages of its own.
            Dispatcher.UIThread.Post(() =>
            {
                Remove(usageLimitAlert);
                onClick();
            });
        }

        return IntPtr.Zero;
    }

    private static async Task RemoveLaterAsync(Balloon balloon, int version, TimeSpan delay)
    {
        await Task.Delay(delay);

        // Already removed, or replaced by a newer notification that has its own timer.
        if (balloon.Version == version)
            Remove(balloon);
    }

    private static void Remove(Balloon balloon)
    {
        if (balloon.Icon == null)
            return;

        try
        {
            var deleteData = CreateNotifyIconData(balloon);
            Shell_NotifyIcon(NIM_DELETE, ref deleteData);
        }
        catch (Exception ex)
        {
            EventLogger.Error("Failed to remove tray notification icon", ex);
        }
        finally
        {
            balloon.Release();
        }
    }

    private static Icon LoadNotificationIcon()
    {
        string? processPath = Environment.ProcessPath;
        if (!string.IsNullOrWhiteSpace(processPath) && System.IO.File.Exists(processPath))
        {
            var icon = Icon.ExtractAssociatedIcon(processPath);
            if (icon != null)
                return (Icon)icon.Clone();
        }

        return (Icon)SystemIcons.Application.Clone();
    }

    private static NOTIFYICONDATA CreateNotifyIconData(Balloon balloon)
    {
        return new NOTIFYICONDATA
        {
            cbSize = (uint)Marshal.SizeOf<NOTIFYICONDATA>(),
            hWnd = balloon.Handle,
            uID = balloon.Id,
            hIcon = balloon.Icon?.Handle ?? IntPtr.Zero
        };
    }

    /// <summary>A temporary tray icon and the notification attached to it. UI thread only.</summary>
    private sealed class Balloon(uint id)
    {
        public uint Id { get; } = id;
        public IntPtr Handle { get; set; }
        public Icon? Icon { get; set; }
        public Action? OnClick { get; set; }

        /// <summary>Changes on every release, so a delayed removal can tell whether it is still about this notification.</summary>
        public int Version { get; private set; }

        public void Release()
        {
            Icon?.Dispose();
            Icon = null;
            OnClick = null;
            Version++;
        }
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern bool Shell_NotifyIcon(uint dwMessage, ref NOTIFYICONDATA lpData);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NOTIFYICONDATA
    {
        public uint cbSize;
        public IntPtr hWnd;
        public uint uID;
        public uint uFlags;
        public uint uCallbackMessage;
        public IntPtr hIcon;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string szTip;

        public uint dwState;
        public uint dwStateMask;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
        public string szInfo;

        public uint uTimeoutOrVersion;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string szInfoTitle;

        public uint dwInfoFlags;
        public Guid guidItem;
        public IntPtr hBalloonIcon;
    }
}
