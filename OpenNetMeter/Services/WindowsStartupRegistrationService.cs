using System;
using System.IO;
using System.Linq;
using System.Runtime.Versioning;
using OpenNetMeter.PlatformAbstractions;
using OpenNetMeter.Utilities;
using TaskScheduler = Microsoft.Win32.TaskScheduler;

namespace OpenNetMeter.Services;

[SupportedOSPlatform("windows")]
public sealed class WindowsStartupRegistrationService : IStartupRegistrationService
{
    private const string TaskFolder = "OpenNetMeter";
    private const string TaskName = "OpenNetMeterLogon";

    // RepairIfStale runs on a thread-pool thread and can overlap a user toggling SetEnabled; without
    // this a repair could recreate a task the user just removed.
    private static readonly object RegistrationLock = new();

    public bool IsEnabled()
    {
        try
        {
            TaskScheduler.TaskFolder folder = TaskScheduler.TaskService.Instance.RootFolder.SubFolders[TaskFolder];
            return folder.Tasks.Exists(TaskName);
        }
        catch
        {
            return false;
        }
    }

    private void RemoveONMStartupTask()
    {
        try
        {
            TaskScheduler.TaskFolder rootFolder = TaskScheduler.TaskService.Instance.RootFolder;
            if (rootFolder.SubFolders.Exists(TaskFolder))
            {
                TaskScheduler.TaskFolder folder = rootFolder.SubFolders[TaskFolder];
                for (int i = folder.Tasks.Count - 1; i >= 0; i--)
                {
                    folder.DeleteTask(folder.Tasks[i].Name);
                }
                rootFolder.DeleteFolder(TaskFolder);
            }
        }
        catch (Exception ex)
        {
            EventLogger.Error("Error while removing startup task registration", ex);
        }
    }

    public void SetEnabled(bool enabled, bool startMinimized)
    {
        lock (RegistrationLock)
        {
            if (enabled)
            {
                CreateONMStartupTask(startMinimized);
            }
            else
            {
                RemoveONMStartupTask();
            }
        }
    }

    public void RepairIfStale(bool startMinimized)
    {
        lock (RegistrationLock)
        {
            try
            {
                TaskScheduler.TaskFolder rootFolder = TaskScheduler.TaskService.Instance.RootFolder;
                if (!rootFolder.SubFolders.Exists(TaskFolder))
                    return;

                TaskScheduler.TaskFolder folder = rootFolder.SubFolders[TaskFolder];
                if (!folder.Tasks.Exists(TaskName))
                    return;

                TaskScheduler.Task task = folder.Tasks[TaskName];
                TaskScheduler.ExecAction? action = task.Definition.Actions
                    .OfType<TaskScheduler.ExecAction>()
                    .FirstOrDefault();
                if (action is null)
                    return;

                string actionPath = Environment.ExpandEnvironmentVariables(action.Path ?? string.Empty);
                bool actionPathStale = IsActionPathStale(actionPath, File.Exists);
                bool hasExecutionTimeLimit = task.Definition.Settings.ExecutionTimeLimit != TimeSpan.Zero;
                if (!actionPathStale && !hasExecutionTimeLimit)
                    return;

                if (actionPathStale)
                {
                    EventLogger.Info($"Startup task pointed at a missing path '{actionPath}'; re-registering it for the current install.");
                    CreateONMStartupTask(startMinimized);
                    return;
                }

                // The old registration used Task Scheduler's default 72-hour limit, which silently stops the
                // tray copy after three days. Update it in place; the running instance is not interrupted.
                task.Definition.Settings.ExecutionTimeLimit = TimeSpan.Zero;
                task.RegisterChanges();
                EventLogger.Info("Removed the 72-hour execution time limit from the startup task");
            }
            catch (Exception ex)
            {
                EventLogger.Error("Error repairing startup task", ex);
            }
        }
    }

    /// <summary>
    /// True only for an absolute action path whose file is gone. Bare commands such as "dotnet"
    /// (dev runs via the managed entry point) are never considered stale.
    /// </summary>
    internal static bool IsActionPathStale(string? actionPath, Func<string, bool> fileExists)
    {
        if (string.IsNullOrWhiteSpace(actionPath))
            return false;

        return Path.IsPathRooted(actionPath) && !fileExists(actionPath);
    }

    private static void CreateONMStartupTask(bool startMinimized)
    {
        try
        {
            TaskScheduler.TaskFolder rootFolder = TaskScheduler.TaskService.Instance.RootFolder;
            TaskScheduler.TaskFolder folder;
            if (rootFolder.SubFolders.Exists(TaskFolder))
            {
                folder = rootFolder.SubFolders[TaskFolder];
                for (int i = folder.Tasks.Count - 1; i >= 0; i--)
                {
                    folder.DeleteTask(folder.Tasks[i].Name);
                }
            }
            else
            {
                folder = rootFolder.CreateFolder(TaskFolder);
            }

            TaskScheduler.TaskDefinition td = TaskScheduler.TaskService.Instance.NewTask();
            td.RegistrationInfo.Description = "Run OpenNetMeter Avalonia on system log on";
            td.Principal.RunLevel = TaskScheduler.TaskRunLevel.Highest;
            td.Principal.LogonType = TaskScheduler.TaskLogonType.InteractiveToken;
            td.Settings.DisallowStartIfOnBatteries = false;
            td.Settings.StopIfGoingOnBatteries = false;
            // The wrapper defaults this to Task Scheduler's three days, which would kill the tray app
            // while it is still running. Zero means no limit.
            td.Settings.ExecutionTimeLimit = TimeSpan.Zero;
            td.Settings.Compatibility = TaskScheduler.TaskCompatibility.V2_3;

            TaskScheduler.LogonTrigger logonTrigger = new TaskScheduler.LogonTrigger
            {
                Enabled = true,
                UserId = null
            };
            td.Triggers.Add(logonTrigger);

            (string path, string? arguments) = ResolveLaunchCommand(startMinimized);

            TaskScheduler.ExecAction action = new TaskScheduler.ExecAction
            {
                Path = path,
                Arguments = arguments ?? string.Empty
            };

            td.Actions.Add(action);

            folder.RegisterTaskDefinition(
                TaskName,
                td,
                TaskScheduler.TaskCreation.CreateOrUpdate,
                null,
                null,
                td.Principal.LogonType);
        }
        catch (Exception ex)
        {
            EventLogger.Error("Error creating startup task", ex);
        }
    }

    internal static (string path, string? arguments) ResolveLaunchCommand(bool startMinimized)
    {
        string? processPath = Environment.ProcessPath;
        string minimizedArgument = startMinimized ? " /StartMinimized" : string.Empty;

        // MSIX: launching the exe by path runs it without package identity (separate AppData, so a second
        // database and settings file), and that path changes with every package update. The execution alias
        // keeps identity and a stable path. Requires the windows.appExecutionAlias manifest extension.
        if (AppPackage.IsPackaged)
        {
            string aliasPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Microsoft", "WindowsApps", ExecutionAlias);

            if (File.Exists(aliasPath))
                return (aliasPath, startMinimized ? "/StartMinimized" : null);

            EventLogger.Error($"Packaged app has no execution alias at '{aliasPath}'; startup task will launch without package identity.");
        }

        if (!string.IsNullOrWhiteSpace(processPath) &&
            !string.Equals(Path.GetFileName(processPath), "dotnet.exe", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(Path.GetFileName(processPath), "dotnet", StringComparison.OrdinalIgnoreCase))
        {
            return (processPath, startMinimized ? "/StartMinimized" : null);
        }

        string baseDirectory = AppContext.BaseDirectory;
        string assemblyFileName = $"{AppDomain.CurrentDomain.FriendlyName}.dll";
        string managedEntryPoint = Path.Combine(baseDirectory, assemblyFileName);

        if (File.Exists(managedEntryPoint))
        {
            return ("dotnet", $"\"{managedEntryPoint}\"{minimizedArgument}");
        }

        string fallbackExe = Path.Combine(AppContext.BaseDirectory, "OpenNetMeter.exe");
        return (fallbackExe, startMinimized ? "/StartMinimized" : null);
    }

    // Must match <desktop:ExecutionAlias Alias="..."/> in the MSIX manifest.
    private const string ExecutionAlias = "OpenNetMeter.exe";
}

