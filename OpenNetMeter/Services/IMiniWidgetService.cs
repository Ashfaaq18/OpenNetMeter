using Avalonia.Controls;

namespace OpenNetMeter.Services;

public interface IMiniWidgetService : System.IDisposable
{
    event System.Action<bool>? VisibilityChanged;

    void Show();
    void Hide();
    /// <summary>Re-reads the widget's settings (where it lives, hiding in full screen) and applies them.</summary>
    void ApplySettings();
    void RefreshAppearance(bool darkMode, int transparency);
    void ResetPosition(Window mainWindow);
    void EnsurePositionOnScreen(Window mainWindow);
}

