using System.Text.Json;
using System.Text.Json.Serialization;

namespace OpenNetMeter.Screenshots;

/// <summary>tools/OpenNetMeter.Screenshots/shots.json: what to capture. See tools/OpenNetMeter.Screenshots/README.md for every field.</summary>
internal sealed class Manifest
{
    /// <summary>Windows region used for dates and numbers in the English images.</summary>
    public string Culture { get; set; } = "en-US";

    /// <summary>The app language the images are in. English unless <see cref="UseLanguage"/> was called.</summary>
    [JsonIgnore]
    public string Language { get; private set; } = "en";

    /// <summary>
    /// The other languages Store screenshots are made in, each with the Windows region whose date and number formats
    /// its images use: { "de": "de-DE" }. A composition is made in a language when its "translations" has that code.
    /// </summary>
    public Dictionary<string, string> Languages { get; set; } = [];

    /// <summary>The date and time the demo world is frozen at.</summary>
    public DateTime Now { get; set; } = new(2026, 12, 10, 19, 42, 0);

    /// <summary>Pixels per device-independent pixel of the raw images (2 = "retina").</summary>
    public double Scale { get; set; } = 2;

    /// <summary>The network the demo PC is connected to, as the app names it.</summary>
    public string Adapter { get; set; } = DemoData.WifiAdapter;

    /// <summary>The logo the compositions show, relative to the manifest. Its 256 pixels are the largest there is.</summary>
    public string Logo { get; set; } = "../../Installer/Msix/Assets/Square44x44Logo.targetsize-256_altform-unplated.png";

    public List<Scene> Scenes { get; set; } = [];

    /// <summary>Images put together from the captured ones: Store screenshots, social cards, Store art.</summary>
    public List<Composition> Compositions { get; set; } = [];

    /// <summary>The places a scene's images can be copied to; each is a folder next to raw.</summary>
    public static readonly string[] Destinations = ["site", "github"];

    public static Manifest Load(string path)
    {
        var manifest = JsonSerializer.Deserialize<Manifest>(File.ReadAllText(path), JsonOptions)
            ?? throw new InvalidDataException($"{path} is empty.");

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var scene in manifest.Scenes)
        {
            if (string.IsNullOrWhiteSpace(scene.Id))
                throw new InvalidDataException($"{path}: a scene has no \"id\".");
            if (!seen.Add(scene.Id))
                throw new InvalidDataException($"{path}: scene id \"{scene.Id}\" is used twice.");
            if (scene.Themes.Count == 0)
                throw new InvalidDataException($"{path}: scene \"{scene.Id}\" has no themes.");
            foreach (var theme in scene.Themes)
            {
                if (theme is not ("light" or "dark"))
                    throw new InvalidDataException($"{path}: scene \"{scene.Id}\" has theme \"{theme}\"; use \"light\" or \"dark\".");
            }

            foreach (var destination in scene.For)
            {
                if (!Destinations.Contains(destination))
                    throw new InvalidDataException($"{path}: scene \"{scene.Id}\" is for \"{destination}\"; use \"site\" or \"github\".");
            }

            if (scene.View == SceneView.Manual && string.IsNullOrWhiteSpace(scene.File))
                throw new InvalidDataException($"{path}: scene \"{scene.Id}\" is a manual one and needs a \"file\".");

            var numbers = new HashSet<int>();
            foreach (var pin in scene.Pins)
            {
                if (!numbers.Add(pin.N))
                    throw new InvalidDataException($"{path}: scene \"{scene.Id}\" has two pins numbered {pin.N}.");
                if (pin.On == null && (pin.X == null || pin.Y == null))
                    throw new InvalidDataException($"{path}: scene \"{scene.Id}\" pin {pin.N} needs \"on\", or both \"x\" and \"y\".");
                if (pin.On != null && scene.View is SceneView.HtmlReport or SceneView.Manual)
                    throw new InvalidDataException($"{path}: scene \"{scene.Id}\" pin {pin.N}: the app doesn't draw this image, so there is nothing to point \"on\"; give \"x\" and \"y\".");
            }
        }

        var shots = manifest.Scenes.SelectMany(s => s.Themes.Select(t => $"{s.Id}-{t}")).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var composition in manifest.Compositions)
        {
            if (string.IsNullOrWhiteSpace(composition.Id) || composition.Id.Contains("..") || composition.Id.Contains('\\') || Path.IsPathRooted(composition.Id))
                throw new InvalidDataException($"{path}: a composition needs an \"id\" like \"store/01-summary\" (it is also where the image goes).");
            if (!ids.Add(composition.Id))
                throw new InvalidDataException($"{path}: composition id \"{composition.Id}\" is used twice.");
            if (!composition.Id.Contains('/') || composition.Id.Split('/')[0] is "raw" or "site" or "github")
                throw new InvalidDataException($"{path}: composition \"{composition.Id}\" needs a folder of its own in its id, such as store/ or social/ (raw, site and github belong to the scenes).");
            if (composition.Size is not { Length: 2 } || composition.Size.Any(v => v < 64 || v > 8192))
                throw new InvalidDataException($"{path}: composition \"{composition.Id}\" needs a \"size\" of [width, height] in pixels.");
            foreach (var shot in composition.Shots)
            {
                if (!shots.Contains(shot))
                    throw new InvalidDataException($"{path}: composition \"{composition.Id}\" uses \"{shot}\", which no scene makes; write it as <scene id>-<theme>.");
            }

            foreach (var (code, words) in composition.Translations)
            {
                if (!manifest.Languages.ContainsKey(code))
                    throw new InvalidDataException($"{path}: composition \"{composition.Id}\" has a translation for \"{code}\", which is not in the manifest's \"languages\".");
                if (string.IsNullOrWhiteSpace(words.Headline))
                    throw new InvalidDataException($"{path}: composition \"{composition.Id}\" needs a \"headline\" in its \"{code}\" translation.");
            }
        }

        foreach (var (code, region) in manifest.Languages)
        {
            if (string.IsNullOrWhiteSpace(region))
                throw new InvalidDataException($"{path}: language \"{code}\" needs a Windows region, such as \"de-DE\".");
        }

        return manifest;
    }

    /// <summary>
    /// Narrows this manifest to one of <see cref="Languages"/>: only the compositions that have words in it, each in a
    /// folder of that language ("store/01-summary" becomes "store/de/01-summary"), and only the scenes they show.
    /// The website's markers and the website's and README's copies exist in English only, so the scenes lose them.
    /// </summary>
    public void UseLanguage(string code)
    {
        var known = Languages.Keys.FirstOrDefault(k => string.Equals(k, code, StringComparison.OrdinalIgnoreCase))
            ?? throw new ArgumentException($"No language \"{code}\" in the manifest's \"languages\" (it has {(Languages.Count > 0 ? string.Join(", ", Languages.Keys) : "none")}).");

        Language = known;
        Culture = Languages[known];
        Compositions = Compositions
            .Where(c => c.Translations.ContainsKey(known))
            .Select(c =>
            {
                var words = c.Translations[known];
                var slash = c.Id.IndexOf('/');
                return new Composition
                {
                    Id = $"{c.Id[..slash]}/{known}{c.Id[slash..]}",
                    Size = c.Size,
                    Layout = c.Layout,
                    Shots = c.Shots,
                    Headline = words.Headline,
                    Text = words.Text
                };
            })
            .ToList();

        var shown = Compositions.SelectMany(c => c.Shots).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Scenes = Scenes.Where(s => s.Themes.Any(t => shown.Contains($"{s.Id}-{t}"))).ToList();
        foreach (var scene in Scenes)
        {
            scene.Themes = scene.Themes.Where(t => shown.Contains($"{scene.Id}-{t}")).ToList();
            scene.Pins = [];
            scene.For = [];
        }
    }

    internal static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        // A misspelled field would otherwise be ignored and the scene would silently come out wrong.
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };
}

internal enum SceneView
{
    /// <summary>The main window.</summary>
    Main,
    /// <summary>The floating mini widget.</summary>
    Widget,
    /// <summary>The mini widget as it is drawn inside the taskbar, on a taskbar-coloured strip.</summary>
    TaskbarWidget,
    /// <summary>The HTML report that History exports, as a browser shows it.</summary>
    HtmlReport,
    /// <summary>An image made by hand (something Windows draws, such as the tray menu), kept next to the manifest.</summary>
    Manual
}

internal enum SceneTab
{
    Summary,
    History,
    Settings
}

internal enum RecordingState
{
    Off,
    /// <summary>A recording is running (elapsed time and totals in the list's header).</summary>
    Running,
    /// <summary>A recording was stopped and its results dialog is open.</summary>
    Results,
    /// <summary>A recording was stopped and its dialog closed, so the "Last result" link shows.</summary>
    Last
}

internal sealed class Scene
{
    public string Id { get; set; } = string.Empty;

    /// <summary>What the image shows, for the contact sheet and as the default alt text.</summary>
    public string Title { get; set; } = string.Empty;

    public SceneView View { get; set; } = SceneView.Main;

    public List<string> Themes { get; set; } = ["light"];

    /// <summary>Where the images go besides raw: "site" (the website) and "github" (the README).</summary>
    public List<string> For { get; set; } = [];

    /// <summary>The numbered markers the website draws on the image.</summary>
    public List<PinSpec> Pins { get; set; } = [];

    /// <summary>
    /// Pixels per device-independent pixel for this scene, when it should differ from the manifest's "scale": a
    /// small thing (the widget) that a composition shows large is captured larger, not blown up afterwards.
    /// </summary>
    public double? Scale { get; set; }

    /// <summary>A manual scene: the image, relative to the manifest. "{theme}" in it stands for light or dark.</summary>
    public string? File { get; set; }

    public SceneState State { get; set; } = new();
}

/// <summary>One numbered marker: the control it points at, or a fixed place.</summary>
internal sealed class PinSpec
{
    /// <summary>The number shown in the marker; the website's text for it has the same number.</summary>
    public int N { get; set; }

    /// <summary>
    /// What the marker points at: "text:Current Session" (something showing exactly that text; "text:Connected*",
    /// "text:*Stop" and "text:*of*" match a start, an end and a part), "name:FilterControls" (a control's x:Name) or
    /// "type:SpeedChart" (a control's class). When several match, "#2" at the end picks the second in reading order.
    /// Run the tool with --describe and a scene id to list what that scene shows.
    /// </summary>
    public string? On { get; set; }

    /// <summary>Where on that control, as fractions of its width and height. [0, 0.5] (the middle of its left edge) unless given.</summary>
    public double[]? At { get; set; }

    /// <summary>How far from there, in device-independent pixels. [-18, 0] (just left of it) unless given.</summary>
    public double[]? Offset { get; set; }

    /// <summary>Instead of "on": a fixed place, in percent of the image's width.</summary>
    public double? X { get; set; }

    /// <summary>Instead of "on": a fixed place, in percent of the image's height.</summary>
    public double? Y { get; set; }
}

internal enum CompositionLayout
{
    /// <summary>Headline and text on the left, one image on the right.</summary>
    Side,
    /// <summary>Headline and text on top, the images under them.</summary>
    Stack,
    /// <summary>The logo and the name, centred.</summary>
    Logo
}

/// <summary>An image put together from captured ones, a headline and the logo.</summary>
internal sealed class Composition
{
    /// <summary>Where the image goes under the output folder, without ".png": "store/01-summary".</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>[width, height] in pixels.</summary>
    public double[] Size { get; set; } = [1920, 1080];

    public CompositionLayout Layout { get; set; } = CompositionLayout.Side;

    /// <summary>The captured images it shows, each as "scene id-theme", for example "summary-light".</summary>
    public List<string> Shots { get; set; } = [];

    public string? Headline { get; set; }

    public string? Text { get; set; }

    /// <summary>The headline and text in other languages, by the codes in the manifest's "languages".</summary>
    public Dictionary<string, CompositionWords> Translations { get; set; } = [];
}

/// <summary>A composition's words in one language.</summary>
internal sealed class CompositionWords
{
    public string? Headline { get; set; }

    public string? Text { get; set; }
}

/// <summary>The state a scene puts the app in before it is captured. Everything is optional.</summary>
internal sealed class SceneState
{
    public SceneTab Tab { get; set; } = SceneTab.Summary;

    /// <summary>
    /// Window size in device-independent pixels, [width, height]. The app's minimum is 800 x 580. For an HTML report
    /// it is the browser page's size, 1000 x 860 unless given.
    /// </summary>
    public double[]? Size { get; set; }

    /// <summary>False shows the app with no network.</summary>
    public bool Connected { get; set; } = true;

    /// <summary>Seconds of live traffic to play before the capture.</summary>
    public int Ticks { get; set; } = DemoData.DefaultTicks;

    public RecordingState Recording { get; set; } = RecordingState.Off;

    /// <summary>How many seconds before the capture the recording was started.</summary>
    public int RecordingSeconds { get; set; } = 28;

    /// <summary>Text typed in the "Find process" box of the tab that is showing.</summary>
    public string? Search { get; set; }

    /// <summary>A column to sort the list by, as the app names it: Summary has Name, CurrentDownload, CurrentUpload,
    /// TotalDownload, TotalUpload; History has Process, Download, Upload.</summary>
    public string? Sort { get; set; }

    public bool SortDescending { get; set; } = true;

    /// <summary>The About dialog is open.</summary>
    public bool About { get; set; }

    /// <summary>The "delete all data" confirmation is open (Settings).</summary>
    public bool ConfirmDelete { get; set; }

    /// <summary>History and HTML report: how many days back the date range starts (the app's default is 7).</summary>
    public int? HistoryDays { get; set; }

    /// <summary>History and HTML report: the network to show; the connected one when left out.</summary>
    public string? HistoryProfile { get; set; }

    /// <summary>Settings: how far down the page is scrolled, 0 (top) to 1 (bottom).</summary>
    public double Scroll { get; set; }

    /// <summary>Settings: make the window as tall as the whole page, so nothing is scrolled out of the image.</summary>
    public bool Fit { get; set; }

    /// <summary>
    /// Values of the app's settings (the names in settings.json, see AppSettings.cs) that differ from a fresh install,
    /// for example { "UsageLimitEnabled": true, "UsageLimitAmount": 40 }.
    /// </summary>
    public Dictionary<string, JsonElement> Settings { get; set; } = [];

    /// <summary>Taskbar widget: the taskbar is on the left or right screen edge.</summary>
    public bool Vertical { get; set; }

    /// <summary>Taskbar widget: the taskbar's thickness in device-independent pixels (48 on Windows 11).</summary>
    public double TaskbarThickness { get; set; } = 48;

    /// <summary>Transparent margin around a widget image, in device-independent pixels.</summary>
    public double Margin { get; set; }
}
