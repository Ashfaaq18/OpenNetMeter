using Avalonia.Controls;
using OpenNetMeter.Views;

namespace OpenNetMeter.Tests;

/// <summary>
/// When closing the main window hides it to the tray and when it really closes. Windows asks every app before it
/// shuts down, restarts or signs out, and Avalonia answers by closing the windows: a window that refuses makes the
/// app answer "no", and Windows then kills it without the exit code (the final save) having run.
/// </summary>
public class MainWindowCloseTests
{
    [Theory]
    [InlineData(WindowCloseReason.WindowClosing)]
    [InlineData(WindowCloseReason.Undefined)]
    [InlineData(WindowCloseReason.OwnerWindowClosing)]
    public void ClosingTheWindow_HidesItToTheTray(WindowCloseReason reason)
    {
        Assert.True(MainWindow.HidesToTrayOnClose(exiting: false, reason));
    }

    [Theory]
    [InlineData(WindowCloseReason.ApplicationShutdown)]
    [InlineData(WindowCloseReason.OSShutdown)]
    public void WindowsEndingTheSession_ClosesTheWindow(WindowCloseReason reason)
    {
        Assert.False(MainWindow.HidesToTrayOnClose(exiting: false, reason));
    }

    [Theory]
    [InlineData(WindowCloseReason.WindowClosing)]
    [InlineData(WindowCloseReason.ApplicationShutdown)]
    public void ExitingTheApp_ClosesTheWindow(WindowCloseReason reason)
    {
        Assert.False(MainWindow.HidesToTrayOnClose(exiting: true, reason));
    }
}
