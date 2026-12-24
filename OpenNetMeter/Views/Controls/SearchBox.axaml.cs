using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace OpenNetMeter.Views.Controls;

/// <summary>
/// A small text box for filtering a list as you type, with a clear button. Esc clears it too; with nothing to
/// clear, Esc is left for whatever is behind the box.
/// </summary>
public partial class SearchBox : UserControl
{
    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<SearchBox, string?>(nameof(Text), defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<string?> WatermarkProperty =
        AvaloniaProperty.Register<SearchBox, string?>(nameof(Watermark));

    public SearchBox()
    {
        InitializeComponent();

        // Tunnel: before the text box (or a window key binding) gets to act on the key.
        AddHandler(KeyDownEvent, OnPreviewKeyDown, RoutingStrategies.Tunnel);
    }

    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public string? Watermark
    {
        get => GetValue(WatermarkProperty);
        set => SetValue(WatermarkProperty, value);
    }

    /// <summary>Puts the caret in the box with its text selected, ready to be typed over.</summary>
    public void FocusInput()
    {
        InputBox.Focus(NavigationMethod.Tab);
        InputBox.SelectAll();
    }

    /// <summary>
    /// Goes to the search box under <paramref name="root"/> that is on screen and usable; false when there is none
    /// (a page without one, or one that is disabled behind a dialog).
    /// </summary>
    public static bool FocusFirstIn(Visual root)
    {
        var searchBox = root.GetVisualDescendants().OfType<SearchBox>()
            .FirstOrDefault(box => box.IsEffectivelyVisible && box.IsEffectivelyEnabled);
        if (searchBox == null)
            return false;

        searchBox.FocusInput();
        return true;
    }

    private void OnPreviewKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape || e.KeyModifiers != KeyModifiers.None || string.IsNullOrEmpty(Text))
            return;

        Clear();
        e.Handled = true;
    }

    private void Clear_Click(object? sender, RoutedEventArgs e)
    {
        Clear();
        InputBox.Focus();
    }

    private void Clear() => SetCurrentValue(TextProperty, string.Empty);
}
