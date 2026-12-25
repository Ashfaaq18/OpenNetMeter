using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace OpenNetMeter.Screenshots;

/// <summary>One image the run produced.</summary>
/// <param name="Changed">False when the file on disk already had exactly these bytes and was left alone.</param>
/// <param name="Pins">Where the scene's numbered markers are on this image.</param>
internal sealed record Shot(Scene Scene, string Theme, string Path, int Width, int Height, bool Changed, IReadOnlyList<Pin> Pins)
{
    public string SceneId => Scene.Id;
    public string Title => Scene.Title;
    public string FileName => System.IO.Path.GetFileName(Path);
}

/// <summary>Running the UI thread by hand, and turning a window into a PNG.</summary>
internal static class Renderer
{
    /// <summary>Runs everything queued on the UI thread: bindings, layout, posted work.</summary>
    public static void Pump() => Dispatcher.UIThread.RunJobs();

    /// <summary>Runs layout and one frame (which is when animation callbacks run), then whatever that queued.</summary>
    public static void Frame()
    {
        Pump();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        Pump();
    }

    /// <summary>Keeps the UI thread running until background work the app started has handed its result back.</summary>
    public static void Wait(Func<Task> current)
    {
        // The app replaces the task when a newer request overtakes it, so wait for whichever is latest.
        Task task;
        do
        {
            task = current();
            WaitUntil(() => task.IsCompleted, "a background read", TimeSpan.FromSeconds(20));
            Pump();
        }
        while (!ReferenceEquals(task, current()));
    }

    public static void WaitUntil(Func<bool> condition, string what, TimeSpan timeout)
    {
        var started = Environment.TickCount64;
        while (true)
        {
            Pump();
            if (condition())
                return;
            if (Environment.TickCount64 - started > timeout.TotalMilliseconds)
                throw new TimeoutException($"Timed out waiting for {what}.");
            Thread.Sleep(2);
        }
    }

    /// <summary>
    /// Makes a window that hasn't been shown yet draw everything <paramref name="scale"/> times as large, the way a
    /// high-DPI display would: its content is laid out at its normal size and enlarged as vectors, so text and lines
    /// stay sharp. (The headless platform has no display scaling of its own, and rendering a window straight into a
    /// bitmap at a higher DPI draws the inside of rounded, clipped panels at the wrong size.)
    /// </summary>
    public static void Enlarge(Window window, double scale)
    {
        if (window.Content is not Control content)
            throw new InvalidOperationException("The window has no content to enlarge.");

        window.Content = null;
        window.Content = new LayoutTransformControl
        {
            LayoutTransform = new ScaleTransform(scale, scale),
            Child = content
        };

        if (!double.IsNaN(window.Width))
            window.Width *= scale;
        if (!double.IsNaN(window.Height))
            window.Height *= scale;
        window.MinWidth *= scale;
        window.MinHeight *= scale;
    }

    /// <summary>
    /// The frame a shown window draws, as the app's own renderer produces it. With a <paramref name="margin"/> (in
    /// pixels) the canvas is that much larger than the window, and it is transparent unless a
    /// <paramref name="backdrop"/> fills it.
    /// </summary>
    public static Bitmap Capture(Window window, Thickness margin = default, Color? backdrop = null)
    {
        Frame();
        // The renderer repaints only what changed, and the edge of such a partial repaint can leave a pixel or two
        // a shade different from a full one. Which partial repaints happened depends on when the app's background
        // reads finished, so the same scene could come out in two versions. Repainting everything once, last,
        // makes the image depend on the final state only.
        foreach (var visual in window.GetVisualDescendants().Prepend(window))
            visual.InvalidateVisual();
        Frame();

        var frame = window.CaptureRenderedFrame()
            ?? throw new InvalidOperationException("The window drew no frame; was it shown?");
        if (margin == default && backdrop == null)
            return frame;

        using (frame)
        {
            var size = frame.PixelSize;
            var full = new PixelSize(
                size.Width + (int)Math.Round(margin.Left + margin.Right),
                size.Height + (int)Math.Round(margin.Top + margin.Bottom));
            var framed = new RenderTargetBitmap(full);
            using var context = framed.CreateDrawingContext();
            if (backdrop is { } colour)
                context.FillRectangle(new SolidColorBrush(colour), new Rect(0, 0, full.Width, full.Height));
            context.DrawImage(frame, new Rect(Math.Round(margin.Left), Math.Round(margin.Top), size.Width, size.Height));
            return framed;
        }
    }

    /// <summary>The part of a captured frame that <paramref name="control"/> covers, in whole pixels.</summary>
    /// <param name="origin">Where in the frame the returned image starts.</param>
    public static Bitmap CropTo(Bitmap frame, Window window, Control control, out PixelPoint origin)
    {
        var topLeft = control.TranslatePoint(default, window) ?? throw new InvalidOperationException("The control is not in the window.");
        var bottomRight = control.TranslatePoint(new Point(control.Bounds.Width, control.Bounds.Height), window)!.Value;
        var left = Math.Max(0, (int)Math.Round(topLeft.X));
        var top = Math.Max(0, (int)Math.Round(topLeft.Y));
        var width = Math.Min(frame.PixelSize.Width, (int)Math.Round(bottomRight.X)) - left;
        var height = Math.Min(frame.PixelSize.Height, (int)Math.Round(bottomRight.Y)) - top;
        if (width < 1 || height < 1)
            throw new InvalidOperationException("The control has no visible area to crop to.");
        origin = new PixelPoint(left, top);

        using (frame)
        {
            var cropped = new RenderTargetBitmap(new PixelSize(width, height));
            using var context = cropped.CreateDrawingContext();
            context.DrawImage(frame, new Rect(left, top, width, height), new Rect(0, 0, width, height));
            return cropped;
        }
    }

    /// <summary>
    /// Writes the bitmap as a PNG, unless the file already holds exactly the same bytes: a run that changed nothing
    /// then leaves the files (and so git) untouched.
    /// </summary>
    public static bool Save(Bitmap bitmap, string path)
    {
        using var encoded = new MemoryStream();
        bitmap.Save(encoded);
        var bytes = encoded.ToArray();

        if (File.Exists(path) && File.ReadAllBytes(path).AsSpan().SequenceEqual(bytes))
            return false;

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, bytes);
        return true;
    }

    /// <summary>Copies a file unless the destination already holds the same bytes. True when it wrote.</summary>
    public static bool CopyIfDifferent(string source, string destination)
    {
        var bytes = File.ReadAllBytes(source);
        if (File.Exists(destination) && File.ReadAllBytes(destination).AsSpan().SequenceEqual(bytes))
            return false;

        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        File.WriteAllBytes(destination, bytes);
        return true;
    }

    /// <summary>Writes a text file (UTF-8, LF line ends) unless it already says exactly this. True when it wrote.</summary>
    public static bool WriteTextIfDifferent(string path, string text)
    {
        text = text.ReplaceLineEndings("\n");
        if (File.Exists(path) && File.ReadAllText(path) == text)
            return false;

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text, new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        return true;
    }
}
