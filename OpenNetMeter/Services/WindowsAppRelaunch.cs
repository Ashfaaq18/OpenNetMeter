using System;
using System.Runtime.Versioning;
using OpenNetMeter.Utilities;
using TaskScheduler = Microsoft.Win32.TaskScheduler;

namespace OpenNetMeter.Services;

/// <summary>
/// A scheduled task that starts the app, like the Start-with-Windows one (as administrator without a prompt, and for
/// the Store build through its alias, which survives the update). It tries every minute: a try while a copy still
/// runs does nothing, and the first one after the update has closed the app starts the new version, which removes
/// the task. A task nobody removes deletes itself when its time is up.
/// </summary>
[SupportedOSPlatform("windows")]
internal sealed class WindowsAppRelaunch : IAppRelaunch
{
    internal const string TaskName = "OpenNetMeterAfterUpdate";

    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);
    // Covers the download behind the Store's dialog, which is part of the same step as the install.
    private static readonly TimeSpan Duration = TimeSpan.FromHours(1);

    public void Schedule()
    {
        try
        {
            (string path, string? arguments) = WindowsStartupRegistrationService.ResolveLaunchCommand(startMinimized: true);
            TaskScheduler.TaskService service = TaskScheduler.TaskService.Instance;
            TaskScheduler.TaskDefinition definition = BuildDefinition(service, path, arguments, DateTime.Now);
            service.RootFolder.RegisterTaskDefinition(
                TaskName,
                definition,
                TaskScheduler.TaskCreation.CreateOrUpdate,
                null,
                null,
                definition.Principal.LogonType);
        }
        catch (Exception ex)
        {
            EventLogger.Error("Failed to schedule the app's restart after the update", ex);
        }
    }

    public void Cancel()
    {
        try
        {
            TaskScheduler.TaskService.Instance.RootFolder.DeleteTask(TaskName, exceptionOnNotExists: false);
        }
        catch (Exception ex)
        {
            EventLogger.Error("Failed to remove the restart task of an update", ex);
        }
    }

    internal static TaskScheduler.TaskDefinition BuildDefinition(TaskScheduler.TaskService service, string path, string? arguments, DateTime now)
    {
        TaskScheduler.TaskDefinition definition = service.NewTask();
        definition.RegistrationInfo.Description = "Starts OpenNetMeter again after an update. Removes itself.";
        definition.Principal.RunLevel = TaskScheduler.TaskRunLevel.Highest;
        definition.Principal.LogonType = TaskScheduler.TaskLogonType.InteractiveToken;
        definition.Settings.DisallowStartIfOnBatteries = false;
        definition.Settings.StopIfGoingOnBatteries = false;
        // The task's run is the app itself, for as long as it stays open: no limit, and no second copy meanwhile.
        definition.Settings.ExecutionTimeLimit = TimeSpan.Zero;
        definition.Settings.MultipleInstances = TaskScheduler.TaskInstancesPolicy.IgnoreNew;
        definition.Settings.DeleteExpiredTaskAfter = TimeSpan.FromMinutes(1);
        definition.Settings.Compatibility = TaskScheduler.TaskCompatibility.V2_3;

        var trigger = new TaskScheduler.TimeTrigger
        {
            StartBoundary = now + Interval,
            EndBoundary = now + Interval + Duration,
        };
        trigger.Repetition.Interval = Interval;
        trigger.Repetition.Duration = Duration;
        definition.Triggers.Add(trigger);

        definition.Actions.Add(new TaskScheduler.ExecAction { Path = path, Arguments = arguments ?? string.Empty });
        return definition;
    }
}
