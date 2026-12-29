using System.Text.Json;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.VisualTree;
using OpenNetMeter.Properties;
using OpenNetMeter.Services;
using OpenNetMeter.ViewModels;
using OpenNetMeter.Views;
using OpenNetMeter.Views.MainWindowTabs;

namespace OpenNetMeter.Screenshots;

/// <summary>
/// Puts the app in a scene's state and captures it. Every scene and theme gets a fresh set of view models over the
/// same demo data, driven through the same calls the app's own startup and the user's clicks make.
/// </summary>
internal sealed class SceneRunner(Manifest manifest, string manifestDirectory, Application app, string rawDirectory, string workDirectory)
{
    // Windows 11's taskbar, which the taskbar widget is drawn over.
    private static readonly Color TaskbarDark = Color.Parse("#1C1C1C");
    private static readonly Color TaskbarLight = Color.Parse("#EEF1F6");

    private readonly DemoProcessIconService icons = new();
    private readonly IThemeService themeService = new AvaloniaThemeService(app);
    private readonly HashSet<string> described = [];

    /// <summary>Print, for every scene captured, what its pins could point at.</summary>
    public bool Describe { get; init; }

    public Shot Run(Scene scene, string theme)
    {
        var dark = theme == "dark";
        if (scene.View == SceneView.HtmlReport)
            return CaptureHtmlReport(scene, theme, dark);
        if (scene.View == SceneView.Manual)
            return CopyManual(scene, theme);

        using var world = BuildWorld(scene.State, dark);

        var (bitmap, pins) = scene.View switch
        {
            SceneView.Main => CaptureMainWindow(world, scene),
            SceneView.Widget => CaptureWidget(world, scene),
            SceneView.TaskbarWidget => CaptureTaskbarWidget(world, scene, dark),
            _ => throw new InvalidOperationException($"Unknown view {scene.View}.")
        };

        using (bitmap)
        {
            var path = Path.Combine(rawDirectory, $"{scene.Id}-{theme}.png");
            var changed = Renderer.Save(bitmap, path);
            return new Shot(scene, theme, path, bitmap.PixelSize.Width, bitmap.PixelSize.Height, changed, pins);
        }
    }

    private double ScaleOf(Scene scene) => scene.Scale ?? manifest.Scale;

    /// <summary>The markers of the image a window has just been captured into, while the window is still open.</summary>
    private List<Pin> Mark(Scene scene, Window window, Rect frame)
    {
        if (Describe && described.Add(scene.Id))
        {
            Console.WriteLine($"\n{scene.Id}: what a pin's \"on\" can name, with where it is and how large");
            foreach (var line in Pins.Describe(window, frame))
                Console.WriteLine(line);
            Console.WriteLine();
        }

        return Pins.Resolve(scene, window, frame, ScaleOf(scene));
    }

    /// <summary>
    /// A hand-made image (what Windows draws, such as the tray menu) joins the others in raw, so everything after
    /// this step treats it like a captured one.
    /// </summary>
    private Shot CopyManual(Scene scene, string theme)
    {
        var source = Path.GetFullPath(Path.Combine(manifestDirectory, scene.File!.Replace("{theme}", theme)));
        if (!File.Exists(source))
            throw new FileNotFoundException($"Scene \"{scene.Id}\" is a hand-made image, and {source} doesn't exist. See \"Hand-made images\" in tools/OpenNetMeter.Screenshots/README.md.");

        PixelSize size;
        using (var bitmap = new Bitmap(source))
            size = bitmap.PixelSize;

        var path = Path.Combine(rawDirectory, $"{scene.Id}-{theme}.png");
        var changed = Renderer.CopyIfDifferent(source, path);
        return new Shot(scene, theme, path, size.Width, size.Height, changed, Pins.Fixed(scene));
    }

    /// <summary>
    /// Exports the report the way History's Export button does and has the browser draw it. The image is the
    /// browser's own PNG, so it only changes when the report or the browser's rendering does.
    /// </summary>
    private Shot CaptureHtmlReport(Scene scene, string theme, bool dark)
    {
        var state = scene.State;
        DemoClock.Reset(manifest.Now);
        ApplySettings(state, dark);

        var today = DemoClock.Now.Date;
        var htmlPath = Path.Combine(workDirectory, $"{scene.Id}-{theme}.html");
        UsageExporter.ExportAsync(
            UsageDatabase.ResolveDatabasePath(), htmlPath,
            state.HistoryProfile ?? manifest.Adapter, today.AddDays(-(state.HistoryDays ?? 7)), today).GetAwaiter().GetResult();
        File.WriteAllText(htmlPath, PinReportTheme(File.ReadAllText(htmlPath), dark));

        var width = (int)(state.Size is { Length: 2 } ? state.Size[0] : 1000);
        var height = (int)(state.Size is { Length: 2 } ? state.Size[1] : 860);
        var captured = Path.Combine(workDirectory, $"{scene.Id}-{theme}.png");
        BrowserCapture.Capture(htmlPath, captured, width, height, ScaleOf(scene), Path.Combine(workDirectory, "browser-profile"));

        var path = Path.Combine(rawDirectory, $"{scene.Id}-{theme}.png");
        var changed = Renderer.CopyIfDifferent(captured, path);
        return new Shot(scene, theme, path, (int)Math.Round(width * ScaleOf(scene)), (int)Math.Round(height * ScaleOf(scene)), changed, Pins.Fixed(scene));
    }

    /// <summary>
    /// The report shows its dark colours when the reader's system is in dark mode. So that the image doesn't depend on
    /// the mode of the PC it is made on, the copy that is captured has that choice made in it: the dark colours apply
    /// always (dark) or never (light). Nothing else of the report is touched.
    /// </summary>
    private static string PinReportTheme(string html, bool dark)
    {
        var darkBlock = System.Text.RegularExpressions.Regex.Match(html, @"@media \(prefers-color-scheme:\s*dark\)\{(:root\{[^{}]*\})\}");
        if (!darkBlock.Success)
            throw new InvalidOperationException("The report's CSS no longer has the \"@media (prefers-color-scheme:dark){:root{...}}\" block this tool pins the theme with; see PinReportTheme.");

        return html.Remove(darkBlock.Index, darkBlock.Length).Insert(darkBlock.Index, dark ? darkBlock.Groups[1].Value : string.Empty);
    }

    private sealed class World(DemoCaptureService capture, MiniWidgetViewModel widget, DemoMiniWidgetService widgetService, MainWindowViewModel main) : IDisposable
    {
        public DemoCaptureService Capture { get; } = capture;
        public MiniWidgetViewModel Widget { get; } = widget;
        public DemoMiniWidgetService WidgetService { get; } = widgetService;
        public MainWindowViewModel Main { get; } = main;

        // The main window disposes its view model when it closes; doing it again is harmless.
        public void Dispose() => Main.Dispose();
    }

    private World BuildWorld(SceneState state, bool dark)
    {
        DemoClock.Reset(manifest.Now);
        ApplySettings(state, dark);
        // As the app does at startup: the theme goes on before any window exists.
        themeService.ApplyDarkMode(dark);

        var capture = new DemoCaptureService();
        var widget = new MiniWidgetViewModel();
        var widgetService = new DemoMiniWidgetService(widget);
        var links = new DemoExternalLinkService();
        var main = new MainWindowViewModel(
            new DemoWindowService(), capture, icons, links, widget, widgetService,
            new PlaceholderStartupRegistrationService(), themeService,
            new PlaceholderFileSaveDialogService(), new PlaceholderFileRevealService());
        return new World(capture, widget, widgetService, main);
    }

    /// <summary>A fresh install's settings, in the run's language, plus whatever the scene changes.</summary>
    private void ApplySettings(SceneState state, bool dark)
    {
        var current = SettingsManager.Current;
        var defaults = new AppSettings();
        foreach (var property in typeof(AppSettings).GetProperties())
            property.SetValue(current, property.GetValue(defaults));

        current.Language = manifest.Language;
        current.DarkMode = dark;

        foreach (var (name, value) in state.Settings)
        {
            var property = typeof(AppSettings).GetProperty(name)
                ?? throw new InvalidDataException($"\"{name}\" is not a setting; see OpenNetMeter/Compat/Properties/AppSettings.cs for the names.");
            property.SetValue(current, value.Deserialize(property.PropertyType));
        }
    }

    /// <summary>Connects the demo network and plays the scene's live traffic, one second at a time.</summary>
    private void Play(World world, SceneState state)
    {
        Renderer.Pump();
        if (state.Connected)
        {
            world.Capture.Connect(manifest.Adapter);
            Renderer.Pump();
            Renderer.Wait(() => world.Main.Summary.PendingUsageReads);
        }

        // The usage limit counts live traffic on top of what it read from the database, so that read comes first.
        Renderer.Wait(() => world.Main.PendingUsageLimitRead);
        world.Main.OnCaptureStartCompleted();
        if (!state.Connected)
            return;

        var ticks = Math.Max(state.Ticks, DemoData.MinTicks);
        var recordingSeconds = Math.Clamp(state.RecordingSeconds, 1, ticks);
        for (var tick = 0; tick <= ticks; tick++)
        {
            if (state.Recording != RecordingState.Off && tick == ticks - recordingSeconds + 1)
                world.Main.Summary.StartRecordingCommand.Execute(null);

            DemoClock.Advance(TimeSpan.FromSeconds(1));
            world.Capture.Tick(DemoData.GetTick(tick, ticks));
            Renderer.Pump();
        }

        if (state.Recording is RecordingState.Results or RecordingState.Last)
            world.Main.Summary.StopRecordingCommand.Execute(null);
        if (state.Recording == RecordingState.Last)
            world.Main.Summary.CloseRecordingResultsCommand.Execute(null);

        Renderer.Wait(() => world.Main.Summary.PendingUsageReads);
    }

    private (Bitmap Bitmap, List<Pin> Pins) CaptureMainWindow(World world, Scene scene)
    {
        var state = scene.State;
        var main = world.Main;
        var window = new MainWindow();
        // Grey-scale smoothing: sub-pixel colour fringes don't survive the images being resized on a web page.
        RenderOptions.SetTextRenderingMode(window, TextRenderingMode.Antialias);
        window.InitializeWindowState(world.WidgetService, new PlaceholderTrayNotificationService());
        window.DataContext = main;
        if (state.Size is { Length: 2 } size)
        {
            window.Width = Math.Max(window.MinWidth, size[0]);
            window.Height = Math.Max(window.MinHeight, size[1]);
        }

        Renderer.Enlarge(window, ScaleOf(scene));
        var (sceneWidth, sceneHeight) = (window.Width, window.Height);

        try
        {
            window.Show();
            // The app fits its main window to the screen as it opens. The headless screen is 1280 pixels tall, which
            // a tall scene enlarged for sharpness exceeds, so the scene's own size is put back.
            Renderer.Pump();
            if (!double.IsNaN(sceneWidth))
                window.Width = sceneWidth;
            if (!double.IsNaN(sceneHeight))
                window.Height = sceneHeight;
            Play(world, state);

            if (state.Tab == SceneTab.History && state.HistoryProfile is { } profile)
                main.History.PreferredProfile = profile;

            main.SelectedTabIndex = (int)state.Tab;
            Renderer.Pump();

            switch (state.Tab)
            {
                case SceneTab.Summary:
                    if (state.Sort is { } summarySort)
                        Sort(main.Summary.SortProcessesCommand, summarySort, state.SortDescending);
                    if (state.Search is { } summarySearch)
                        main.Summary.ProcessSearchText = summarySearch;
                    break;

                case SceneTab.History:
                    Renderer.Wait(() => main.History.PendingLoad);
                    if (state.HistoryDays is { } days)
                    {
                        main.History.DateStart = DemoClock.Now.Date.AddDays(-days);
                        main.History.FilterCommand.Execute(null);
                        Renderer.Wait(() => main.History.PendingLoad);
                    }

                    if (state.Sort is { } historySort)
                        Sort(main.History.SortRowsCommand, historySort, state.SortDescending);
                    if (state.Search is { } historySearch)
                        main.History.ProcessSearchText = historySearch;
                    break;

                case SceneTab.Settings:
                    // Opening the tab reads the adapters and the networks with history on background tasks.
                    if (state.Connected)
                    {
                        Renderer.WaitUntil(() => main.Settings.AdapterChoices.Count > 1, "the adapter list", TimeSpan.FromSeconds(10));
                        Renderer.WaitUntil(() => main.Settings.UsageLimit.Profiles.Count > 0, "the usage limit's networks", TimeSpan.FromSeconds(10));
                    }

                    if (state.ConfirmDelete)
                        main.Settings.ResetDataCommand.Execute(null);
                    break;
            }

            if (state.About)
                main.AboutCommand.Execute(null);

            Renderer.Frame();
            if (state.Tab == SceneTab.Settings && state.Fit)
                FitSettings(window, ScaleOf(scene));
            else if (state.Tab == SceneTab.Settings && state.Scroll > 0)
                ScrollSettings(window, state.Scroll);

            DemoClock.SettleAnimations();
            var bitmap = Renderer.Capture(window);
            return (bitmap, Mark(scene, window, new Rect(0, 0, bitmap.PixelSize.Width, bitmap.PixelSize.Height)));
        }
        finally
        {
            window.PrepareForExit();
            window.Close();
            Renderer.Pump();
        }
    }

    // The app's sort commands sort ascending on the first click of a column and flip on the next.
    private static void Sort(System.Windows.Input.ICommand command, string column, bool descending)
    {
        command.Execute(column);
        if (descending)
            command.Execute(column);
    }

    private static ScrollViewer SettingsScrollViewer(MainWindow window) =>
        window.GetVisualDescendants().OfType<SettingsView>().FirstOrDefault()
            ?.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault()
        ?? throw new InvalidOperationException("The Settings page's scroll viewer was not found.");

    /// <summary>Grows the window until the Settings page has nothing left to scroll.</summary>
    private static void FitSettings(MainWindow window, double scale)
    {
        var viewer = SettingsScrollViewer(window);
        // Twice: a taller window can also change what wraps.
        for (var pass = 0; pass < 3 && Hidden() >= 0.5; pass++)
        {
            window.Height += Math.Ceiling(Hidden()) * scale;
            Renderer.Frame();
        }

        if (Hidden() >= 0.5)
            throw new InvalidOperationException("The Settings page still scrolls after the window was made taller; see FitSettings.");

        double Hidden() => viewer.Extent.Height - viewer.Viewport.Height;
    }

    private static void ScrollSettings(MainWindow window, double fraction)
    {
        var viewer = SettingsScrollViewer(window);

        var range = Math.Max(0, viewer.Extent.Height - viewer.Viewport.Height);
        viewer.Offset = new Vector(0, Math.Round(range * Math.Clamp(fraction, 0, 1)));
        Renderer.Frame();
    }

    private (Bitmap Bitmap, List<Pin> Pins) CaptureWidget(World world, Scene scene)
    {
        Play(world, scene.State);

        var window = new MiniWidgetWindow { DataContext = world.Widget };
        RenderOptions.SetTextRenderingMode(window, TextRenderingMode.Antialias);
        Renderer.Enlarge(window, ScaleOf(scene));
        try
        {
            window.Show();
            // The widget is its bordered box; the window has a transparent pixel around it that a frame can't show.
            var chrome = window.GetVisualDescendants().OfType<Border>().First(b => b.Classes.Contains("chrome"));
            var bitmap = Renderer.CropTo(Renderer.Capture(window), window, chrome, out var origin);
            return (bitmap, Mark(scene, window, new Rect(origin.X, origin.Y, bitmap.PixelSize.Width, bitmap.PixelSize.Height)));
        }
        finally
        {
            window.Close();
            Renderer.Pump();
        }
    }

    private (Bitmap Bitmap, List<Pin> Pins) CaptureTaskbarWidget(World world, Scene scene, bool dark)
    {
        var state = scene.State;
        Play(world, state);

        // What WindowsTaskbarWidgetHost does: the widget is as thick as the taskbar and as long as its content,
        // and takes its colours from the taskbar (the Windows mode), not from the app's theme.
        world.Widget.SetPlacement(inTaskbar: true, waitingForTaskbar: false);
        world.Widget.IsTaskbarVertical = state.Vertical;
        var window = new TaskbarWidgetWindow
        {
            DataContext = world.Widget,
            RequestedThemeVariant = dark ? ThemeVariant.Dark : ThemeVariant.Light,
            // In the taskbar the window is transparent; here the taskbar's colour stands in for what is behind it.
            Background = new SolidColorBrush(dark ? TaskbarDark : TaskbarLight)
        };
        if (state.Vertical)
        {
            window.Width = state.TaskbarThickness;
            window.SizeToContent = SizeToContent.Height;
        }
        else
        {
            window.Height = state.TaskbarThickness;
            window.SizeToContent = SizeToContent.Width;
        }

        Renderer.Enlarge(window, ScaleOf(scene));

        try
        {
            window.Show();
            // The strip continues past the widget along the taskbar, but not across it.
            var margin = Math.Round(state.Margin * ScaleOf(scene));
            var around = state.Vertical ? new Thickness(0, margin) : new Thickness(margin, 0);
            var bitmap = Renderer.Capture(window, around, dark ? TaskbarDark : TaskbarLight);
            return (bitmap, Mark(scene, window, new Rect(-around.Left, -around.Top, bitmap.PixelSize.Width, bitmap.PixelSize.Height)));
        }
        finally
        {
            window.Close();
            Renderer.Pump();
        }
    }
}
