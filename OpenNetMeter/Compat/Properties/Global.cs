using System;
using System.IO;

namespace OpenNetMeter.Properties;

internal class Global
{
    public const string AppName = "OpenNetMeter";

    /// <summary>
    /// When set, settings and the usage database live in this folder instead of the per-user app folder. Only the
    /// screenshot tool (tools/OpenNetMeter.Screenshots) sets it, before anything reads a setting, so that it never
    /// touches the user's real data. The app never sets it.
    /// </summary>
    internal static string? DataDirectoryOverride { get; set; }

    public static string GetFilePath()
    {
        var path = DataDirectoryOverride;
        if (path == null)
        {
            path = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            path = Path.Combine(path, AppName);
        }

        Directory.CreateDirectory(path);
        return path;
    }
}
