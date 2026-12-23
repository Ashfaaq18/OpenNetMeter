using System;

namespace OpenNetMeter.ViewModels;

internal static class ByteSizeFormatter
{
    private static readonly string[] Suffixes = { "B", "KB", "MB", "GB", "TB" };

    public static string FormatBytes(long value) => FormatBytes(value, decimalUnits: false, largestUnit: "TB");

    /// <param name="value">The size in bytes.</param>
    /// <param name="decimalUnits">Units of 1,000 instead of the app's usual 1,024.</param>
    /// <param name="largestUnit">The suffix to stop at, e.g. "GB" for "1200 GB" rather than "1.17 TB".</param>
    public static string FormatBytes(long value, bool decimalUnits, string largestUnit)
    {
        var unitSize = decimalUnits ? 1000 : 1024;
        var lastUnit = Array.IndexOf(Suffixes, largestUnit);
        var current = (double)value;
        var unit = 0;

        while (current >= unitSize && unit < lastUnit)
        {
            current /= unitSize;
            unit++;
        }

        return $"{current:0.##} {Suffixes[unit]}";
    }
}
