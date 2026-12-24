using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;

namespace OpenNetMeter.Services;

/// <summary>
/// Puts a window's content on screen as a layered window with per-pixel transparency.
/// <para>
/// The widget in the taskbar is a child window of the taskbar, which belongs to Explorer. The app renders without the
/// GPU, straight into its windows, and a child window drawn that way ends up underneath the taskbar's own content. A
/// layered child window is composed on top instead, so the content is rendered to a bitmap here and handed to Windows
/// with its transparency.
/// </para>
/// </summary>
internal sealed class LayeredWindowPresenter : IDisposable
{
    private const int UlwAlpha = 2;
    private const byte AcSrcAlpha = 1;

    private IntPtr memoryDc;
    private IntPtr bitmap;
    private IntPtr previousBitmap;
    private IntPtr bits;
    private PixelSize surfaceSize;

    /// <summary>
    /// Renders <paramref name="window"/> at its current size and shows the result in <paramref name="hwnd"/>.
    /// Returns false if Windows refused the update.
    /// </summary>
    public bool Present(Window window, IntPtr hwnd)
    {
        var size = WidgetNative.GetScreenRect(hwnd).Size;
        if (size.Width <= 0 || size.Height <= 0)
            return true;

        if (!EnsureSurface(size))
            return false;

        var dpi = 96 * window.RenderScaling;
        using (var target = new RenderTargetBitmap(size, new Vector(dpi, dpi)))
        {
            target.Render(window);
            var stride = size.Width * 4;
            // Skia's render targets are premultiplied BGRA on Windows, which is what a layered window takes.
            target.CopyPixels(new PixelRect(size), bits, stride * size.Height, stride);
        }

        var windowSize = new WidgetNative.Size { Width = size.Width, Height = size.Height };
        var source = new WidgetNative.Point();
        var blend = new WidgetNative.BlendFunction { SourceConstantAlpha = 255, AlphaFormat = AcSrcAlpha };
        return WidgetNative.UpdateLayeredWindow(hwnd, IntPtr.Zero, IntPtr.Zero, ref windowSize, memoryDc, ref source, 0, ref blend, UlwAlpha);
    }

    public void Dispose() => ReleaseSurface();

    private bool EnsureSurface(PixelSize size)
    {
        if (size == surfaceSize && bitmap != IntPtr.Zero)
            return true;

        ReleaseSurface();

        var screenDc = WidgetNative.GetDC(IntPtr.Zero);
        try
        {
            memoryDc = WidgetNative.CreateCompatibleDC(screenDc);
        }
        finally
        {
            WidgetNative.ReleaseDC(IntPtr.Zero, screenDc);
        }

        if (memoryDc == IntPtr.Zero)
            return false;

        // A negative height makes the rows run top to bottom, like the rendered bitmap's.
        var info = new WidgetNative.BitmapInfoHeader
        {
            Size = System.Runtime.InteropServices.Marshal.SizeOf<WidgetNative.BitmapInfoHeader>(),
            Width = size.Width,
            Height = -size.Height,
            Planes = 1,
            BitCount = 32,
        };
        bitmap = WidgetNative.CreateDIBSection(memoryDc, ref info, 0, out bits, IntPtr.Zero, 0);
        if (bitmap == IntPtr.Zero)
        {
            ReleaseSurface();
            return false;
        }

        previousBitmap = WidgetNative.SelectObject(memoryDc, bitmap);
        surfaceSize = size;
        return true;
    }

    private void ReleaseSurface()
    {
        if (memoryDc != IntPtr.Zero)
        {
            if (previousBitmap != IntPtr.Zero)
                WidgetNative.SelectObject(memoryDc, previousBitmap);
            WidgetNative.DeleteDC(memoryDc);
        }

        if (bitmap != IntPtr.Zero)
            WidgetNative.DeleteObject(bitmap);

        memoryDc = IntPtr.Zero;
        bitmap = IntPtr.Zero;
        previousBitmap = IntPtr.Zero;
        bits = IntPtr.Zero;
        surfaceSize = default;
    }
}
