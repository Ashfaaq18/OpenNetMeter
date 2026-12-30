using System.Diagnostics;
using System.Security.Principal;
using OpenNetMeter.Services;

namespace OpenNetMeter.Tests;

public class ProcessImagePathTests
{
    [Fact]
    public void FindsThePathOfARunningProcess()
    {
        string? path = ProcessImagePath.TryGet(Environment.ProcessId);

        Assert.Equal(Environment.ProcessPath, path, ignoreCase: true);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void HasNoPathForAProcessIdThatIsNotAProcess(int processId)
    {
        Assert.Null(ProcessImagePath.TryGet(processId));
    }

    // The case the icons were missing for: a protected process refuses to have its memory read (which
    // Process.MainModule does), even by an administrator. Needs administrator rights to be a meaningful check.
    [Fact]
    public void FindsThePathOfAProtectedProcessWhenElevated()
    {
        using var identity = WindowsIdentity.GetCurrent();
        if (!new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator))
            return;

        var lsass = Process.GetProcessesByName("lsass");
        try
        {
            if (lsass.Length == 0)
                return;

            string? path = ProcessImagePath.TryGet(lsass[0].Id);

            Assert.NotNull(path);
            Assert.EndsWith(@"\lsass.exe", path, StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            foreach (var process in lsass)
                process.Dispose();
        }
    }
}
