using System.Globalization;
using System.Text.Json.Nodes;
using OpenNetMeter.Localization;
using OpenNetMeter.Models;
using OpenNetMeter.PlatformAbstractions;
using OpenNetMeter.Properties;
using OpenNetMeter.Services;
using OpenNetMeter.Utilities;
using OpenNetMeter.ViewModels;

namespace OpenNetMeter.Tests;

/// <summary>Choosing the language, formatting in it, and texts that view models build following a change.</summary>
[Collection(LanguageCollection.Name)]
public class LocalizerTests : IDisposable
{
    private static readonly DateTime October = new(2026, 10, 22, 14, 5, 0);

    public void Dispose() => Localizer.Apply("en");

    [Theory]
    // The user's choice wins over Windows.
    [InlineData("de", "en-US", "de")]
    [InlineData("ZH-hans", "en-US", "zh-Hans")]
    [InlineData("en", "de-DE", "en")]
    // Following the system.
    [InlineData("", "de-AT", "de")]
    [InlineData("", "es-MX", "es")]
    [InlineData("", "zh-CN", "zh-Hans")]
    [InlineData("", "zh-SG", "zh-Hans")]
    [InlineData(null, "en-GB", "en")]
    // No translation: English. Traditional Chinese readers aren't given Simplified without asking.
    [InlineData("", "fr-FR", "en")]
    [InlineData("", "zh-TW", "en")]
    [InlineData("", "", "en")]
    // A setting from a newer version.
    [InlineData("ja", "de-DE", "de")]
    public void Resolve_PicksTheLanguage(string? setting, string windowsLanguage, string expected)
    {
        Assert.Equal(expected, Localizer.Resolve(setting, CultureInfo.GetCultureInfo(windowsLanguage)).Code);
    }

    [Fact]
    public void FormatCulture_TakesNamesFromTheLanguage_AndEverythingElseFromTheRegion()
    {
        var region = CultureInfo.GetCultureInfo("en-US");
        var german = CultureInfo.GetCultureInfo("de");

        var culture = Localizer.CreateFormatCulture(region, german);

        Assert.Equal("Oktober", October.ToString("MMMM", culture));
        Assert.Equal(October12Hour, October.ToString("t", culture));
        Assert.Equal("1,234.5", 1234.5.ToString("#,0.0", culture));
    }

    private static readonly string October12Hour = October.ToString("t", CultureInfo.GetCultureInfo("en-US"));

    [Fact]
    public void FormatCulture_IsTheRegionItself_WhenItSpeaksTheLanguageOrHasItsOwnCalendar()
    {
        var austria = CultureInfo.GetCultureInfo("de-AT");
        Assert.Same(austria, Localizer.CreateFormatCulture(austria, CultureInfo.GetCultureInfo("de")));

        // Thailand counts Buddhist years.
        var thailand = CultureInfo.GetCultureInfo("th-TH");
        Assert.Same(thailand, Localizer.CreateFormatCulture(thailand, CultureInfo.GetCultureInfo("de")));
    }

    [Theory]
    [InlineData("en", "22 Oct 2026")]
    [InlineData("zh-Hans", "2026年10月22日")]
    public void Dates_FollowTheLanguage(string code, string expected)
    {
        Localizer.Apply(code);

        Assert.Equal(expected, DisplayDateFormat.Date(October));
    }

    [Fact]
    public void Apply_RaisesLanguageChanged_OnlyWhenTheLanguageChanges()
    {
        int raised = 0;
        void Count() => raised++;
        Localizer.LanguageChanged += Count;
        try
        {
            Localizer.Apply("de");
            Localizer.Apply("de");
            Assert.Equal(1, raised);
            Assert.Equal("de", Localizer.Current.Code);
        }
        finally
        {
            Localizer.LanguageChanged -= Count;
        }
    }

    [Fact]
    public void GetTexts_ReturnsEveryTextInTheCurrentLanguage()
    {
        Localizer.Apply("de");

        var texts = Localizer.GetTexts().ToDictionary();

        Assert.Equal("Einstellungen", texts["Main_TabSettings"]);
    }

    [Fact]
    public void ExportStatus_AFailureStaysAndFollowsTheLanguage()
    {
        var status = new ExportStatusViewModel(new PlaceholderFileRevealService());
        status.ShowError();
        var raised = new List<string?>();
        status.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

        Localizer.Apply("de");
        status.RefreshLanguage();

        Assert.Equal("Export fehlgeschlagen.", status.Message);
        Assert.Contains(nameof(status.Message), raised);
    }

    [Fact]
    public void WeeklyTrend_RefreshesItsDaysWithoutRereadingThem()
    {
        var trend = new WeeklyUsageTrendViewModel();
        trend.Apply(new WeeklyTrendData(October.Date, new() { [20261022] = (2048, 1024) }));

        Localizer.Apply("zh-Hans");
        trend.RefreshLanguage();

        Assert.StartsWith("10月22日", trend.Days[^1].TooltipText);
        Assert.Contains("2 KB", trend.Days[^1].TooltipText);
    }

    [Fact]
    public void RecordingResults_FollowTheLanguage()
    {
        var recording = new TrafficRecording(October);
        recording.Stop(October.AddMinutes(1));
        var results = new RecordingResultsViewModel(recording, new PlaceholderProcessIconService(), new NoLinks(), new PlaceholderFileSaveDialogService(), new PlaceholderFileRevealService());
        Assert.Equal("No network", results.AdaptersText);

        Localizer.Apply("de");

        Assert.Equal("Kein Netzwerk", results.AdaptersText);
        Assert.StartsWith("22. Okt", results.StartedText);
    }

    [Fact]
    public async Task UsageLimit_FollowsTheLanguage_WithoutAlertingAgain()
    {
        var posts = new List<Action>();
        var alerts = new List<UsageLimitAlert>();
        var summary = new SummaryViewModel(
            new PlaceholderNetworkCaptureService(), new PlaceholderProcessIconService(), new NoLinks(), new PlaceholderFileSaveDialogService(),
            new PlaceholderFileRevealService(), _ => { }, () => 0, startFallbackTimer: false,
            (_, _, _) => (0, 0), (_, _, _) => []);
        using var monitor = new UsageLimitMonitor(
            summary, (_, _, _) => (1000L * 1000 * 1000, 0), () => October, posts.Add, default, _ => { });
        monitor.AlertRaised += alerts.Add;
        monitor.Configure(UsageLimitTests.Limit(amount: 1000, profile: "Ethernet", resetDay: 15));
        await monitor.PendingRead;
        posts.Single()();
        Assert.Equal("1000 MB of 1000 MB used since 15 Oct. Resets on 15 Nov.", monitor.State.StatusText);

        Localizer.Apply("de");
        monitor.RefreshLanguage();
        Assert.Equal("1000 MB von 1000 MB seit dem 15. Oktober verbraucht. Zurücksetzung am 15. November.", monitor.State.StatusText);

        Localizer.Apply("zh-Hans");
        monitor.RefreshLanguage();
        Assert.Equal("自 10月15日起已用 1000 MB / 1000 MB。将于 11月15日重置。", monitor.State.StatusText);
        Assert.Empty(alerts);
    }

    [Fact]
    public void HtmlReport_IsWrittenInTheLanguage()
    {
        Localizer.Apply("de");
        var writer = new StringWriter();

        UsageExporter.WriteHtml(writer, [new(new DateOnly(2026, 10, 22), "Wi-Fi", "a.exe", 10, 5)], null, null, null);

        var html = writer.ToString();
        Assert.Contains("<html lang=\"de\">", html);
        Assert.Contains("<h3>Nach Prozess</h3>", html);
        // The totals keep their colours, which are matched by label.
        Assert.Contains("<dt>Download gesamt</dt><dd class=\"dl\">", html);
    }

    [Fact]
    public void Csv_StaysTheSameInEveryLanguage()
    {
        Localizer.Apply("de");
        var writer = new StringWriter();

        UsageExporter.WriteCsv(writer, [new(new DateOnly(2026, 10, 22), "Wi-Fi", "a.exe", 10, 5)]);

        Assert.Equal(["Date,Adapter,Process,DownloadBytes,UploadBytes", "2026-10-22,Wi-Fi,a.exe,10,5"],
            writer.ToString().Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries));
    }

    [Fact]
    public void TheLanguageIsSaved()
    {
        var path = Path.Combine(Path.GetTempPath(), $"onm-language-{Guid.NewGuid():N}.json");
        var previous = SettingsManager.Current.Language;
        try
        {
            SettingsManager.Current.Language = "es";
            SettingsManager.Save(path);

            Assert.Equal("es", JsonNode.Parse(File.ReadAllText(path))![nameof(AppSettings.Language)]!.GetValue<string>());
        }
        finally
        {
            SettingsManager.Current.Language = previous;
            File.Delete(path);
        }
    }

    private sealed class NoLinks : IExternalLinkService
    {
        public void Open(string uri) { }
    }
}
