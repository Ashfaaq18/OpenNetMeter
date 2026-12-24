using System.Xml.Linq;
using OpenNetMeter.Services;

namespace OpenNetMeter.Tests;

/// <summary>Only the toast's content: showing one would put it on the screen of whoever runs the tests.</summary>
public class WindowsToastNotifierTests
{
    private static XElement Build(bool untilDismissed, string message = "message", bool canOpenApp = true) =>
        XElement.Parse(WindowsToastNotifier.BuildXml("title", message, untilDismissed, canOpenApp));

    [Fact]
    public void Text_IsEscaped()
    {
        // A Wi-Fi network can be called anything.
        const string message = "Wi-Fi(<Tom & \"Jerry's\">): 40 GB of 50 GB";
        Assert.Equal(["title", message], Build(false, message).Descendants("text").Select(t => t.Value));
    }

    [Fact]
    public void UntilDismissed_IsAReminderWithTheButtonsItNeeds()
    {
        var toast = Build(untilDismissed: true);
        Assert.Equal("reminder", toast.Attribute("scenario")?.Value);
        var actions = toast.Descendants("action").ToList();
        Assert.Equal(["open", "dismiss"], actions.Select(a => a.Attribute("arguments")?.Value));
        // Handled by Windows, so it doesn't open the app.
        Assert.Equal("system", actions[1].Attribute("activationType")?.Value);
    }

    [Fact]
    public void OnlyTheDismissButton_DoesNotOpenTheApp()
    {
        var arguments = Build(untilDismissed: true).Descendants("action").Select(a => a.Attribute("arguments")?.Value);
        Assert.Equal([true, false], arguments.Select(WindowsToastNotifier.IsOpenRequest));
        // The body, which has no arguments.
        Assert.True(WindowsToastNotifier.IsOpenRequest(string.Empty));
        Assert.True(WindowsToastNotifier.IsOpenRequest(null));
    }

    [Fact]
    public void Otherwise_ItIsAnOrdinaryToast()
    {
        var toast = Build(untilDismissed: false);
        Assert.Null(toast.Attribute("scenario"));
        Assert.Null(toast.Attribute("activationType"));
        Assert.Empty(toast.Descendants("action"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void InAStorePackage_NothingOnTheToastStartsTheApp(bool untilDismissed)
    {
        var toast = Build(untilDismissed, canOpenApp: false);
        Assert.Equal("background", toast.Attribute("activationType")?.Value);
        Assert.All(toast.Descendants("action"), a => Assert.Equal("system", a.Attribute("activationType")?.Value));
        // Still a button on the one that stays up: Windows wouldn't keep it there without.
        Assert.Equal(untilDismissed ? 1 : 0, toast.Descendants("action").Count());
    }
}
