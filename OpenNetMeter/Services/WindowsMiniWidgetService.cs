using System;
using Avalonia;
using Avalonia.Controls;
using OpenNetMeter.ViewModels;
using OpenNetMeter.Views;
using OpenNetMeter.Properties;
using OpenNetMeter.Utilities;

namespace OpenNetMeter.Services;

public sealed class WindowsMiniWidgetService : IMiniWidgetService
{
    // The widget appears before the main window is built, so it asks for the window only when it needs it.
    private readonly Func<MainWindow> getMainWindow;
    private readonly MiniWidgetViewModel viewModel;
    private readonly MiniWidgetWindow window;
    private readonly WindowsWidgetZOrderHelper zOrderHelper;
    private readonly WindowsTaskbarWidgetHost taskbarHost;
    private bool positionTrackingEnabled;
    private bool restoringPosition;
    // The widget is wanted on screen, wherever it lives.
    private bool shown;
    // The taskbar wouldn't take the widget, so it floats until the app restarts.
    private bool taskbarUnavailable;

    public event Action<bool>? VisibilityChanged;

    public WindowsMiniWidgetService(MiniWidgetViewModel viewModel, Func<MainWindow> getMainWindow)
    {
        this.getMainWindow = getMainWindow;
        this.viewModel = viewModel;
        window = new MiniWidgetWindow
        {
            DataContext = viewModel
        };
        zOrderHelper = new WindowsWidgetZOrderHelper(window)
        {
            HideInFullScreen = SettingsManager.Current.MiniWidgetHideInFullScreen
        };
        taskbarHost = new WindowsTaskbarWidgetHost(viewModel);
        taskbarHost.Failed += TaskbarHost_Failed;
        taskbarHost.RoomChanged += TaskbarHost_RoomChanged;

        viewModel.SetActions(OpenMainWindow, Hide);
        window.Opened += Window_Opened;
        window.PositionChanged += Window_PositionChanged;
    }

    private bool WantsTaskbar =>
        !taskbarUnavailable && SettingsManager.Current.MiniWidgetPlacement == MiniWidgetPlacement.Taskbar;

    /// <summary>The widget is in the taskbar, or will be as soon as Explorer has one. Not so while it has no room there.</summary>
    private bool IsInTaskbar => taskbarHost.IsActive && taskbarHost.HasRoom;

    public void Show()
    {
        try
        {
            shown = true;
            Place(activateFloating: true);
            VisibilityChanged?.Invoke(true);
        }
        catch (Exception ex)
        {
            EventLogger.Error("Failed to show mini widget window", ex);
        }
    }

    public void Hide()
    {
        try
        {
            shown = false;
            taskbarHost.Hide();
            HideFloating();
            VisibilityChanged?.Invoke(false);
        }
        catch (Exception ex)
        {
            EventLogger.Error("Failed to hide mini widget window", ex);
        }
    }

    public void ApplySettings()
    {
        try
        {
            zOrderHelper.HideInFullScreen = SettingsManager.Current.MiniWidgetHideInFullScreen;
            if (shown)
                Place(activateFloating: false);
        }
        catch (Exception ex)
        {
            EventLogger.Error("Failed to apply the mini widget's settings", ex);
        }
    }

    /// <summary>Shows the widget where the settings say: in the taskbar, or as the floating window.</summary>
    private void Place(bool activateFloating)
    {
        if (WantsTaskbar)
        {
            taskbarHost.Show();
            // A Windows 10 taskbar with no room for the widget: it floats, and the host moves it in when there is room.
            if (taskbarHost.HasRoom)
                HideFloating();
            else
                ShowFloating(activateFloating);
        }
        else
        {
            taskbarHost.Hide();
            ShowFloating(activateFloating);
        }

        // Not WantsTaskbar: showing it in the taskbar may just have failed.
        viewModel.SetPlacement(IsInTaskbar, waitingForTaskbar: WantsTaskbar && !taskbarHost.HasRoom);
    }

    private void ShowFloating(bool activate)
    {
        if (!window.IsVisible)
        {
            // Position first, so the widget is never on screen at the default spot and then moved.
            RestoreSavedPosition();
            window.Show();
        }
        else if (activate)
        {
            window.Activate();
        }

        zOrderHelper.Start();
    }

    private void HideFloating()
    {
        if (window.IsVisible)
            window.Hide();

        zOrderHelper.Stop();
    }

    private void TaskbarHost_Failed()
    {
        try
        {
            taskbarUnavailable = true;
            if (shown)
                Place(activateFloating: false);
        }
        catch (Exception ex)
        {
            EventLogger.Error("Failed to fall back to the floating mini widget", ex);
        }
    }

    private void TaskbarHost_RoomChanged()
    {
        try
        {
            if (shown)
                Place(activateFloating: false);
        }
        catch (Exception ex)
        {
            EventLogger.Error("Failed to move the mini widget after the taskbar's room changed", ex);
        }
    }

    public void RefreshAppearance(bool darkMode, int transparency)
    {
        viewModel.RefreshBackground(darkMode, transparency);
    }

    public void ResetPosition(Window mainWindow)
    {
        try
        {
            restoringPosition = true;
            taskbarHost.ResetOffset();

            var mainWidth = Math.Max(1, (int)Math.Round(mainWindow.Bounds.Width));
            var mainHeight = Math.Max(1, (int)Math.Round(mainWindow.Bounds.Height));
            var widgetWidth = Math.Max(1, (int)Math.Round(window.Bounds.Width > 0 ? window.Bounds.Width : window.Width));
            var widgetHeight = Math.Max(1, (int)Math.Round(window.Bounds.Height > 0 ? window.Bounds.Height : window.Height));

            var x = mainWindow.Position.X + (mainWidth / 2) - (widgetWidth / 2);
            var y = mainWindow.Position.Y + (mainHeight / 2) - (widgetHeight / 2);

            window.Position = new PixelPoint(x, y);
            SaveWindowPosition();
        }
        catch (Exception ex)
        {
            EventLogger.Error("Failed to reset mini widget window position", ex);
        }
        finally
        {
            restoringPosition = false;
        }
    }

    public void EnsurePositionOnScreen(Window mainWindow)
    {
        try
        {
            // The floating window has no position worth checking while the widget is in the taskbar.
            if (IsInTaskbar)
                return;

            if (!SettingsManager.Current.MiniWidgetPositionInitialized || !IsWindowInBounds(window))
                ResetPosition(mainWindow);
        }
        catch (Exception ex)
        {
            EventLogger.Error("Failed to validate mini widget window position", ex);
        }
    }

    public void Dispose()
    {
        try
        {
            taskbarHost.Dispose();
            zOrderHelper.Dispose();
            window.Close();
        }
        catch (Exception ex)
        {
            EventLogger.Error("Failed to dispose mini widget window", ex);
        }
    }

    private void OpenMainWindow()
    {
        try
        {
            // The same open as the tray's, which also copes with the main window being pre-warmed at that moment.
            getMainWindow().OpenFromTray();
        }
        catch (Exception ex)
        {
            EventLogger.Error("Failed to open main window from mini widget", ex);
        }
    }

    private void RestoreSavedPosition()
    {
        if (!SettingsManager.Current.MiniWidgetPositionInitialized)
            return;

        try
        {
            restoringPosition = true;
            window.Position = new PixelPoint(SettingsManager.Current.MiniWidgetPosX, SettingsManager.Current.MiniWidgetPosY);
        }
        catch (Exception ex)
        {
            EventLogger.Error("Failed to restore mini widget window position", ex);
        }
        finally
        {
            restoringPosition = false;
        }
    }

    private void Window_Opened(object? sender, EventArgs e)
    {
        try
        {
            // Nothing saved yet (first run): record where the window opened. A saved position was applied before Show.
            if (!SettingsManager.Current.MiniWidgetPositionInitialized)
                SaveWindowPosition();

            positionTrackingEnabled = true;
        }
        catch (Exception ex)
        {
            EventLogger.Error("Failed to record mini widget window position", ex);
        }
    }

    private void Window_PositionChanged(object? sender, PixelPointEventArgs e)
    {
        if (restoringPosition || !positionTrackingEnabled)
            return;

        try
        {
            SaveWindowPosition();
        }
        catch (Exception ex)
        {
            EventLogger.Error("Failed to save mini widget window position", ex);
        }
    }

    private void SaveWindowPosition()
    {
        SettingsManager.Current.MiniWidgetPosX = window.Position.X;
        SettingsManager.Current.MiniWidgetPosY = window.Position.Y;
        SettingsManager.Current.MiniWidgetPositionInitialized = true;
        // In the background: this runs for every pointer move of a drag, and the file write would hold each one up.
        SettingsManager.SaveInBackground();
    }

    private static bool IsWindowInBounds(Window target)
    {
        var screens = target.Screens?.All;
        if (screens is null || screens.Count == 0)
            return true;

        var width = Math.Max(1, (int)Math.Round(target.Bounds.Width > 0 ? target.Bounds.Width : target.Width));
        var height = Math.Max(1, (int)Math.Round(target.Bounds.Height > 0 ? target.Bounds.Height : target.Height));
        const int margin = 32;

        foreach (var screen in screens)
        {
            // Use full screen bounds here, not WorkingArea, so a widget intentionally
            // positioned over the taskbar is still considered a valid persisted position.
            var area = screen.Bounds;
            var areaRight = area.X + area.Width;
            var areaBottom = area.Y + area.Height;
            var targetRight = target.Position.X + width;
            var targetBottom = target.Position.Y + height;

            if (area.X < targetRight - margin &&
                areaRight > target.Position.X + margin &&
                area.Y < targetBottom - margin &&
                areaBottom > target.Position.Y + margin)
            {
                return true;
            }
        }

        return false;
    }
}

