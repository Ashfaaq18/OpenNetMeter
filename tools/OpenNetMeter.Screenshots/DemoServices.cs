using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using OpenNetMeter.PlatformAbstractions;
using OpenNetMeter.Services;
using OpenNetMeter.Utilities;
using OpenNetMeter.ViewModels;

namespace OpenNetMeter.Screenshots;

/// <summary>
/// The demo world's clocks. Nothing moves unless a scene moves it, so a capture never depends on how fast the
/// machine is.
/// </summary>
internal static class DemoClock
{
    private static DateTime now;
    private static long ticks;

    public static DateTime Now => now;

    /// <summary>Points the app's clocks at this one and sets the time.</summary>
    public static void Install(DateTime start)
    {
        Reset(start);
        AppClock.NowOverride = () => now;
        AppClock.TickCountOverride = () => ticks;
    }

    public static void Reset(DateTime start)
    {
        // Local, so the app's DateTimeOffset conversions treat it as the wall clock.
        now = DateTime.SpecifyKind(start, DateTimeKind.Local);
        ticks = 1_000_000;
    }

    public static void Advance(TimeSpan by)
    {
        now += by;
        ticks += (long)by.TotalMilliseconds;
    }

    /// <summary>
    /// Lets the speed chart finish sliding to its newest sample without the wall clock moving. Shorter than the 1.5
    /// seconds of silence after which the Summary page assumes the capture stopped and adds a zero sample.
    /// </summary>
    public static void SettleAnimations() => ticks += 1200;
}

/// <summary>Stands in for the Windows capture service: a scene connects it and feeds it traffic by hand.</summary>
internal sealed class DemoCaptureService : INetworkCaptureService
{
    public event EventHandler<NetworkSnapshotChangedEventArgs>? NetworkChanged;
    public event EventHandler<NetworkTrafficBatchEventArgs>? TrafficBatchObserved;

    public NetworkSnapshotChangedEventArgs? CurrentSnapshot { get; private set; }

    public void Connect(string adapterName)
    {
        var id = DemoData.Adapters.FirstOrDefault(a => a.DisplayName == adapterName)?.Id ?? "{demo}";
        CurrentSnapshot = new NetworkSnapshotChangedEventArgs(adapterName, id);
        NetworkChanged?.Invoke(this, CurrentSnapshot);
    }

    public void Tick(IReadOnlyList<ProcessTraffic> traffic) =>
        TrafficBatchObserved?.Invoke(this, new NetworkTrafficBatchEventArgs(traffic));

    public void Start()
    {
    }

    public void Stop()
    {
    }

    public IReadOnlyList<NetworkAdapterOption> GetAvailableAdapters() => DemoData.Adapters;

    public void RefreshAdapterSelection()
    {
    }

    public void Dispose()
    {
    }
}

/// <summary>
/// Icons for the demo processes: a coloured tile with the name's first letter, or a plain window shape for Windows
/// components. Deliberately not the apps' real logos, which belong to their owners. Always answers at once, so rows
/// never show a placeholder first.
/// </summary>
internal sealed class DemoProcessIconService : IProcessIconService
{
    // Drawn at four times the 16 px the lists show them at.
    private const int PixelSize = 64;

    private static readonly Color[] Palette =
    [
        Color.Parse("#4C7FD9"), Color.Parse("#2FA58A"), Color.Parse("#D9743B"), Color.Parse("#8B62D6"),
        Color.Parse("#C7528C"), Color.Parse("#3D9BC4"), Color.Parse("#B58A1F"), Color.Parse("#5B6FD0"),
        Color.Parse("#4E9E4E"), Color.Parse("#C95050")
    ];

    private readonly Dictionary<string, IImage> icons = new(StringComparer.OrdinalIgnoreCase);

    public object? GetCachedIcon(string processName) => Get(processName);

    public Task<object?> LoadIconAsync(string processName) => Task.FromResult<object?>(Get(processName));

    private IImage Get(string processName)
    {
        if (!icons.TryGetValue(processName, out var icon))
        {
            icon = DemoData.IsSystemProcess(processName) ? DrawSystemIcon() : DrawAppIcon(processName);
            icons[processName] = icon;
        }

        return icon;
    }

    private static IImage DrawAppIcon(string name)
    {
        // By position in the app list, so a colour says nothing about whose app it is.
        var apps = DemoData.Apps.Where(app => !app.System).ToList();
        var index = Math.Max(0, apps.FindIndex(app => string.Equals(app.Name, name, StringComparison.OrdinalIgnoreCase)));
        var colour = Palette[index % Palette.Length];

        var bitmap = new RenderTargetBitmap(new PixelSize(PixelSize, PixelSize));
        using var context = bitmap.CreateDrawingContext();
        context.DrawRectangle(new SolidColorBrush(colour), null, new RoundedRect(new Rect(2, 2, 60, 60), 14));

        var letter = new FormattedText(
            name[..1].ToUpperInvariant(), CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface("Segoe UI", FontStyle.Normal, FontWeight.SemiBold), 40, Brushes.White);
        context.DrawText(letter, new Point((PixelSize - letter.Width) / 2, (PixelSize - letter.Height) / 2));
        return bitmap;
    }

    private static IImage DrawSystemIcon()
    {
        var bitmap = new RenderTargetBitmap(new PixelSize(PixelSize, PixelSize));
        using var context = bitmap.CreateDrawingContext();
        var frame = new SolidColorBrush(Color.Parse("#7C8794"));
        context.DrawRectangle(new SolidColorBrush(Color.Parse("#E8ECF1")), new Pen(frame, 4), new RoundedRect(new Rect(6, 10, 52, 44), 6));
        context.DrawRectangle(frame, null, new Rect(6, 10, 52, 12));
        context.DrawRectangle(new SolidColorBrush(Color.Parse("#4C7FD9")), null, new Rect(14, 28, 22, 18));
        return bitmap;
    }
}

/// <summary>The widget service's part the view models rely on: it passes the theme and transparency to the widget.</summary>
internal sealed class DemoMiniWidgetService(MiniWidgetViewModel viewModel) : IMiniWidgetService
{
    public event Action<bool>? VisibilityChanged
    {
        add { }
        remove { }
    }

    public void Show()
    {
    }

    public void Hide()
    {
    }

    public void ApplySettings()
    {
    }

    public void RefreshAppearance(bool darkMode, int transparency) => viewModel.RefreshBackground(darkMode, transparency);

    public void ResetPosition(Window mainWindow)
    {
    }

    public void EnsurePositionOnScreen(Window mainWindow)
    {
    }

    public void Dispose()
    {
    }
}

internal sealed class DemoWindowService : IWindowService
{
    public void MinimizeMainWindow()
    {
    }

    public void CloseMainWindow()
    {
    }

    public void ShowAbout()
    {
    }
}

/// <summary>Nothing a scene does may open a browser.</summary>
internal sealed class DemoExternalLinkService : IExternalLinkService
{
    public void Open(string uri)
    {
    }
}
