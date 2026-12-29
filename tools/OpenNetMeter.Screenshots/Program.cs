using System.Globalization;
using Avalonia;
using Avalonia.Headless;
using Avalonia.Logging;
using Microsoft.Data.Sqlite;
using OpenNetMeter.Localization;
using OpenNetMeter.Properties;
using OpenNetMeter.Utilities;
using OpenNetMeter.ViewModels;

namespace OpenNetMeter.Screenshots;

/// <summary>
/// Renders the product screenshots: the app's real views, off screen, over demo data. No window appears, nothing
/// of the user's own data or settings is read or written, and administrator rights are not needed.
/// Usage: see tools/OpenNetMeter.Screenshots/capture-screenshots.ps1 and tools/OpenNetMeter.Screenshots/README.md.
/// </summary>
internal static class Program
{
    private const string Usage =
        """
        OpenNetMeter.Screenshots [--manifest <shots.json>] [--out <folder>] [--only <id>[,<id>...]] [--language <code>]
                                 [--describe] [--list] [--list-languages]

          --manifest  The scene list. Default: tools/OpenNetMeter.Screenshots/shots.json in the repository.
          --out       Where the images go. Default: Resources/screenshots in the repository.
          --only      Capture just these scenes (ids from the manifest), and the compositions that show them.
          --language  Make the Store screenshots in this language of the manifest's "languages" instead of the
                      English images: the app in that language, under store/<code> and raw/<code>.
          --describe  Also print what each captured scene shows that a pin can point at.
          --list      Print the scenes and compositions, and exit.
          --list-languages  Print the codes of the manifest's "languages", and exit.
        """;

    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            return Run(args);
        }
        catch (Exception ex) when (ex is InvalidDataException or FileNotFoundException or DirectoryNotFoundException or ArgumentException or System.Text.Json.JsonException)
        {
            Console.Error.WriteLine($"error: {ex.Message}");
            return 2;
        }
    }

    private static int Run(string[] args)
    {
        string? manifestPath = null;
        string? outDirectory = null;
        HashSet<string>? only = null;
        string? language = null;
        var listLanguages = false;
        var list = false;
        var describe = false;

        for (var i = 0; i < args.Length; i++)
        {
            string Value() => i + 1 < args.Length ? args[++i] : throw new ArgumentException($"{args[i]} needs a value.\n\n{Usage}");
            switch (args[i])
            {
                case "--manifest": manifestPath = Value(); break;
                case "--out": outDirectory = Value(); break;
                case "--only": only = new HashSet<string>(Value().Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries), StringComparer.OrdinalIgnoreCase); break;
                case "--language": language = Value(); break;
                case "--list-languages": listLanguages = true; break;
                case "--list": list = true; break;
                case "--describe": describe = true; break;
                case "--help" or "-h" or "/?": Console.WriteLine(Usage); return 0;
                default: throw new ArgumentException($"Unknown argument {args[i]}.\n\n{Usage}");
            }
        }

        var root = FindRepositoryRoot();
        manifestPath ??= Path.Combine(root, "tools", "OpenNetMeter.Screenshots", "shots.json");
        outDirectory = Path.GetFullPath(outDirectory ?? Path.Combine(root, "Resources", "screenshots"));
        var manifest = Manifest.Load(manifestPath);

        if (listLanguages)
        {
            foreach (var code in manifest.Languages.Keys)
                Console.WriteLine(code);
            return 0;
        }

        // A language run is the same pipeline over the manifest narrowed to that language's Store screenshots.
        var localized = language != null;
        if (language != null)
            manifest.UseLanguage(language);

        if (list)
        {
            foreach (var scene in manifest.Scenes)
                Console.WriteLine($"{scene.Id,-28} {string.Join("+", scene.Themes),-11} {string.Join("+", scene.For),-12} {scene.Title}");
            foreach (var composition in manifest.Compositions)
                Console.WriteLine($"{composition.Id,-28} {composition.Size[0]}x{composition.Size[1],-6} {string.Join("+", composition.Shots)}");
            return 0;
        }

        var scenes = manifest.Scenes.Where(s => only == null || only.Contains(s.Id)).ToList();
        if (only != null && only.Except(scenes.Select(s => s.Id), StringComparer.OrdinalIgnoreCase).ToList() is { Count: > 0 } unknown)
            throw new ArgumentException($"No scene called {string.Join(", ", unknown)}. Use --list to see the ids.");

        // Before anything of the app runs: its Localizer remembers the region it started with.
        var culture = CultureInfo.GetCultureInfo(manifest.Culture);
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;

        var dataDirectory = Path.Combine(Path.GetTempPath(), $"onm-screenshots-{Environment.ProcessId}");
        Directory.CreateDirectory(dataDirectory);
        var appLog = new List<(string Level, string Message)>();

        try
        {
            // Before anything reads a setting: settings and the database now live in the temporary folder.
            Global.DataDirectoryOverride = dataDirectory;
            EventLogger.Redirect = (level, message) => appLog.Add((level, message));
            DemoClock.Install(manifest.Now);
            SettingsManager.Current.Language = manifest.Language;

            foreach (var line in DemoData.SeedDatabase(UsageDatabase.ResolveDatabasePath(), manifest.Now.Date))
                Console.WriteLine($"demo data  {line}");

            var bindingLog = new CollectingLogSink();
            Logger.Sink = bindingLog;
            AppBuilder.Configure<App>()
                .UseSkia()
                .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
                .SetupWithoutStarting();

            var rawDirectory = localized ? Path.Combine(outDirectory, "raw", manifest.Language) : Path.Combine(outDirectory, "raw");
            string Shown(string file) => Path.GetRelativePath(outDirectory, file).Replace('\\', '/');
            var manifestDirectory = Path.GetDirectoryName(Path.GetFullPath(manifestPath))!;
            var runner = new SceneRunner(manifest, manifestDirectory, Application.Current!, rawDirectory, dataDirectory) { Describe = describe };
            var shots = new List<Shot>();
            var failures = new List<string>();

            foreach (var scene in scenes)
            {
                foreach (var theme in scene.Themes)
                {
                    try
                    {
                        var shot = runner.Run(scene, theme);
                        shots.Add(shot);
                        Console.WriteLine($"{(shot.Changed ? "wrote     " : "unchanged ")} {Shown(shot.Path),-42} {shot.Width} x {shot.Height}");
                    }
                    catch (Exception ex)
                    {
                        failures.Add($"{scene.Id} ({theme}): {ex.GetType().Name}: {ex.Message}");
                        Console.Error.WriteLine($"FAILED     {scene.Id} ({theme})\n{ex}");
                    }
                }
            }

            // Only a full run knows which files no scene makes any more.
            if (only == null && failures.Count == 0 && Directory.Exists(rawDirectory))
            {
                var made = shots.Select(s => s.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
                foreach (var stale in Directory.GetFiles(rawDirectory, "*.png").Where(f => !made.Contains(f)))
                {
                    File.Delete(stale);
                    Console.WriteLine($"removed    {Shown(stale)} (no scene makes it any more)");
                }
            }

            var fullRun = only == null && failures.Count == 0;
            // The website's and the README's images are the English ones.
            if (!localized)
                Outputs.Write(outDirectory, manifest, shots, fullRun, Console.WriteLine);

            // After the scenes: a composition is made of their images. A run of some scenes redoes the ones showing them.
            var composer = new Composer(rawDirectory, outDirectory, Path.GetFullPath(Path.Combine(manifestDirectory, manifest.Logo)), Localizer.Current.Font);
            var captured = shots.Select(s => Path.GetFileNameWithoutExtension(s.Path)).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var composed = new List<Composed>();
            foreach (var composition in manifest.Compositions.Where(c => only == null || c.Shots.Any(captured.Contains)))
            {
                try
                {
                    var result = composer.Compose(composition);
                    composed.Add(result);
                    Console.WriteLine($"{(result.Changed ? "wrote     " : "unchanged ")} {composition.Id + ".png",-42} {result.Width} x {result.Height}");
                }
                catch (Exception ex)
                {
                    failures.Add($"{composition.Id}: {ex.GetType().Name}: {ex.Message}");
                    Console.Error.WriteLine($"FAILED     {composition.Id}\n{ex}");
                }
            }

            if (fullRun && failures.Count == 0)
            {
                var made = composed.Select(c => c.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
                // A language run owns its language's folders (store/de); the English run owns the rest, and leaves
                // the languages' folders to their own runs.
                foreach (var folder in manifest.Compositions.Select(c => string.Join('/', c.Id.Split('/').Take(localized ? 2 : 1))).Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    var directory = Path.Combine(outDirectory, folder.Replace('/', Path.DirectorySeparatorChar));
                    if (!Directory.Exists(directory))
                        continue;
                    bool OfALanguage(string file) =>
                        !localized && manifest.Languages.Keys.Contains(Path.GetRelativePath(directory, file).Split(Path.DirectorySeparatorChar)[0], StringComparer.OrdinalIgnoreCase);
                    foreach (var stale in Directory.GetFiles(directory, "*.png", SearchOption.AllDirectories).Where(f => !made.Contains(f) && !OfALanguage(f)))
                    {
                        File.Delete(stale);
                        Console.WriteLine($"removed    {Path.GetRelativePath(outDirectory, stale).Replace('\\', '/')} (no composition makes it any more)");
                    }
                }
            }

            if (only == null && !localized)
                ContactSheet.Write(Path.Combine(outDirectory, "index.html"), outDirectory, manifest, shots, composed);

            foreach (var (level, message) in appLog.Where(e => e.Level != "Information"))
                Console.Error.WriteLine($"app {level.ToLowerInvariant()}: {message}");
            // A binding whose source is still null (a dialog that isn't open, say) is how the app normally runs.
            foreach (var message in bindingLog.Messages.Distinct().Where(m => !m.Contains("Value is null")))
                Console.Error.WriteLine($"ui warning: {message}");

            var appErrors = appLog.Count(e => e.Level == "Error");
            Console.WriteLine();
            Console.WriteLine($"{shots.Count} captured and {composed.Count} composed images in {outDirectory} ({shots.Count(s => s.Changed) + composed.Count(c => c.Changed)} changed)" +
                              (failures.Count > 0 ? $", {failures.Count} FAILED" : string.Empty) +
                              (appErrors > 0 ? $", {appErrors} errors logged by the app" : string.Empty));
            return failures.Count > 0 || appErrors > 0 ? 1 : 0;
        }
        finally
        {
            Models.ApplicationDB.CloseSharedConnection();
            SqliteConnection.ClearAllPools();
            try
            {
                Directory.Delete(dataDirectory, recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // A background settings save may still hold a file; the folder is in %TEMP% and holds only demo data.
            }
        }
    }

    private static string FindRepositoryRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "OpenNetMeter.sln")))
                return directory.FullName;
        }

        throw new DirectoryNotFoundException("OpenNetMeter.sln was not found above the tool; pass --manifest and --out.");
    }

    /// <summary>Keeps Avalonia's warnings (a binding that found nothing, a missing resource) so a run can show them.</summary>
    private sealed class CollectingLogSink : ILogSink
    {
        public List<string> Messages { get; } = [];

        public bool IsEnabled(LogEventLevel level, string area) => level >= LogEventLevel.Warning;

        public void Log(LogEventLevel level, string area, object? source, string messageTemplate) =>
            Add(level, area, source, messageTemplate, []);

        public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues) =>
            Add(level, area, source, messageTemplate, propertyValues);

        private void Add(LogEventLevel level, string area, object? source, string template, object?[] values)
        {
            if (!IsEnabled(level, area))
                return;

            var text = template;
            foreach (var value in values)
            {
                var open = text.IndexOf('{');
                var close = open < 0 ? -1 : text.IndexOf('}', open);
                if (close < 0)
                    break;
                text = string.Concat(text.AsSpan(0, open), value?.ToString(), text.AsSpan(close + 1));
            }

            lock (Messages)
                Messages.Add($"[{area}] {text}{(source == null ? string.Empty : $" ({source.GetType().Name})")}");
        }
    }
}
