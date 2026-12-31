using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.Versioning;
using System.Threading;
using System.Threading.Tasks;
using OpenNetMeter.Models;
using OpenNetMeter.PlatformAbstractions;
using OpenNetMeter.Properties;
using OpenNetMeter.Utilities;
using AvaloniaBitmap = Avalonia.Media.Imaging.Bitmap;

namespace OpenNetMeter.Services;

/// <summary>
/// Loads process icons in batches. Requests queue up and one worker drains them together: ONE process snapshot per
/// batch maps the requested names to executable paths (taking a snapshot per icon made a screenful of new rows
/// expensive), then the icons are extracted from those paths with limited parallelism.
///
/// An icon found this way is also kept on disk (<see cref="IProcessIconStore"/>), and a program that is not running
/// gets the kept one: History lists programs from past days, most of which are not running when it is opened.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsProcessIconService : IProcessIconService
{
    private static readonly Lazy<AvaloniaBitmap?> DefaultIcon = new(CreateDefaultIcon);

    /// <summary>How long the worker waits after the first request, so requests made together share one snapshot.</summary>
    private static readonly TimeSpan BatchWindow = TimeSpan.FromMilliseconds(20);

    /// <summary>Icons extracted at the same time within a batch.</summary>
    private const int IconParallelism = 3;

    // Loaded icons (including the default-icon fallback), by process name.
    private readonly ConcurrentDictionary<string, object?> cache = new(StringComparer.OrdinalIgnoreCase);
    // Loads that are queued or running, so concurrent requests for one name share a single load.
    private readonly Dictionary<string, TaskCompletionSource<object?>> pending = new(StringComparer.OrdinalIgnoreCase);
    // Names waiting for the next batch. Guarded by pendingLock, like pending and workerRunning.
    private readonly List<string> queue = [];
    private readonly object pendingLock = new();
    private bool workerRunning;

    private readonly Func<IReadOnlySet<string>, IReadOnlyDictionary<string, string>> snapshotExecutablePaths;
    private readonly Func<string, object?> loadIconFromPath;
    private readonly Func<object?> getDefaultIcon;
    private readonly Func<Task>? waitForBatch;
    private readonly int iconParallelism;
    private readonly Action<string, Exception> logError;
    private readonly IProcessIconStore? store;
    private readonly Func<DateTime?>? storeCutoffUtc;
    private int storePruned;

    public WindowsProcessIconService()
        : this(
            SnapshotExecutablePaths,
            LoadIconFromPath,
            () => DefaultIcon.Value,
            () => Task.Delay(BatchWindow),
            IconParallelism,
            (message, ex) => EventLogger.Error(message, ex),
            CreateFileStore(),
            HistoryCutoffUtc)
    {
        // Build the fallback icon off the startup path; the first row to need it would otherwise pay for it.
        Task.Run(() => DefaultIcon.Value);
    }

    // Test seam: lets tests count snapshots and extractions, and decide when a batch starts, without touching real processes.
    // snapshotExecutablePaths gets the wanted process names (no extension) and returns name -> executable path for
    // those it found; waitForBatch (null = don't wait) is what the worker awaits before it drains the queue;
    // logError is where failures are reported (tests replace it so they don't write to the Windows Event Log).
    // store (null = keep nothing) holds the icons of programs seen running; storeCutoffUtc says how far back the
    // history goes (null = forever), and kept icons that nothing has used since then are removed once per run.
    internal WindowsProcessIconService(
        Func<IReadOnlySet<string>, IReadOnlyDictionary<string, string>> snapshotExecutablePaths,
        Func<string, object?> loadIconFromPath,
        Func<object?> getDefaultIcon,
        Func<Task>? waitForBatch,
        int iconParallelism,
        Action<string, Exception> logError,
        IProcessIconStore? store = null,
        Func<DateTime?>? storeCutoffUtc = null)
    {
        this.store = store;
        this.storeCutoffUtc = storeCutoffUtc;
        this.snapshotExecutablePaths = snapshotExecutablePaths;
        this.loadIconFromPath = loadIconFromPath;
        this.getDefaultIcon = getDefaultIcon;
        this.waitForBatch = waitForBatch;
        this.iconParallelism = Math.Max(1, iconParallelism);
        this.logError = logError;
    }

    public object? GetCachedIcon(string processName)
    {
        if (!string.IsNullOrWhiteSpace(processName) && cache.TryGetValue(processName, out var icon))
            return icon;

        return getDefaultIcon();
    }

    /// <summary>
    /// Deletes the icons kept on disk, and forgets the loaded ones so that the programs still running are kept
    /// again as their rows come back.
    /// </summary>
    public void ClearStoredIcons()
    {
        try
        {
            store?.Clear();
        }
        catch (Exception ex)
        {
            logError("Failed to delete the kept process icons", ex);
        }

        cache.Clear();
    }

    public Task<object?> LoadIconAsync(string processName)
    {
        if (string.IsNullOrWhiteSpace(processName))
            return Task.FromResult(getDefaultIcon());

        if (cache.TryGetValue(processName, out var cached))
            return Task.FromResult(cached);

        lock (pendingLock)
        {
            // Re-check under the lock: a load may have finished since the lock-free lookup above.
            if (cache.TryGetValue(processName, out cached))
                return Task.FromResult(cached);

            if (!pending.TryGetValue(processName, out var load))
            {
                load = new TaskCompletionSource<object?>(TaskCreationOptions.RunContinuationsAsynchronously);
                pending[processName] = load;
                queue.Add(processName);

                if (!workerRunning)
                {
                    workerRunning = true;
                    _ = Task.Run(RunWorkerAsync);
                }
            }

            return load.Task;
        }
    }

    /// <summary>Drains the queue batch by batch until it is empty; the next request starts a new worker.</summary>
    private async Task RunWorkerAsync()
    {
        try
        {
            if (waitForBatch != null)
                await waitForBatch().ConfigureAwait(false);

            while (true)
            {
                string[] batch;
                lock (pendingLock)
                {
                    if (queue.Count == 0)
                    {
                        workerRunning = false;
                        return;
                    }

                    batch = [.. queue];
                    queue.Clear();
                }

                LoadBatch(batch);
            }
        }
        catch (Exception ex)
        {
            // Nothing in a batch is expected to throw (each step is guarded), but a request must never wait forever.
            logError("Failed to load process icons", ex);
            FailAllPending();
        }
    }

    private void LoadBatch(string[] names)
    {
        PruneStoreOnce();

        try
        {
            // Blank stems (".exe") have no process to look for.
            var stems = names.ToDictionary(name => name, name => Path.GetFileNameWithoutExtension(name), StringComparer.OrdinalIgnoreCase);
            var wanted = stems.Values
                .Where(stem => !string.IsNullOrWhiteSpace(stem))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            IReadOnlyDictionary<string, string> paths = new Dictionary<string, string>();
            if (wanted.Count > 0)
            {
                try
                {
                    paths = snapshotExecutablePaths(wanted);
                }
                catch (Exception ex)
                {
                    logError("Failed to resolve process icons", ex);
                }
            }

            Parallel.ForEach(
                names,
                new ParallelOptions { MaxDegreeOfParallelism = iconParallelism },
                name => Complete(name, LoadIconOrDefault(name, stems[name], paths)));
        }
        catch (Exception ex)
        {
            logError("Failed to load a batch of process icons", ex);
        }
        finally
        {
            // Whatever the batch didn't complete (it failed part-way) gets the default icon instead of hanging.
            foreach (var name in names)
                Complete(name, getDefaultIcon());
        }
    }

    private object? LoadIconOrDefault(string name, string stem, IReadOnlyDictionary<string, string> paths)
    {
        if (string.IsNullOrWhiteSpace(stem))
            return getDefaultIcon();

        if (paths.TryGetValue(stem, out var path))
        {
            try
            {
                var icon = loadIconFromPath(path);
                if (icon != null && !ReferenceEquals(icon, getDefaultIcon()))
                {
                    Keep(stem, icon);
                    return icon;
                }
            }
            catch (Exception ex)
            {
                logError($"Failed to load process icon for '{name}'", ex);
            }
        }

        // Not running now, or its file gave no icon: the one kept from the last time it did.
        return Kept(stem) ?? getDefaultIcon();
    }

    private void Keep(string stem, object icon)
    {
        try
        {
            store?.Save(stem, icon);
        }
        catch (Exception ex)
        {
            logError($"Failed to keep the process icon of '{stem}'", ex);
        }
    }

    private object? Kept(string stem)
    {
        try
        {
            return store?.Load(stem);
        }
        catch (Exception ex)
        {
            logError($"Failed to read the kept process icon of '{stem}'", ex);
            return null;
        }
    }

    /// <summary>
    /// Once per run, with the first batch: by then the settings are loaded, and the folder is small enough to
    /// walk on the worker thread.
    /// </summary>
    private void PruneStoreOnce()
    {
        if (store == null || storeCutoffUtc == null || Interlocked.Exchange(ref storePruned, 1) != 0)
            return;

        try
        {
            if (storeCutoffUtc() is { } cutoff)
                store.Prune(cutoff);
        }
        catch (Exception ex)
        {
            logError("Failed to remove old kept process icons", ex);
        }
    }

    /// <summary>Caches the icon and releases everyone waiting for it. Does nothing for a name that is already done.</summary>
    private void Complete(string name, object? icon)
    {
        TaskCompletionSource<object?>? load;
        lock (pendingLock)
        {
            if (!pending.Remove(name, out load))
                return;

            cache[name] = icon;
        }

        load.TrySetResult(icon);
    }

    private void FailAllPending()
    {
        string[] names;
        lock (pendingLock)
        {
            names = [.. pending.Keys];
            queue.Clear();
            workerRunning = false;
        }

        foreach (var name in names)
            Complete(name, getDefaultIcon());
    }

    /// <summary>
    /// One process snapshot for a whole batch: the executable path of a process for each wanted name (no extension,
    /// case-insensitive). Only the wanted processes are asked for their path.
    /// </summary>
    private static IReadOnlyDictionary<string, string> SnapshotExecutablePaths(IReadOnlySet<string> wantedNames)
    {
        var paths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        Process[] processes;
        try
        {
            processes = Process.GetProcesses();
        }
        catch (Exception ex)
        {
            EventLogger.Error("Failed to take a process snapshot for icons", ex);
            return paths;
        }

        try
        {
            foreach (var process in processes)
            {
                string? name = null;
                try
                {
                    name = process.ProcessName;
                    if (!wantedNames.Contains(name) || paths.ContainsKey(name))
                        continue;

                    // Not Process.MainModule: that fails for protected processes (see ProcessImagePath).
                    var path = ProcessImagePath.TryGet(process.Id);
                    if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
                    {
                        paths[name] = path;
                        if (paths.Count == wantedNames.Count)
                            break;
                    }
                }
                catch (Win32Exception ex) when (ex.NativeErrorCode == 5 || ex.NativeErrorCode == unchecked((int)0x80004005))
                {
                    // Access denied on a process's name is expected for a few system processes
                    continue;
                }
                catch (InvalidOperationException)
                {
                    // Process exited between enumeration and access - race condition
                    continue;
                }
                catch (Exception ex)
                {
                    EventLogger.Error($"Failed to fetch the executable path of process '{name}'", ex);
                }
            }
        }
        finally
        {
            foreach (var process in processes)
                process.Dispose();
        }

        return paths;
    }

    private static ProcessIconFileStore? CreateFileStore()
    {
        try
        {
            return new ProcessIconFileStore(
                Path.Combine(Global.GetFilePath(), "icons"),
                EncodePng,
                DecodePng,
                (message, ex) => EventLogger.Error(message, ex));
        }
        catch (Exception ex)
        {
            EventLogger.Error("Process icons will not be kept between runs", ex);
            return null;
        }
    }

    /// <summary>The oldest day the history still holds, or null when it is kept forever.</summary>
    private static DateTime? HistoryCutoffUtc() =>
        HistoryRetention.GetCutoff(DateTime.Today, SettingsManager.Current.HistoryRetentionDays)?.ToUniversalTime();

    private static byte[]? EncodePng(object icon)
    {
        if (icon is not AvaloniaBitmap bitmap)
            return null;

        using var ms = new MemoryStream();
        bitmap.Save(ms);
        return ms.ToArray();
    }

    private static object? DecodePng(byte[] bytes)
    {
        try
        {
            using var ms = new MemoryStream(bytes);
            return new AvaloniaBitmap(ms);
        }
        catch (Exception)
        {
            // Not an image: the store deletes the file.
            return null;
        }
    }

    private static AvaloniaBitmap? LoadIconFromPath(string path)
    {
        try
        {
            using Icon? icon = Icon.ExtractAssociatedIcon(path);
            if (icon == null)
                return DefaultIcon.Value;

            using var bitmap = icon.ToBitmap();
            using var ms = new MemoryStream();
            bitmap.Save(ms, ImageFormat.Png);
            ms.Position = 0;
            return new AvaloniaBitmap(ms);
        }
        catch (Exception ex)
        {
            EventLogger.Error($"Failed to fetch icon from '{path}'", ex);
            return DefaultIcon.Value;
        }
    }

    private static AvaloniaBitmap? CreateDefaultIcon()
    {
        try
        {
            using var icon = (Icon)SystemIcons.Application.Clone();
            using var bitmap = icon.ToBitmap();
            using var ms = new MemoryStream();
            bitmap.Save(ms, ImageFormat.Png);
            ms.Position = 0;
            return new AvaloniaBitmap(ms);
        }
        catch (Exception ex)
        {
            EventLogger.Error("Failed to create default process icon", ex);
            return null;
        }
    }
}
