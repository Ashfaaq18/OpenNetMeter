using System;
using System.Linq;
using Avalonia;
using OpenNetMeter.Services;

namespace OpenNetMeter;

internal sealed class Program
{
    /// <summary>Held for the process lifetime; null only before Main runs.</summary>
    internal static SingleInstanceGuard? InstanceGuard { get; private set; }

    // A normal exit takes a second or two (it stops the capture and saves). The installer closes by force after this.
    private static readonly TimeSpan ExitRequestTimeout = TimeSpan.FromSeconds(10);

    [STAThread]
    public static void Main(string[] args)
    {
        // The installer's request to close every running copy before it removes the app (see ExitRequest).
        if (args.Any(a => string.Equals(a, "/Exit", StringComparison.OrdinalIgnoreCase)))
        {
            if (OperatingSystem.IsWindows())
                ExitRequest.SendAndWait(ExitRequestTimeout);
            return;
        }

        // A launch at sign-in (/StartMinimized) shouldn't pop up an already running copy;
        // any other launch (shortcut, Start menu) brings it to the front.
        bool startMinimized = args.Any(a => string.Equals(a, "/StartMinimized", StringComparison.OrdinalIgnoreCase));
        InstanceGuard = SingleInstanceGuard.TryAcquire(activateExisting: !startMinimized);
        if (InstanceGuard == null)
            return;

        using (InstanceGuard)
        {
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
    }

    public static AppBuilder BuildAvaloniaApp()
    {
        return AppBuilder.Configure<App>()
            .UsePlatformDetect()
            // Software rendering skips loading ANGLE/Direct3D. Measured on Windows 11: same startup and CPU (also with
            // the speed chart animating), widget transparency unchanged, and ~90 MB (widget only) to ~190 MB (main
            // window open) less memory than the default GPU path.
            .With(new Win32PlatformOptions
            {
                RenderingMode = new[] { Win32RenderingMode.Software },
                CompositionMode = new[] { Win32CompositionMode.RedirectionSurface },
            })
            .LogToTrace();
    }
}
