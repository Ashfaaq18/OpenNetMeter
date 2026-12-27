using OpenNetMeter.Services;

namespace OpenNetMeter.Tests;

public class ExitRequestTests
{
    // Unique per test so a running OpenNetMeter (or another test) never interferes.
    private static string UniqueName() => $@"Local\OpenNetMeterTest-{Guid.NewGuid():N}.Exit";

    [Fact]
    public void ARunningCopyIsToldToExit()
    {
        string name = UniqueName();
        using var requested = new ManualResetEventSlim();
        using var listener = ExitRequest.Listen(requested.Set, name);

        using var sent = ExitRequest.Signal(name);

        Assert.NotNull(listener);
        Assert.NotNull(sent);
        Assert.True(requested.Wait(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public void EveryRunningCopyIsToldToExit()
    {
        // One copy per sign-in session, all listening on the same name.
        string name = UniqueName();
        using var first = new ManualResetEventSlim();
        using var second = new ManualResetEventSlim();
        using var firstListener = ExitRequest.Listen(first.Set, name);
        using var secondListener = ExitRequest.Listen(second.Set, name);

        using var sent = ExitRequest.Signal(name);

        Assert.True(first.Wait(TimeSpan.FromSeconds(5)));
        Assert.True(second.Wait(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public void ARequestWithNoCopyRunningIsNotKeptForTheNextOne()
    {
        string name = UniqueName();

        var sent = ExitRequest.Signal(name);

        using var requested = new ManualResetEventSlim();
        using var listener = ExitRequest.Listen(requested.Set, name);
        Assert.Null(sent);
        Assert.False(requested.Wait(TimeSpan.FromMilliseconds(300)));
    }

    [Fact]
    public void ACopyThatStoppedListeningIsNotCalled()
    {
        string name = UniqueName();
        using var stillListening = ExitRequest.Listen(() => { }, name);
        using var requested = new ManualResetEventSlim();
        ExitRequest.Listen(requested.Set, name)!.Dispose();

        using var sent = ExitRequest.Signal(name);

        Assert.NotNull(sent);
        Assert.False(requested.Wait(TimeSpan.FromMilliseconds(300)));
    }
}
