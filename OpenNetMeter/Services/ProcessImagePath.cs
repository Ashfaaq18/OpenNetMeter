using System;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace OpenNetMeter.Services;

/// <summary>
/// The full path of a running process's executable, asked for with the least access Windows offers
/// (PROCESS_QUERY_LIMITED_INFORMATION). Process.MainModule reads the other process's memory instead, and Windows
/// refuses that for protected processes even to an administrator: antivirus services, lsass, some svchost
/// instances. Their rows then got the placeholder icon. This query works for them, and is cheaper.
/// </summary>
[SupportedOSPlatform("windows")]
internal static class ProcessImagePath
{
    private const uint ProcessQueryLimitedInformation = 0x1000;

    // The longest path Windows hands out, in characters.
    private const int LongPathCapacity = 32768;

    /// <summary>The executable's path, or null when the process is gone, has no file (System, Idle) or refuses.</summary>
    public static string? TryGet(int processId)
    {
        if (processId <= 0)
            return null;

        IntPtr handle = OpenProcess(ProcessQueryLimitedInformation, false, processId);
        if (handle == IntPtr.Zero)
            return null;

        try
        {
            return Query(handle, 1024) ?? Query(handle, LongPathCapacity);
        }
        finally
        {
            CloseHandle(handle);
        }
    }

    private static string? Query(IntPtr handle, int capacity)
    {
        var buffer = new char[capacity];
        uint length = (uint)capacity;
        return QueryFullProcessImageNameW(handle, 0, buffer, ref length) && length > 0
            ? new string(buffer, 0, (int)length)
            : null;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr OpenProcess(uint desiredAccess, [MarshalAs(UnmanagedType.Bool)] bool inheritHandle, int processId);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool QueryFullProcessImageNameW(IntPtr process, uint flags, [Out] char[] exeName, ref uint size);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(IntPtr handle);
}
