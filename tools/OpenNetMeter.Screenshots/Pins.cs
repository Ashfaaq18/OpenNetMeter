using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;

namespace OpenNetMeter.Screenshots;

/// <summary>A numbered marker's place on an image, in percent of its width and height.</summary>
internal sealed record Pin(int N, double X, double Y);

/// <summary>
/// Works out where a scene's numbered markers go, from the controls they point at. The markers then follow the
/// controls when the layout changes, instead of being measured by hand on every new image.
/// </summary>
internal static class Pins
{
    private static readonly double[] DefaultAt = [0, 0.5];
    private static readonly double[] DefaultOffset = [-18, 0];

    /// <param name="frame">The part of the window the image shows, in the window's (enlarged) pixels.</param>
    /// <param name="scale">Image pixels per device-independent pixel.</param>
    public static List<Pin> Resolve(Scene scene, Window window, Rect frame, double scale)
    {
        var pins = new List<Pin>();
        if (scene.Pins.Count == 0)
            return pins;

        var targets = Targets(window, frame);
        foreach (var spec in scene.Pins)
        {
            if (spec.On == null)
            {
                pins.Add(new Pin(spec.N, spec.X!.Value, spec.Y!.Value));
                continue;
            }

            var box = Find(scene, spec, targets).Box;
            var at = spec.At is { Length: 2 } ? spec.At : DefaultAt;
            var offset = spec.Offset is { Length: 2 } ? spec.Offset : DefaultOffset;
            var x = box.X + box.Width * at[0] + offset[0] * scale - frame.X;
            var y = box.Y + box.Height * at[1] + offset[1] * scale - frame.Y;
            // A marker is about 3% of a window image wide; keep all of it on the image.
            pins.Add(new Pin(spec.N, Percent(x, frame.Width), Percent(y, frame.Height)));
        }

        return pins.OrderBy(p => p.N).ToList();
    }

    /// <summary>The fixed places of a scene the app doesn't draw (an HTML report, a hand-made image).</summary>
    public static List<Pin> Fixed(Scene scene) =>
        scene.Pins.OrderBy(p => p.N).Select(p => new Pin(p.N, p.X!.Value, p.Y!.Value)).ToList();

    /// <summary>Everything a pin's "on" could name in this window, for --describe.</summary>
    public static IEnumerable<string> Describe(Window window, Rect frame)
    {
        var targets = Targets(window, frame);
        var lines = new List<(Rect Box, string Selector)>();

        foreach (var group in targets.Where(t => t.Text != null).GroupBy(t => t.Text!))
        {
            var matches = Outermost(group.ToList());
            for (var i = 0; i < matches.Count; i++)
                lines.Add((matches[i].Box, $"text:{group.Key}{(matches.Count > 1 ? $"#{i + 1}" : string.Empty)}"));
        }

        // Names starting with PART_ are pieces of a control's template; the control itself is the thing to point at.
        foreach (var group in targets.Where(t => !string.IsNullOrEmpty(t.Control.Name) && !t.Control.Name.StartsWith("PART_", StringComparison.Ordinal)).GroupBy(t => t.Control.Name!))
        {
            var matches = group.ToList();
            for (var i = 0; i < matches.Count; i++)
                lines.Add((matches[i].Box, $"name:{group.Key}{(matches.Count > 1 ? $"#{i + 1}" : string.Empty)}"));
        }

        // The app's own classes and the controls a user operates; every Border and Grid would only be noise.
        foreach (var group in targets.Where(t => t.Control.GetType().Namespace?.StartsWith("OpenNetMeter", StringComparison.Ordinal) == true
                                                 || t.Control is Button or ToggleSwitch or ComboBox or Slider or NumericUpDown or DatePicker)
                     .GroupBy(t => t.Control.GetType().Name))
        {
            var matches = group.ToList();
            for (var i = 0; i < matches.Count; i++)
                lines.Add((matches[i].Box, $"type:{group.Key}{(matches.Count > 1 ? $"#{i + 1}" : string.Empty)}"));
        }

        return lines
            .OrderBy(l => Math.Round(l.Box.Y / 8)).ThenBy(l => l.Box.X)
            .Select(l => string.Create(CultureInfo.InvariantCulture,
                $"  {l.Selector,-52} at {Percent(l.Box.X - frame.X, frame.Width),5:0.0}% {Percent(l.Box.Y - frame.Y, frame.Height),5:0.0}%, {Percent(l.Box.Width, frame.Width, clamp: false):0.0}% x {Percent(l.Box.Height, frame.Height, clamp: false):0.0}%"));
    }

    private sealed record Target(Control Control, Rect Box, string? Text);

    private static Target Find(Scene scene, PinSpec spec, List<Target> targets)
    {
        var selector = spec.On!;
        var index = 1;
        var hash = selector.LastIndexOf('#');
        if (hash > 0 && int.TryParse(selector.AsSpan(hash + 1), NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) && parsed > 0)
        {
            index = parsed;
            selector = selector[..hash];
        }

        var colon = selector.IndexOf(':');
        var kind = colon < 0 ? string.Empty : selector[..colon];
        var value = colon < 0 ? string.Empty : selector[(colon + 1)..];
        var matches = kind switch
        {
            "text" => Outermost(targets.Where(t => t.Text != null && Like(t.Text, value)).ToList()),
            "name" => targets.Where(t => t.Control.Name == value).ToList(),
            "type" => targets.Where(t => t.Control.GetType().Name == value).ToList(),
            _ => throw new InvalidDataException($"Scene \"{scene.Id}\" pin {spec.N}: \"{spec.On}\" should start with text:, name: or type:.")
        };

        if (matches.Count == 0)
            throw new InvalidDataException($"Scene \"{scene.Id}\" pin {spec.N}: nothing in the image matches \"{selector}\". Run with --only {scene.Id} --describe (the script: -Only {scene.Id} -Describe) to list what can be pointed at.");
        if (index > matches.Count)
            throw new InvalidDataException($"Scene \"{scene.Id}\" pin {spec.N}: \"{spec.On}\" asks for match {index}, but only {matches.Count} match.");

        return matches[index - 1];
    }

    /// <summary>
    /// A text that holds data (a date, an amount, the network's name) is named by the part that stays the same:
    /// "Connected*" is a text starting with that, "*Stop" one ending with it, "*of*" one containing it.
    /// </summary>
    private static bool Like(string text, string pattern)
    {
        var open = pattern.StartsWith('*');
        var close = pattern.Length > 1 && pattern.EndsWith('*');
        var part = pattern[(open ? 1 : 0)..(close ? pattern.Length - 1 : pattern.Length)];
        return (open, close) switch
        {
            (true, true) => text.Contains(part, StringComparison.Ordinal),
            (true, false) => text.EndsWith(part, StringComparison.Ordinal),
            (false, true) => text.StartsWith(part, StringComparison.Ordinal),
            _ => text == part
        };
    }

    /// <summary>
    /// A button showing a text and the text block inside it both show that text; they are one thing to point at, and
    /// the outer one is it.
    /// </summary>
    private static List<Target> Outermost(List<Target> matches) =>
        matches.Where(m => !matches.Any(other => !ReferenceEquals(other, m) && other.Control.IsVisualAncestorOf(m.Control))).ToList();

    /// <summary>The controls that are really in the image, in reading order.</summary>
    private static List<Target> Targets(Window window, Rect frame)
    {
        var targets = new List<Target>();
        foreach (var control in window.GetVisualDescendants().OfType<Control>())
        {
            if (!control.IsEffectivelyVisible || control.Bounds.Width <= 0 || control.Bounds.Height <= 0)
                continue;
            if (BoxInWindow(control, window) is not { } box)
                continue;

            // What a scrolled list has moved out of sight is still "visible" to the control itself.
            var seen = box.Intersect(frame);
            for (var parent = control.GetVisualParent(); parent != null && seen.Width > 0 && seen.Height > 0; parent = parent.GetVisualParent())
            {
                if (parent is Control { ClipToBounds: true } clipping && BoxInWindow(clipping, window) is { } clip)
                    seen = seen.Intersect(clip);
            }

            if (seen.Width < 1 || seen.Height < 1)
                continue;

            targets.Add(new Target(control, box, TextOf(control)));
        }

        // Rows first (a few pixels of difference in height is still the same row), then left to right.
        return targets.OrderBy(t => Math.Round(t.Box.Y / 8)).ThenBy(t => t.Box.X).ToList();
    }

    private static Rect? BoxInWindow(Control control, Window window)
    {
        var topLeft = control.TranslatePoint(default, window);
        var bottomRight = control.TranslatePoint(new Point(control.Bounds.Width, control.Bounds.Height), window);
        return topLeft is { } a && bottomRight is { } b ? new Rect(a, b).Normalize() : null;
    }

    private static string? TextOf(Control control)
    {
        var text = control switch
        {
            // A text block built from runs ("REC " and the time, say) shows all of them as one text.
            TextBlock block => string.IsNullOrEmpty(block.Text) ? block.Inlines?.Text : block.Text,
            TextBox box => string.IsNullOrEmpty(box.Text) ? box.Watermark : box.Text,
            HeaderedContentControl { Header: string header } => header,
            ContentControl { Content: string content } => content,
            _ => null
        };

        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }

    private static double Percent(double value, double of, bool clamp = true)
    {
        var percent = value / of * 100;
        return Math.Round(clamp ? Math.Clamp(percent, 1.5, 98.5) : percent, 1);
    }
}
