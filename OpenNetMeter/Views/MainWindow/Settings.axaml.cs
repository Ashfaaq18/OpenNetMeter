using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using OpenNetMeter.ViewModels;

namespace OpenNetMeter.Views.MainWindowTabs;

public partial class SettingsView : UserControl
{
    public SettingsView()
    {
        InitializeComponent();

        // The usage limit's number boxes apply on Enter, on leaving the box and on the arrows, not on every keystroke
        // (see UsageLimitSettingsViewModel). The box handles Enter itself, hence handledEventsToo.
        AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Bubble, handledEventsToo: true);
        AddHandler(LostFocusEvent, OnLostFocus, RoutingStrategies.Bubble, handledEventsToo: true);
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && IsInLimitInput(e.Source))
            CommitLimitInputs();
    }

    private void OnLostFocus(object? sender, RoutedEventArgs e)
    {
        if (IsInLimitInput(e.Source))
            CommitLimitInputs();
    }

    private void LimitInput_Spinned(object? sender, SpinEventArgs e) => CommitLimitInputs();

    private static bool IsInLimitInput(object? source) =>
        source is Control control &&
        (control as NumericUpDown ?? control.FindAncestorOfType<NumericUpDown>()) is { } box &&
        box.Classes.Contains("limitInput");

    // Posted: the box may only take over the typed or stepped value after raising the event.
    private void CommitLimitInputs() =>
        Dispatcher.UIThread.Post(() => (DataContext as SettingsViewModel)?.UsageLimit.CommitInputs());
}
