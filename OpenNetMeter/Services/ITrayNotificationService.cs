using System;
using Avalonia.Controls;
using OpenNetMeter.ViewModels;

namespace OpenNetMeter.Services;

public interface ITrayNotificationService : IDisposable
{
    void ShowMinimizedToTrayOnce(Window mainWindow);

    /// <summary>Call on the UI thread. <paramref name="onClick"/> runs there too, if the user clicks the notification.</summary>
    void ShowUsageLimitAlert(Window mainWindow, UsageLimitAlert alert, Action onClick);
}
