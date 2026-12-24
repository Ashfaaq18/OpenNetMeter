using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform;
using OpenNetMeter.Localization;
using OpenNetMeter.Views;
using OpenNetMeter.Utilities;

namespace OpenNetMeter.Services;

public sealed class WindowsTrayService : ITrayService
{
    private readonly TrayIcon trayIcon;
    private readonly NativeMenuItem resetPositionsItem = new();
    private readonly NativeMenuItem showMiniWidgetItem = new();
    private readonly NativeMenuItem openItem = new();
    private readonly NativeMenuItem exitItem = new();

    public WindowsTrayService(
        Application application,
        IClassicDesktopStyleApplicationLifetime desktop,
        MainWindow mainWindow,
        IMiniWidgetService miniWidgetService)
    {
        var menu = new NativeMenu();
        UpdateTexts();
        Localizer.LanguageChanged += UpdateTexts;

        resetPositionsItem.Click += (_, _) => mainWindow.ResetWindowPositions();
        menu.Add(resetPositionsItem);

        showMiniWidgetItem.Click += (_, _) => miniWidgetService.Show();
        menu.Add(showMiniWidgetItem);

        menu.Add(new NativeMenuItemSeparator());

        openItem.Click += (_, _) => mainWindow.OpenFromTray();
        menu.Add(openItem);

        exitItem.Click += (_, _) =>
        {
            mainWindow.PrepareForExit();
            desktop.Shutdown();
        };
        menu.Add(exitItem);

        using var iconStream = AssetLoader.Open(new Uri("avares://OpenNetMeter/Assets/x48.png"));
        trayIcon = new TrayIcon
        {
            ToolTipText = "OpenNetMeter",
            Menu = menu,
            Icon = new WindowIcon(iconStream),
            IsVisible = true
        };

        trayIcon.Clicked += (_, _) => mainWindow.OpenFromTray();
        TrayIcon.SetIcons(application, new TrayIcons { trayIcon });
    }

    private void UpdateTexts()
    {
        resetPositionsItem.Header = Strings.Tray_ResetPositions;
        showMiniWidgetItem.Header = Strings.Tray_ShowMiniWidget;
        openItem.Header = Strings.Tray_Open;
        exitItem.Header = Strings.Tray_Exit;
    }

    public void Dispose()
    {
        Localizer.LanguageChanged -= UpdateTexts;
        try
        {
            trayIcon.IsVisible = false;
            trayIcon.Dispose();
        }
        catch (Exception ex)
        {
            EventLogger.Error("Failed to dispose tray icon", ex);
        }
    }
}

