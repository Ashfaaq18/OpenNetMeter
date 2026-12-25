using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Data.Sqlite;

namespace OpenNetMeter.ViewModels;

/// <summary>
/// Read-only access helpers for the usage database shared by the summary cards.
/// Writes always go through ApplicationDB.
/// </summary>
internal static class UsageDatabase
{
    public static string ResolveDatabasePath()
    {
        // The screenshot tool's folder (see Global.DataDirectoryOverride); never set in the app.
        if (Properties.Global.DataDirectoryOverride is { } overridden)
            return Path.Combine(overridden, "OpenNetMeter.sqlite");

        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var appFolder = Path.Combine(localAppData, "OpenNetMeter");
        return Path.Combine(appFolder, "OpenNetMeter.sqlite");
    }

    /// <summary>
    /// Size on disk of the database including its write-ahead log, or 0 if it doesn't exist yet.
    /// </summary>
    public static long GetDatabaseSizeBytes()
    {
        long total = 0;
        string path = ResolveDatabasePath();
        foreach (var file in new[] { path, path + "-wal" })
        {
            try
            {
                var info = new FileInfo(file);
                if (info.Exists)
                    total += info.Length;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Size is informational only.
            }
        }

        return total;
    }

    public static SqliteConnection OpenReadOnlyConnection(string path)
    {
        var csb = new SqliteConnectionStringBuilder
        {
            DataSource = path,
            Mode = SqliteOpenMode.ReadOnly
        };
        return new SqliteConnection(csb.ToString());
    }

    /// <summary>The names of every network with recorded usage, sorted; empty when there is no database yet.</summary>
    public static List<string> ReadProfiles(string dbPath)
    {
        var profiles = new List<string>();
        if (!File.Exists(dbPath))
            return profiles;

        using var connection = OpenReadOnlyConnection(dbPath);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Name FROM Adapter ORDER BY Name";
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            if (!reader.IsDBNull(0))
                profiles.Add(reader.GetString(0));
        }

        return profiles;
    }

    public static int ToDateInt(DateTime date)
    {
        return (date.Year * 10000) + (date.Month * 100) + date.Day;
    }
}
