using OpenNetMeter.ViewModels;

namespace OpenNetMeter.Tests;

/// <summary>The small pure pieces behind the mini widget's taskbar mode.</summary>
public class MiniWidgetTaskbarTests
{
    [Theory]
    [InlineData("35.2Mbps", "35.2", "Mbps")]
    [InlineData("0bps", "0", "bps")]
    [InlineData("1.5 MB/s", "1.5", "MB/s")]
    [InlineData("35,2Mbps", "35,2", "Mbps")]
    [InlineData(" 7 Kbps ", "7", "Kbps")]
    [InlineData("42", "42", "")]
    [InlineData("", "", "")]
    public void SplitValueAndUnit_SplitsAtTheFirstLetter(string text, string value, string unit)
    {
        Assert.Equal((value, unit), MiniWidgetViewModel.SplitValueAndUnit(text));
    }

    [Theory]
    [InlineData(MiniWidgetPlacement.Floating, MiniWidgetPlacement.Floating)]
    [InlineData(MiniWidgetPlacement.Taskbar, MiniWidgetPlacement.Taskbar)]
    // Anything a newer version or a hand-edited file might hold is the floating window everyone already knows.
    [InlineData(2, MiniWidgetPlacement.Floating)]
    [InlineData(-1, MiniWidgetPlacement.Floating)]
    public void Normalize_KnowsOnlyFloatingAndTaskbar(int stored, int expected)
    {
        Assert.Equal(expected, MiniWidgetPlacement.Normalize(stored));
    }

    [Theory]
    [InlineData(false, false, MiniWidgetPlacement.Taskbar)]
    [InlineData(true, false, MiniWidgetPlacement.Floating)]
    // Set to the taskbar but floating for lack of room: choosing the taskbar again would do nothing.
    [InlineData(false, true, MiniWidgetPlacement.Floating)]
    public void NextFromMenu_NeverChoosesThePlacementTheWidgetAlreadyHas(bool inTaskbar, bool waitingForTaskbar, int expected)
    {
        Assert.Equal(expected, MiniWidgetPlacement.NextFromMenu(inTaskbar, waitingForTaskbar));
    }
}
