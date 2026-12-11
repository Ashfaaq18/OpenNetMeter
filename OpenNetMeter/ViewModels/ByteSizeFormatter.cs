namespace OpenNetMeter.ViewModels;

internal static class ByteSizeFormatter
{
    private static readonly string[] Suffixes = { "B", "KB", "MB", "GB", "TB" };

    public static string FormatBytes(long value)
    {
        var current = (double)value;
        var unit = 0;

        while (current >= 1024 && unit < Suffixes.Length - 1)
        {
            current /= 1024;
            unit++;
        }

        return $"{current:0.##} {Suffixes[unit]}";
    }
}

