using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using OpenNetMeter.Services;
using OpenNetMeter.Utilities;
using OpenNetMeter.ViewModels;

namespace OpenNetMeter.Views;

/// <summary>
/// The mini widget inside the taskbar. A click opens the main window; dragging slides the widget along the taskbar
/// (the host decides where it may go), and a right-click opens the same menu as the floating widget.
/// </summary>
public partial class TaskbarWidgetWindow : Window
{
    // How far the pointer has to travel, in device-independent pixels, before a press becomes a drag, not a click.
    private const double DragThreshold = 6;

    private PixelPoint pressOrigin;
    private bool pressed;
    private bool dragging;

    public TaskbarWidgetWindow()
    {
        InitializeComponent();
    }

    /// <summary>False where the widget's place is fixed (a classic taskbar makes one space for it).</summary>
    public bool CanDrag { get; set; } = true;

    public event Action? DragStarted;

    /// <summary>How far the pointer is from where the drag began, in screen pixels.</summary>
    public event Action<PixelPoint>? DragMoved;

    public event Action? DragEnded;

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }

    private void Chrome_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        var properties = e.GetCurrentPoint(this).Properties;
        if (properties.IsRightButtonPressed)
        {
            // This is a child of the taskbar, so Windows never activates it and the context menu wouldn't learn that
            // the user clicked somewhere else. With the keyboard focus here, losing it closes the menu.
            TakeFocus();
            return;
        }

        if (!properties.IsLeftButtonPressed || sender is not IInputElement chrome)
            return;

        // The pointer's position on screen, not in the window: the window moves under the pointer during a drag.
        pressOrigin = WidgetNative.GetCursorPosition();
        pressed = true;
        dragging = false;
        e.Pointer.Capture(chrome);
    }

    private void Chrome_PointerMoved(object? sender, PointerEventArgs e)
    {
        if (!pressed)
            return;

        var delta = WidgetNative.GetCursorPosition() - pressOrigin;
        if (!dragging)
        {
            var threshold = DragThreshold * RenderScaling;
            if (!CanDrag || Math.Max(Math.Abs(delta.X), Math.Abs(delta.Y)) < threshold)
                return;

            dragging = true;
            DragStarted?.Invoke();
        }

        DragMoved?.Invoke(delta);
    }

    private void Chrome_PointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (!pressed)
            return;

        var wasDragging = dragging;
        pressed = false;
        dragging = false;
        e.Pointer.Capture(null);

        if (wasDragging)
        {
            DragEnded?.Invoke();
            return;
        }

        if (e.InitialPressMouseButton == MouseButton.Left && DataContext is MiniWidgetViewModel viewModel)
            viewModel.OpenMainWindowCommand.Execute(null);
    }

    private void Chrome_PointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        if (!pressed)
            return;

        var wasDragging = dragging;
        pressed = false;
        dragging = false;
        if (wasDragging)
            DragEnded?.Invoke();
    }

    private void TakeFocus()
    {
        try
        {
            var handle = TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
            if (handle != IntPtr.Zero)
                WidgetNative.SetFocus(handle);
        }
        catch (Exception ex)
        {
            EventLogger.Error("Failed to focus the taskbar widget", ex);
        }
    }
}
