using System;
using System.Runtime.Versioning;
using Microsoft.Win32;

namespace OpenNetMeter.Services;

/// <summary>What Windows is set to that changes how the widget should look or sit in the taskbar.</summary>
[SupportedOSPlatform("windows")]
internal static class WindowsTaskbarSettings
{
    private const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const string ExplorerAdvancedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";

    /// <summary>
    /// The taskbar is light, so text on it has to be dark. This is the Windows mode ("system" theme), which can
    /// differ from the app mode and from OpenNetMeter's own dark mode setting.
    /// </summary>
    public static bool IsTaskbarLight() => ReadDword(PersonalizeKey, "SystemUsesLightTheme", fallback: 0) != 0;

    /// <summary>
    /// Windows 11 shows its Widgets button (the weather) right before the notification area when the taskbar icons
    /// are left-aligned, where the mini widget would otherwise go. With centred icons it is at the far left.
    /// </summary>
    public static bool IsWidgetsButtonNextToNotifyArea()
    {
        // Both default to on / centred when Windows has never written them.
        var widgetsShown = ReadDword(ExplorerAdvancedKey, "TaskbarDa", fallback: 1) != 0;
        var leftAligned = ReadDword(ExplorerAdvancedKey, "TaskbarAl", fallback: 1) == 0;
        return widgetsShown && leftAligned;
    }

    private static int ReadDword(string keyPath, string name, int fallback)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(keyPath);
            return key?.GetValue(name) is int value ? value : fallback;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or System.IO.IOException)
        {
            return fallback;
        }
    }
}
