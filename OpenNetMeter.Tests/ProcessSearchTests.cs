using OpenNetMeter.ViewModels;

namespace OpenNetMeter.Tests;

/// <summary>The "Find process" box's rule: a process is listed when its name contains the text, whatever the case.</summary>
public class ProcessSearchTests
{
    [Theory]
    [InlineData("chrome", "chrome")]
    [InlineData("chrome", "chr")]
    [InlineData("chrome", "rom")]
    [InlineData("chrome", "ME")]
    [InlineData("svchost", "ch")]
    [InlineData("MsMpEng", "msmp")]
    [InlineData("Google Drive", "le dr")]
    [InlineData("ÉDITEUR", "éd")]
    public void Matches_WhenTheNameContainsTheText_IgnoringCase(string name, string query)
    {
        Assert.True(ProcessSearch.Matches(name, query));
    }

    [Theory]
    [InlineData("chrome", "chrome.exe")]
    [InlineData("chrome", "firefox")]
    [InlineData("chrome", "c h")]
    public void DoesNotMatch_WhenTheNameDoesNotContainTheText(string name, string query)
    {
        Assert.False(ProcessSearch.Matches(name, query));
    }

    [Fact]
    public void AnEmptyQuery_MatchesEverything()
    {
        Assert.True(ProcessSearch.Matches("chrome", string.Empty));
        Assert.True(ProcessSearch.Matches(string.Empty, string.Empty));
    }

    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("   ", "")]
    [InlineData(" chrome ", "chrome")]
    [InlineData("google drive", "google drive")]
    public void ToQuery_DropsTheSpacesAroundTheText(string? text, string expected)
    {
        Assert.Equal(expected, ProcessSearch.ToQuery(text));
    }
}
