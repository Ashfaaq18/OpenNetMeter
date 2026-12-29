using System;
using Avalonia.Controls;
using OpenNetMeter.ViewModels;

namespace OpenNetMeter.Services;

public sealed class PlaceholderTrayNotificationService : ITrayNotificationService
{
    public void ShowMinimizedToTrayOnce(Window mainWindow)
    {
    }

    public void ShowUsageLimitAlert(Window mainWindow, UsageLimitAlert alert, Action onClick)
    {
    }

    public void ShowUpdateAvailable(Window mainWindow, string title, string message, Action onClick)
    {
    }

    public void Dispose()
    {
    }
}
