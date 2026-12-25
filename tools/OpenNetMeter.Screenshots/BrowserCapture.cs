using System.Diagnostics;
using System.Globalization;

namespace OpenNetMeter.Screenshots;

/// <summary>
/// Screenshots of a local HTML file (the app's exported report), taken with Microsoft Edge running headless: no
/// window appears, and it uses a throwaway profile, so it neither needs nor disturbs an Edge that is open.
/// </summary>
internal static class BrowserCapture
{
    /// <summary>Set this environment variable to the full path of another Chromium browser to use it instead.</summary>
    public const string BrowserVariable = "ONM_SCREENSHOT_BROWSER";

    /// <param name="width">Page width in CSS pixels; the image is <paramref name="scale"/> times as wide.</param>
    public static void Capture(string htmlPath, string pngPath, int width, int height, double scale, string profileDirectory)
    {
        var browser = FindBrowser();
        var arguments = new List<string>
        {
            "--headless=new",
            "--disable-gpu",
            "--hide-scrollbars",
            "--no-first-run",
            "--no-default-browser-check",
            "--disable-extensions",
            "--disable-sync",
            "--disable-background-networking",
            $"--user-data-dir={profileDirectory}",
            $"--window-size={width},{height}",
            $"--force-device-scale-factor={scale.ToString("0.##", CultureInfo.InvariantCulture)}",
            $"--screenshot={pngPath}"
        };
        arguments.Add(new Uri(htmlPath).AbsoluteUri);

        File.Delete(pngPath);
        var start = new ProcessStartInfo(browser)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true,
            RedirectStandardOutput = true
        };
        foreach (var argument in arguments)
            start.ArgumentList.Add(argument);

        using var process = Process.Start(start) ?? throw new InvalidOperationException($"Could not start {browser}.");
        // Read both so a chatty browser can't fill a pipe and hang.
        var error = process.StandardError.ReadToEndAsync();
        _ = process.StandardOutput.ReadToEndAsync();
        if (!process.WaitForExit(TimeSpan.FromSeconds(90)))
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException($"{Path.GetFileName(browser)} did not finish the screenshot within 90 seconds.");
        }

        // The exe that was started is only a launcher: it hands over to the browser proper and exits at once, and the
        // screenshot is written a moment later. Wait for the file, and for it to stop growing.
        var deadline = Environment.TickCount64 + 60_000;
        long lastLength = -1;
        while (true)
        {
            var length = File.Exists(pngPath) ? new FileInfo(pngPath).Length : -1;
            if (length > 0 && length == lastLength && CanOpen(pngPath))
                return;
            if (Environment.TickCount64 > deadline)
                throw new InvalidOperationException($"{Path.GetFileName(browser)} wrote no screenshot within a minute (exit code {process.ExitCode}).\n{error.Result}");

            lastLength = length;
            Thread.Sleep(150);
        }
    }

    private static bool CanOpen(string path)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
    }

    private static string FindBrowser()
    {
        var chosen = Environment.GetEnvironmentVariable(BrowserVariable);
        if (!string.IsNullOrWhiteSpace(chosen))
            return File.Exists(chosen) ? chosen : throw new FileNotFoundException($"{BrowserVariable} points at {chosen}, which doesn't exist.");

        var roots = new[]
        {
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
        };
        var candidates = roots.Where(r => r.Length > 0).SelectMany(root => new[]
        {
            Path.Combine(root, "Microsoft", "Edge", "Application", "msedge.exe"),
            Path.Combine(root, "Google", "Chrome", "Application", "chrome.exe")
        });

        return candidates.FirstOrDefault(File.Exists)
            ?? throw new FileNotFoundException($"Microsoft Edge was not found; the HTML report scenes need it. Set {BrowserVariable} to a Chromium browser's exe to use that.");
    }
}
