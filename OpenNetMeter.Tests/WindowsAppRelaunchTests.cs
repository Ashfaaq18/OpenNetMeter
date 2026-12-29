using System;
using System.Linq;
using OpenNetMeter.Services;
using TaskScheduler = Microsoft.Win32.TaskScheduler;

namespace OpenNetMeter.Tests;

/// <summary>The task that starts the app again after an update. Nothing is registered here.</summary>
public class WindowsAppRelaunchTests
{
    private static readonly DateTime Now = new(2026, 12, 28, 10, 0, 0);
    private const string Alias = @"C:\Users\someone\AppData\Local\Microsoft\WindowsApps\OpenNetMeter.exe";

    private static TaskScheduler.TaskDefinition Build() =>
        WindowsAppRelaunch.BuildDefinition(TaskScheduler.TaskService.Instance, Alias, "/StartMinimized", Now);

    [Fact]
    public void StartsTheApp_AsAdministrator_InTheTray()
    {
        var definition = Build();

        var action = Assert.IsType<TaskScheduler.ExecAction>(Assert.Single(definition.Actions));
        Assert.Equal(Alias, action.Path);
        Assert.Equal("/StartMinimized", action.Arguments);
        Assert.Equal(TaskScheduler.TaskRunLevel.Highest, definition.Principal.RunLevel);
    }

    [Fact]
    public void TriesEveryMinute_ForAnHour_FromAMinuteAfterItIsScheduled()
    {
        var trigger = Assert.IsType<TaskScheduler.TimeTrigger>(Assert.Single(Build().Triggers));

        Assert.Equal(Now.AddMinutes(1), trigger.StartBoundary);
        Assert.Equal(TimeSpan.FromMinutes(1), trigger.Repetition.Interval);
        Assert.Equal(TimeSpan.FromHours(1), trigger.Repetition.Duration);
        Assert.Equal(Now.AddMinutes(61), trigger.EndBoundary);
    }

    [Fact]
    public void TheAppItStarts_IsNotStoppedAfterThreeDays_NorOnBattery()
    {
        var settings = Build().Settings;

        // The task's run lasts as long as the app does; the default limit would close the app after 72 hours.
        Assert.Equal(TimeSpan.Zero, settings.ExecutionTimeLimit);
        Assert.False(settings.StopIfGoingOnBatteries);
        Assert.False(settings.DisallowStartIfOnBatteries);
        Assert.Equal(TaskScheduler.TaskInstancesPolicy.IgnoreNew, settings.MultipleInstances);
    }

    [Fact]
    public void ATaskNobodyRemoved_DeletesItself()
    {
        Assert.Equal(TimeSpan.FromMinutes(1), Build().Settings.DeleteExpiredTaskAfter);
    }
}
