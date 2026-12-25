using System.Globalization;
using System.Net;
using System.Text;

namespace OpenNetMeter.Screenshots;

/// <summary>
/// index.html next to the images: every image of the run on one page, with the numbered markers drawn where the
/// website will draw them, to look over before anything is published. It carries no date, so an unchanged run
/// leaves it unchanged too.
/// </summary>
internal static class ContactSheet
{
    public static void Write(string path, string baseDirectory, Manifest manifest, IReadOnlyList<Shot> shots, IReadOnlyList<Composed> composed)
    {
        var html = new StringBuilder();
        html.Append(
            """
            <!DOCTYPE html>
            <html lang="en">
            <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>OpenNetMeter screenshots</title>
            <style>
              :root { color-scheme: light dark; --bg: #f3f4f6; --card: #fff; --text: #1f2937; --muted: #6b7280; --line: #d9dde3; }
              @media (prefers-color-scheme: dark) { :root { --bg: #14171b; --card: #1c2026; --text: #e7eaee; --muted: #98a3b1; --line: #2e343c; } }
              body { margin: 0; padding: 24px; background: var(--bg); color: var(--text); font: 14px/1.5 "Segoe UI", system-ui, sans-serif; }
              h1 { font-size: 20px; margin: 0 0 4px; }
              h1.part { margin-top: 36px; }
              p.note { color: var(--muted); margin: 0 0 24px; max-width: 80ch; }
              section { background: var(--card); border: 1px solid var(--line); border-radius: 10px; padding: 16px; margin-bottom: 20px; }
              h2 { font-size: 15px; margin: 0; }
              h2 code { font: 12px Consolas, monospace; color: var(--muted); margin-left: 8px; }
              h2 span { font-size: 11px; font-weight: 600; margin-left: 8px; padding: 2px 8px; border-radius: 99px; border: 1px solid var(--line); color: var(--muted); }
              .shots { display: flex; flex-wrap: wrap; gap: 16px; margin-top: 12px; align-items: flex-start; }
              figure { margin: 0; min-width: 0; }
              .frame { position: relative; display: inline-block; max-width: 100%; }
              .frame img { display: block; max-width: 100%; height: auto; border: 1px solid var(--line);
                           background: repeating-conic-gradient(#8883 0% 25%, transparent 0% 50%) 0 0 / 16px 16px; }
              .frame b { position: absolute; transform: translate(-50%, -50%); width: 20px; height: 20px; border-radius: 50%;
                         background: #f97316; color: #0f172a; font: 700 10px/20px "Segoe UI", sans-serif; text-align: center;
                         box-shadow: 0 0 0 2px #0f172acc; }
              figcaption { color: var(--muted); font-size: 12px; margin-top: 4px; }
            </style>
            </head>
            <body>
            <h1>OpenNetMeter screenshots</h1>

            """);
        html.Append(CultureInfo.InvariantCulture,
            $"<p class=\"note\">Made by <code>tools\\OpenNetMeter.Screenshots\\capture-screenshots.ps1</code> from <code>shots.json</code> beside it, with demo data frozen at {manifest.Now:yyyy-MM-dd HH:mm}. Captured images are shown at their size on screen; the files are {manifest.Scale:0.##} times that. A checked background is transparency. Orange numbers are the markers the website draws.</p>\n");

        foreach (var scene in shots.GroupBy(s => s.SceneId))
        {
            var first = scene.First();
            html.Append(CultureInfo.InvariantCulture, $"<section>\n<h2>{Encode(first.Title.Length > 0 ? first.Title : first.SceneId)}<code>{Encode(first.SceneId)}</code>");
            foreach (var destination in first.Scene.For)
                html.Append(CultureInfo.InvariantCulture, $"<span>{Encode(destination)}</span>");
            html.Append("</h2>\n<div class=\"shots\">\n");

            foreach (var shot in scene)
            {
                var source = Relative(baseDirectory, shot.Path);
                // A hand-made image or a browser's has its own scale; the size given here only keeps the page tidy.
                var scale = shot.Scene.Scale ?? manifest.Scale;
                var width = (int)Math.Round(shot.Width / scale);
                var height = (int)Math.Round(shot.Height / scale);
                html.Append(CultureInfo.InvariantCulture,
                    $"<figure><div class=\"frame\"><img src=\"{Encode(source)}\" width=\"{width}\" height=\"{height}\" alt=\"{Encode(first.Title)} ({shot.Theme})\" loading=\"lazy\">");
                foreach (var pin in shot.Pins)
                    html.Append(CultureInfo.InvariantCulture, $"<b style=\"left:{pin.X:0.#}%;top:{pin.Y:0.#}%\">{pin.N}</b>");
                html.Append(CultureInfo.InvariantCulture,
                    $"</div><figcaption>{Encode(source)} &middot; {shot.Width} &times; {shot.Height}</figcaption></figure>\n");
            }

            html.Append("</div>\n</section>\n");
        }

        if (composed.Count > 0)
        {
            html.Append("<h1 class=\"part\">Compositions</h1>\n<p class=\"note\">Store screenshots, social cards and Store art, shown at up to 960 pixels wide; the files are the size given.</p>\n");
            foreach (var folder in composed.GroupBy(c => c.Composition.Id.Split('/')[0]))
            {
                html.Append(CultureInfo.InvariantCulture, $"<section>\n<h2>{Encode(folder.Key)}</h2>\n<div class=\"shots\">\n");
                foreach (var item in folder)
                {
                    var source = Relative(baseDirectory, item.Path);
                    var width = Math.Min(960, item.Width);
                    var height = (int)Math.Round(item.Height * (width / (double)item.Width));
                    html.Append(CultureInfo.InvariantCulture,
                        $"<figure><div class=\"frame\"><img src=\"{Encode(source)}\" width=\"{width}\" height=\"{height}\" alt=\"{Encode(item.Composition.Headline ?? item.Composition.Id)}\" loading=\"lazy\"></div><figcaption>{Encode(source)} &middot; {item.Width} &times; {item.Height}</figcaption></figure>\n");
                }

                html.Append("</div>\n</section>\n");
            }
        }

        html.Append("</body>\n</html>\n");
        Renderer.WriteTextIfDifferent(path, html.ToString());
    }

    private static string Relative(string baseDirectory, string path) => Path.GetRelativePath(baseDirectory, path).Replace('\\', '/');

    private static string Encode(string text) => WebUtility.HtmlEncode(text);
}
