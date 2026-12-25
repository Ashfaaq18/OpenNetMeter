using System;

namespace OpenNetMeter.Utilities;

/// <summary>
/// The clocks the view models, the speed chart and the reports read. They exist so the screenshot tool
/// (tools/OpenNetMeter.Screenshots) can pin the date and step time by hand, which makes its images the same on
/// every run. The app never sets the overrides.
/// </summary>
internal static class AppClock
{
    /// <summary>When set, replaces the system date and time. Only the screenshot tool sets it.</summary>
    internal static Func<DateTime>? NowOverride { get; set; }

    /// <summary>When set, replaces <see cref="Environment.TickCount64"/>. Only the screenshot tool sets it.</summary>
    internal static Func<long>? TickCountOverride { get; set; }

    public static DateTime Now => NowOverride?.Invoke() ?? DateTime.Now;

    public static DateTime Today => Now.Date;

    /// <summary>Milliseconds on a clock that only moves forward, for measuring intervals.</summary>
    public static long TickCount64 => TickCountOverride?.Invoke() ?? Environment.TickCount64;
}
