using System;

namespace OpenNetMeter.ViewModels;

/// <summary>The "Find process" box's rule, shared by every process list: a name matches when it contains the text.</summary>
internal static class ProcessSearch
{
    /// <summary>What a box's text searches for: the text without the spaces around it. Empty means "show everything".</summary>
    public static string ToQuery(string? text) => text?.Trim() ?? string.Empty;

    /// <summary>Whether a process is shown for <paramref name="query"/> (from <see cref="ToQuery"/>). Case is ignored.</summary>
    public static bool Matches(string processName, string query) =>
        query.Length == 0 || processName.Contains(query, StringComparison.OrdinalIgnoreCase);
}
