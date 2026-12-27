using System;
using Avalonia;

namespace OpenNetMeter.Services;

/// <summary>
/// Keeps the main window on a screen that is smaller than the window was designed for (a small display, or a large
/// display scale). The window draws its own title bar, so one that starts above the screen's top edge can't be
/// dragged back. Pure arithmetic: sizes in device-independent units, rectangles in screen pixels.
/// </summary>
internal static class WindowFit
{
    /// <summary>
    /// The smallest the window may be on a screen: its designed minimum, or the screen's working area where that is
    /// smaller.
    /// </summary>
    public static Size MinSize(Size designedMin, PixelSize workingArea, double scaling)
    {
        if (scaling <= 0)
            return designedMin;

        return new Size(
            Math.Min(designedMin.Width, workingArea.Width / scaling),
            Math.Min(designedMin.Height, workingArea.Height / scaling));
    }

    /// <summary>
    /// The window's bounds with its title bar on the screen. A window that is larger than the working area, or starts
    /// above it, is made to fit and brought wholly inside. Any other window keeps its place, so one the user left
    /// partly off a side or the bottom stays there.
    /// </summary>
    public static PixelRect Fit(PixelRect window, PixelRect workingArea)
    {
        var width = Math.Min(window.Width, workingArea.Width);
        var height = Math.Min(window.Height, workingArea.Height);
        if (width == window.Width && height == window.Height && window.Y >= workingArea.Y)
            return window;

        return new PixelRect(
            Math.Clamp(window.X, workingArea.X, workingArea.Right - width),
            Math.Clamp(window.Y, workingArea.Y, workingArea.Bottom - height),
            width,
            height);
    }

    /// <summary>The window in the middle of the working area, no larger than it.</summary>
    public static PixelRect Center(PixelSize window, PixelRect workingArea)
    {
        var width = Math.Min(window.Width, workingArea.Width);
        var height = Math.Min(window.Height, workingArea.Height);
        return new PixelRect(
            workingArea.X + (workingArea.Width - width) / 2,
            workingArea.Y + (workingArea.Height - height) / 2,
            width,
            height);
    }
}
