using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using OpenNetMeter.Utilities;

namespace OpenNetMeter.Services;

/// <summary>
/// Lets another process ask every running copy of OpenNetMeter to exit the way the tray menu's Exit does. The
/// installer does that (<c>OpenNetMeter.exe /Exit</c>) before it removes the app, because killing the process skips
/// what a normal exit does: the last usage is saved, and a widget in the Windows 10 taskbar gives the task list its
/// length back (a killed widget leaves an empty gap there until the taskbar next lays itself out).
/// </summary>
internal sealed class ExitRequest : IDisposable
{
    // Global\ = every sign-in session: the installer runs as SYSTEM in session 0, the app in the user's session.
    // The app runs elevated, so the event it creates can be opened by administrators and SYSTEM only.
    private const string DefaultName = @"Global\OpenNetMeter.Exit";

    private readonly EventWaitHandle exitEvent;
    private readonly RegisteredWaitHandle registration;

    private ExitRequest(EventWaitHandle exitEvent, Action onExitRequested)
    {
        this.exitEvent = exitEvent;
        registration = ThreadPool.RegisterWaitForSingleObject(
            exitEvent, (_, _) => onExitRequested(), null, Timeout.Infinite, executeOnlyOnce: true);
    }

    /// <summary>
    /// Invokes <paramref name="onExitRequested"/> (once, on a thread-pool thread) when an exit is requested. Null if
    /// this copy can't listen; the installer then closes it by force, as it always did.
    /// </summary>
    public static ExitRequest? Listen(Action onExitRequested) => Listen(onExitRequested, DefaultName);

    /// <summary>Overload with a custom name so tests don't reach a running copy.</summary>
    internal static ExitRequest? Listen(Action onExitRequested, string name)
    {
        try
        {
            // Manual reset: every copy (one per sign-in session) sees the same request.
            return new ExitRequest(new EventWaitHandle(false, EventResetMode.ManualReset, name), onExitRequested);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or WaitHandleCannotBeOpenedException or IOException or PlatformNotSupportedException)
        {
            EventLogger.Error("Could not listen for exit requests", ex);
            return null;
        }
    }

    /// <summary>
    /// Asks every running copy to exit and waits until they have, or until <paramref name="timeout"/> passes.
    /// Does nothing when no copy is running.
    /// </summary>
    public static void SendAndWait(TimeSpan timeout)
    {
        using var exitEvent = Signal(DefaultName);
        if (exitEvent == null)
            return;

        WaitForOtherCopies(timeout);
        // A copy that is still there keeps the event alive; don't leave it set for the next copy to start.
        exitEvent.Reset();
    }

    /// <summary>Sets the event that running copies listen on and returns it; null when no copy listens.</summary>
    internal static EventWaitHandle? Signal(string name)
    {
        try
        {
            // Only an existing event: creating one here would leave a request for a copy that starts later.
            if (!EventWaitHandle.TryOpenExisting(name, out var exitEvent))
                return null;

            exitEvent.Set();
            return exitEvent;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or PlatformNotSupportedException)
        {
            return null;
        }
    }

    private static void WaitForOtherCopies(TimeSpan timeout)
    {
        var deadline = Stopwatch.StartNew();
        using var self = Process.GetCurrentProcess();
        foreach (var copy in Process.GetProcessesByName(self.ProcessName))
        {
            using (copy)
            {
                if (copy.Id == self.Id)
                    continue;

                try
                {
                    var remaining = timeout - deadline.Elapsed;
                    copy.WaitForExit(remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero);
                }
                catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
                {
                    // Gone already, or one this process may not wait on. The installer's forced close follows either way.
                }
            }
        }
    }

    public void Dispose()
    {
        registration.Unregister(null);
        exitEvent.Dispose();
    }
}
