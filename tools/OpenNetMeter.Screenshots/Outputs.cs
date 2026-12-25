using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace OpenNetMeter.Screenshots;

/// <summary>
/// Hands the captured images to the places that use them. Each place is a folder next to raw, holding the images of
/// the scenes whose "for" names it: site (the website, with a data file saying how large each image is and where its
/// numbered markers go) and github (the README).
/// </summary>
internal static class Outputs
{
    public const string SiteDataFile = "screenshots.json";

    /// <param name="fullRun">Every scene was captured, so files that no scene makes any more can be removed.</param>
    public static void Write(string outDirectory, Manifest manifest, IReadOnlyList<Shot> shots, bool fullRun, Action<string> log)
    {
        foreach (var destination in Manifest.Destinations)
        {
            var directory = Path.Combine(outDirectory, destination);
            var mine = shots.Where(s => s.Scene.For.Contains(destination)).ToList();
            foreach (var shot in mine)
            {
                if (Renderer.CopyIfDifferent(shot.Path, Path.Combine(directory, shot.FileName)))
                    log($"wrote      {destination}/{shot.FileName}");
            }

            if (destination == "site" && (mine.Count > 0 || fullRun))
            {
                if (WriteSiteData(Path.Combine(directory, SiteDataFile), manifest, mine, fullRun))
                    log($"wrote      {destination}/{SiteDataFile}");
            }

            if (fullRun && Directory.Exists(directory))
            {
                var kept = mine.Select(s => s.FileName).ToHashSet(StringComparer.OrdinalIgnoreCase);
                foreach (var stale in Directory.GetFiles(directory, "*.png").Where(f => !kept.Contains(Path.GetFileName(f))))
                {
                    File.Delete(stale);
                    log($"removed    {destination}/{Path.GetFileName(stale)} (no scene is for {destination} under that name any more)");
                }
            }
        }
    }

    /// <summary>
    /// The website's data: per scene, the image files, their size, and the markers. A run of only some scenes
    /// replaces just their entries.
    /// </summary>
    private static bool WriteSiteData(string path, Manifest manifest, IReadOnlyList<Shot> shots, bool fullRun)
    {
        var entries = new Dictionary<string, JsonNode>(StringComparer.Ordinal);
        if (!fullRun && File.Exists(path) && JsonNode.Parse(File.ReadAllText(path)) is JsonObject existing)
        {
            foreach (var (id, entry) in existing)
            {
                if (entry != null)
                    entries[id] = entry.DeepClone();
            }
        }

        foreach (var scene in shots.GroupBy(s => s.SceneId))
        {
            // The layout is the same in both themes; the first one's size and markers stand for the scene.
            var first = scene.First();
            var entry = new JsonObject
            {
                ["title"] = first.Title,
                ["width"] = first.Width,
                ["height"] = first.Height
            };
            foreach (var shot in scene)
                entry[shot.Theme] = shot.FileName;

            var pins = new JsonArray();
            foreach (var pin in first.Pins)
                pins.Add(new JsonObject { ["n"] = pin.N, ["x"] = pin.X, ["y"] = pin.Y });
            entry["pins"] = pins;
            entries[scene.Key] = entry;
        }

        // In the manifest's order, so the file reads like the manifest and a diff shows only what changed.
        var ordered = new JsonObject();
        foreach (var scene in manifest.Scenes.Where(s => s.For.Contains("site")))
        {
            if (entries.Remove(scene.Id, out var entry))
                ordered[scene.Id] = entry;
        }

        var json = ordered.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        // One marker per line is easier to read and to diff than four.
        json = System.Text.RegularExpressions.Regex.Replace(
            json,
            @"\{\s*""n"": (\d+),\s*""x"": ([\d.]+),\s*""y"": ([\d.]+)\s*\}",
            m => string.Create(CultureInfo.InvariantCulture, $"{{ \"n\": {m.Groups[1].Value}, \"x\": {m.Groups[2].Value}, \"y\": {m.Groups[3].Value} }}"));
        return Renderer.WriteTextIfDifferent(path, json + "\n");
    }
}
