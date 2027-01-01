using System.Runtime.InteropServices;
using System.Text.Json;
using OpenNetMeter.Services;

namespace OpenNetMeter.Tests;

public class UpdateCheckerTests
{
    private const string X64 = "https://example.com/OpenNetMeter-1.0.0.msi";
    private const string Arm64 = "https://example.com/OpenNetMeter-arm64-1.0.0.msi";

    [Theory]
    [InlineData(Architecture.X64, X64, X64, Arm64)]
    [InlineData(Architecture.X64, X64, Arm64, X64)]
    [InlineData(Architecture.Arm64, Arm64, X64, Arm64)]
    [InlineData(Architecture.Arm64, null, X64)]
    public void SelectDownloadUrl_TakesTheMsiForTheProcessor(Architecture architecture, string? expected, params string[] urls)
    {
        JsonElement assets = JsonSerializer.SerializeToElement(urls.Select(url => new { browser_download_url = url }));

        Assert.Equal(expected, UpdateChecker.SelectDownloadUrl(assets, architecture));
    }
}
