using Avalonia;
using OpenNetMeter.Services;

namespace OpenNetMeter.Tests;

/// <summary>What counts as a full-screen app for hiding the floating mini widget (issue #120).</summary>
public class FullScreenWindowCheckTests
{
    private static readonly PixelRect Monitor = new(0, 0, 1920, 1080);

    [Fact]
    public void AWindowCoveringTheWholeMonitor_IsFullScreen()
    {
        Assert.True(FullScreenWindowCheck.IsFullScreen("Chrome_WidgetWin_1", Monitor, Monitor, maximizedWithFrame: false));
    }

    [Fact]
    public void AWindowReachingPastTheMonitorsEdges_IsFullScreen()
    {
        var window = new PixelRect(-8, -8, 1936, 1096);

        Assert.True(FullScreenWindowCheck.IsFullScreen("UnityWndClass", window, Monitor, maximizedWithFrame: false));
    }

    [Theory]
    // Leaves the taskbar's strip free, at the bottom and at the left.
    [InlineData(0, 0, 1920, 1032)]
    [InlineData(48, 0, 1872, 1080)]
    // An ordinary window somewhere on the monitor.
    [InlineData(200, 100, 800, 600)]
    public void AWindowThatLeavesPartOfTheMonitorFree_IsNotFullScreen(int x, int y, int width, int height)
    {
        var window = new PixelRect(x, y, width, height);

        Assert.False(FullScreenWindowCheck.IsFullScreen("Notepad", window, Monitor, maximizedWithFrame: false));
    }

    [Theory]
    [InlineData("Progman")]
    [InlineData("WorkerW")]
    [InlineData("Shell_TrayWnd")]
    [InlineData("Shell_SecondaryTrayWnd")]
    [InlineData("XamlExplorerHostIslandWindow")]
    [InlineData("MultitaskingViewFrame")]
    [InlineData("ForegroundStaging")]
    [InlineData("Windows.UI.Core.CoreWindow")]
    public void TheDesktopAndShellSurfaces_AreNotFullScreenApps(string className)
    {
        Assert.False(FullScreenWindowCheck.IsFullScreen(className, Monitor, Monitor, maximizedWithFrame: false));
    }

    [Fact]
    public void AMaximizedWindowWithItsFrame_IsNotFullScreen_EvenWhenItCoversTheMonitor()
    {
        // What a maximized window looks like when the taskbar hides itself.
        var window = new PixelRect(-8, -8, 1936, 1096);

        Assert.False(FullScreenWindowCheck.IsFullScreen("Notepad", window, Monitor, maximizedWithFrame: true));
    }

    [Fact]
    public void AnUnknownMonitor_IsNeverCovered()
    {
        Assert.False(FullScreenWindowCheck.IsFullScreen("Chrome_WidgetWin_1", Monitor, default, maximizedWithFrame: false));
    }

    [Fact]
    public void EachMonitorIsJudgedOnItsOwn()
    {
        var second = new PixelRect(1920, 0, 2560, 1440);

        Assert.True(FullScreenWindowCheck.IsFullScreen("mpv", second, second, maximizedWithFrame: false));
        Assert.False(FullScreenWindowCheck.IsFullScreen("mpv", Monitor, second, maximizedWithFrame: false));
    }
}
