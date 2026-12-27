using Avalonia;
using OpenNetMeter.Services;

namespace OpenNetMeter.Tests;

/// <summary>Keeping the main window on a screen smaller than the window was designed for.</summary>
public class WindowFitTests
{
    private static readonly Size DesignedMin = new(800, 580);

    [Fact]
    public void MinSize_IsTheDesignedMinimumOnAScreenThatHoldsIt()
    {
        Assert.Equal(DesignedMin, WindowFit.MinSize(DesignedMin, new PixelSize(1920, 1040), 1.0));
    }

    [Fact]
    public void MinSize_ShrinksToTheWorkingAreaAtALargeDisplayScale()
    {
        // 1366x768 at 150%, less a 60 px taskbar: 910 x 472 units, shorter than the 580 the window wants.
        Assert.Equal(new Size(800, 472), WindowFit.MinSize(DesignedMin, new PixelSize(1366, 708), 1.5));
    }

    [Fact]
    public void Fit_ShortensAWindowTallerThanTheScreenAndPutsItsTopOnScreen()
    {
        // Where Avalonia centres an 800x580 window on that screen: its title bar is 81 px above the top edge.
        var fitted = WindowFit.Fit(new PixelRect(83, -81, 1200, 870), new PixelRect(0, 0, 1366, 708));

        Assert.Equal(new PixelRect(83, 0, 1200, 708), fitted);
    }

    [Fact]
    public void Fit_BringsAShortenedWindowWhollyOnScreen()
    {
        // Saved at 100% scaling, opened at 150%: the same place, but half as large again, so it would also hang off
        // the right edge, taking the close button with it.
        var fitted = WindowFit.Fit(new PixelRect(283, 74, 1200, 870), new PixelRect(0, 0, 1366, 708));

        Assert.Equal(new PixelRect(166, 0, 1200, 708), fitted);
    }

    [Fact]
    public void Fit_NarrowsAWindowWiderThanTheScreen()
    {
        var fitted = WindowFit.Fit(new PixelRect(-100, 50, 1400, 600), new PixelRect(0, 0, 1280, 680));

        Assert.Equal(new PixelRect(0, 50, 1280, 600), fitted);
    }

    [Theory]
    [InlineData(200, 100)]
    // Left partly off the right and the bottom: that is where the user put it.
    [InlineData(1500, 700)]
    [InlineData(-300, 100)]
    public void Fit_LeavesAWindowTheScreenCanHoldWhereItIs(int x, int y)
    {
        var window = new PixelRect(x, y, 800, 580);

        Assert.Equal(window, WindowFit.Fit(window, new PixelRect(0, 0, 1920, 1040)));
    }

    [Fact]
    public void Fit_BringsATitleBarAboveTheScreenBackDown()
    {
        // The taskbar is at the top here, so the working area starts below it.
        var fitted = WindowFit.Fit(new PixelRect(200, 10, 800, 580), new PixelRect(0, 40, 1920, 1040));

        Assert.Equal(new PixelRect(200, 40, 800, 580), fitted);
    }

    [Fact]
    public void Center_PutsTheWindowInTheMiddleOfTheWorkingArea()
    {
        var centered = WindowFit.Center(new PixelSize(800, 580), new PixelRect(1920, 40, 1920, 1040));

        Assert.Equal(new PixelRect(2480, 270, 800, 580), centered);
    }

    [Fact]
    public void Center_NeverStartsAboveOrLeftOfTheWorkingArea()
    {
        var centered = WindowFit.Center(new PixelSize(1200, 870), new PixelRect(0, 0, 1024, 708));

        Assert.Equal(new PixelRect(0, 0, 1024, 708), centered);
    }
}
