using System;
using System.IO;
using System.Runtime.Versioning;
using System.Xml.Linq;
using Avalonia.Platform;
using Microsoft.Win32;
using OpenNetMeter.Properties;
using OpenNetMeter.Utilities;
using Windows.Data.Xml.Dom;
using Windows.UI.Notifications;

namespace OpenNetMeter.Services;

/// <summary>
/// Shows Windows toasts. Unlike a tray icon's notification they need no icon of their own, stay in the notification
/// centre, and can stay on screen until they are dismissed. One at a time: a new toast replaces the last one.
/// </summary>
[SupportedOSPlatform("windows10.0.17763.0")]
internal sealed class WindowsToastNotifier : IDisposable
{
    /// <summary>
    /// Who the toasts are from when the app isn't a Store package (a package has an identity of its own).
    /// The installer removes this key on uninstall (Installer/Product.wxs), so keep the two in step.
    /// </summary>
    internal const string AppId = "Ashfaaq18.OpenNetMeter";
    private const string RegistrationKey = @"Software\Classes\AppUserModelId\" + AppId;
    private const string IconFileName = "notification-icon.png";
    private const string Tag = "usage-limit";
    private const string DismissArgument = "dismiss";

    private readonly object sync = new();
    // Kept for its events: a toast that is garbage collected no longer reports clicks.
    private ToastNotification? current;
    private bool isRegistered;
    private bool isDisposed;

    /// <param name="title">First line.</param>
    /// <param name="message">Text below it.</param>
    /// <param name="untilDismissed">Stay on screen until the user reacts, instead of the usual few seconds.</param>
    /// <param name="onClick">The toast or its Open button was clicked. Called on a worker thread.</param>
    /// <param name="onFailed">Windows accepted the toast but then couldn't show it. Called on a worker thread.</param>
    /// <returns>False if the toast couldn't be handed to Windows.</returns>
    public bool TryShow(string title, string message, bool untilDismissed, Action onClick, Action onFailed)
    {
        try
        {
            lock (sync)
            {
                if (isDisposed)
                    return false;

                RegisterAppOnce();

                var xml = new XmlDocument();
                xml.LoadXml(BuildXml(title, message, untilDismissed));
                var toast = new ToastNotification(xml) { Tag = Tag };
                var notifier = CreateNotifier();
                toast.Activated += (_, e) =>
                {
                    if (IsOpenRequest((e as ToastActivatedEventArgs)?.Arguments))
                        onClick();
                };
                toast.Failed += (_, e) =>
                {
                    EventLogger.Error("Windows failed to show a notification", e.ErrorCode);
                    // Turned off by the user: not something to work around.
                    if (!IsTurnedOff(notifier))
                        onFailed();
                };

                notifier.Show(toast);
                current = toast;
                return true;
            }
        }
        catch (Exception ex)
        {
            EventLogger.Error("Failed to show a Windows notification", ex);
            return false;
        }
    }

    public void Dispose()
    {
        lock (sync)
        {
            isDisposed = true;
            if (current == null)
                return;

            current = null;
            try
            {
                // Its buttons lead nowhere once the app is gone.
                if (AppPackage.IsPackaged)
                    ToastNotificationManager.History.Remove(Tag);
                else
                    ToastNotificationManager.History.Remove(Tag, string.Empty, AppId);
            }
            catch (Exception ex)
            {
                EventLogger.Error("Failed to remove a Windows notification", ex);
            }
        }
    }

    internal static string BuildXml(string title, string message, bool untilDismissed)
    {
        var toast = new XElement("toast",
            new XElement("visual",
                new XElement("binding",
                    new XAttribute("template", "ToastGeneric"),
                    new XElement("text", title),
                    new XElement("text", message))));

        if (untilDismissed)
        {
            // A reminder stays up until the user reacts, but Windows only honours that if the toast has a button.
            toast.Add(
                new XAttribute("scenario", "reminder"),
                new XElement("actions",
                    new XElement("action",
                        new XAttribute("content", "Open OpenNetMeter"),
                        new XAttribute("arguments", "open")),
                    new XElement("action",
                        new XAttribute("content", "Dismiss"),
                        new XAttribute("arguments", DismissArgument),
                        new XAttribute("activationType", "system"))));
        }

        return toast.ToString(SaveOptions.DisableFormatting);
    }

    /// <summary>
    /// Windows closes the toast itself when Dismiss is clicked, but still reports that click as an activation. Anything
    /// else is the Open button or the toast's body.
    /// </summary>
    internal static bool IsOpenRequest(string? arguments) => arguments != DismissArgument;

    private static ToastNotifier CreateNotifier() => AppPackage.IsPackaged
        ? ToastNotificationManager.CreateToastNotifier()
        : ToastNotificationManager.CreateToastNotifier(AppId);

    private static bool IsTurnedOff(ToastNotifier notifier)
    {
        try
        {
            return notifier.Setting != NotificationSetting.Enabled;
        }
        catch (Exception)
        {
            // Windows has no setting for an app that never showed a notification.
            return false;
        }
    }

    /// <summary>Tells Windows the name and icon to show for <see cref="AppId"/>. Per user, and not for Store packages.</summary>
    private void RegisterAppOnce()
    {
        if (isRegistered || AppPackage.IsPackaged)
            return;

        // Windows reads the icon from a file, and the app is a single exe.
        var iconPath = Path.Combine(Global.GetFilePath(), IconFileName);
        if (!File.Exists(iconPath))
        {
            using var source = AssetLoader.Open(new Uri("avares://OpenNetMeter/Assets/x48.png"));
            using var target = File.Create(iconPath);
            source.CopyTo(target);
        }

        using var key = Registry.CurrentUser.CreateSubKey(RegistrationKey);
        key.SetValue("DisplayName", Global.AppName);
        key.SetValue("IconUri", iconPath);
        isRegistered = true;
    }
}
