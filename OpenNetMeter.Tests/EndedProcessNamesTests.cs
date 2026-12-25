using OpenNetMeter.Models;

namespace OpenNetMeter.Tests;

public class EndedProcessNamesTests
{
    [Fact]
    public void NameOf_RemembersAProcessThatEnded()
    {
        var names = new EndedProcessNames();

        names.Ended(4242, "curl");

        Assert.Equal("curl", names.NameOf(4242));
        Assert.Equal("", names.NameOf(4243));
    }

    [Fact]
    public void Started_ForgetsTheProcessThatHadTheIdBefore()
    {
        var names = new EndedProcessNames();
        names.Ended(4242, "curl");

        names.Started(4242);

        Assert.Equal("", names.NameOf(4242));
    }

    [Fact]
    public void Ended_WithoutANameChangesNothing()
    {
        var names = new EndedProcessNames();
        names.Ended(4242, "curl");

        names.Ended(4242, "");
        names.Ended(4243, null);

        Assert.Equal("curl", names.NameOf(4242));
        Assert.Equal("", names.NameOf(4243));
    }

    [Fact]
    public void Ended_KeepsOnlyTheNewestProcesses()
    {
        var names = new EndedProcessNames(capacity: 2);

        names.Ended(1, "one");
        names.Ended(2, "two");
        names.Ended(3, "three");

        Assert.Equal("", names.NameOf(1));
        Assert.Equal("two", names.NameOf(2));
        Assert.Equal("three", names.NameOf(3));
    }

    [Fact]
    public void Ended_AReusedIdKeepsItsNewerName()
    {
        var names = new EndedProcessNames(capacity: 2);

        names.Ended(1, "old");
        names.Started(1);
        names.Ended(1, "new");
        names.Ended(2, "two"); // pushes out the first entry, which had id 1 as well

        Assert.Equal("new", names.NameOf(1));
        Assert.Equal("two", names.NameOf(2));
    }

    [Theory]
    [InlineData("curl.exe", "curl")]
    [InlineData(@"\Device\HarddiskVolume3\Windows\System32\curl.exe", "curl")]
    [InlineData(@"C:\tools\my.tool.exe", "my.tool")]
    [InlineData(@"C:\folder.with.dots\tool", "tool")]
    [InlineData("System", "System")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void NameFromImage_IsTheFileNameWithoutFolderAndExtension(string? image, string expected)
    {
        Assert.Equal(expected, EndedProcessNames.NameFromImage(image));
    }
}
