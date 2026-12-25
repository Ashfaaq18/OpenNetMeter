using Microsoft.Data.Sqlite;
using OpenNetMeter.Models;
using OpenNetMeter.PlatformAbstractions;

namespace OpenNetMeter.Screenshots;

/// <summary>
/// The made-up PC every screenshot shows: which apps use the network, sixty days of history for them, and a minute
/// of live traffic. Everything comes from fixed seeds, so every run produces the same numbers.
/// To change what the screenshots show (another app, heavier usage), edit <see cref="Apps"/>.
/// </summary>
internal static class DemoData
{
    public const string WifiAdapter = "Wi-Fi(Maple-5G)";
    public const string EthernetAdapter = "Ethernet";

    /// <summary>Seconds of live traffic a scene plays unless it says otherwise.</summary>
    public const int DefaultTicks = 50;

    /// <summary>
    /// The fewest seconds a scene may play: the session's earlier traffic arrives as one lump first, and it has to
    /// scroll out of the speed chart (which keeps 37 samples) before the capture.
    /// </summary>
    public const int MinTicks = 40;

    /// <summary>Days of history in the database; the app's default retention.</summary>
    public const int HistoryDays = 60;

    private const long Kb = 1024;
    private const long Mb = 1024 * 1024;

    /// <param name="Name">The process name, as the app lists it.</param>
    /// <param name="DailyMb">Download on a typical day it is used, in MB.</param>
    /// <param name="UploadRatio">Upload as a share of download.</param>
    /// <param name="DayChance">The chance it is used at all on a given day.</param>
    /// <param name="System">A Windows component: it gets the generic icon.</param>
    internal sealed record DemoApp(string Name, double DailyMb, double UploadRatio, double DayChance, bool System = false);

    public static readonly IReadOnlyList<DemoApp> Apps =
    [
        new("chrome", 1650, 0.06, 1.00),
        new("Steam", 5200, 0.01, 0.22),
        new("Spotify", 210, 0.02, 0.85),
        new("Discord", 140, 0.28, 0.80),
        new("ms-teams", 360, 0.62, 0.60),
        new("Code", 85, 0.16, 0.70),
        new("OneDrive", 190, 1.45, 0.75),
        new("firefox", 380, 0.07, 0.45),
        new("Zoom", 420, 0.85, 0.20),
        new("msedge", 240, 0.08, 0.55),
        new("slack", 65, 0.22, 0.65),
        new("OUTLOOK", 55, 0.30, 0.70),
        new("Dropbox", 75, 0.95, 0.40),
        new("WhatsApp", 32, 0.45, 0.60),
        new("EpicGamesLauncher", 3800, 0.01, 0.06),
        new("git", 28, 0.35, 0.35),
        new("node", 18, 0.20, 0.30),
        new("svchost", 110, 0.22, 1.00, System: true),
        new("System", 36, 0.55, 1.00, System: true),
        new("MsMpEng", 30, 0.12, 0.90, System: true),
        new("SearchHost", 7, 0.30, 0.80, System: true),
        new("explorer", 4, 0.40, 0.50, System: true)
    ];

    public static bool IsSystemProcess(string name) =>
        Apps.FirstOrDefault(a => string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase))?.System ?? true;

    /// <summary>The adapters Settings offers to pin.</summary>
    public static readonly IReadOnlyList<NetworkAdapterOption> Adapters =
    [
        new("{7C1B2A54-0000-4000-8000-000000000001}", WifiAdapter),
        new("{7C1B2A54-0000-4000-8000-000000000002}", EthernetAdapter)
    ];

    /// <summary>
    /// Writes the usage database: <see cref="HistoryDays"/> days up to <paramref name="today"/> for the Wi-Fi network
    /// and a handful of days for Ethernet. Returns what it wrote per network, for the run's log.
    /// </summary>
    public static IReadOnlyList<string> SeedDatabase(string path, DateTime today)
    {
        File.Delete(path);

        var summary = new List<string>();
        using (var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path }.ToString()))
        {
            connection.Open();
            ApplicationDB.CreateSchema(connection);

            using var transaction = connection.BeginTransaction();
            var writer = new UsageWriter(connection, transaction);
            var random = new Random(20261210);

            long wifiTotal = 0;
            long wifiMonth = 0;
            for (var daysAgo = HistoryDays - 1; daysAgo >= 0; daysAgo--)
            {
                var day = today.AddDays(-daysAgo);
                // Today is only part of a day so far.
                var dayFactor = WeekdayFactor(day.DayOfWeek) * (0.75 + random.NextDouble() * 0.5) * (daysAgo == 0 ? 0.55 : 1);
                foreach (var app in Apps)
                {
                    var used = random.NextDouble() < app.DayChance;
                    var amount = 0.35 + random.NextDouble() * 1.3;
                    var upload = app.UploadRatio * (0.7 + random.NextDouble() * 0.6);
                    if (!used)
                        continue;

                    var received = (long)(app.DailyMb * Mb * dayFactor * amount);
                    var sent = (long)(received * upload);
                    writer.Add(WifiAdapter, app.Name, day, received, sent);
                    wifiTotal += received + sent;
                    if (day.Year == today.Year && day.Month == today.Month)
                        wifiMonth += received + sent;
                }
            }

            // A docked desk now and then: a few days on the wired network.
            long ethernetTotal = 0;
            foreach (var daysAgo in new[] { 3, 4, 11, 17, 18, 24, 31, 38, 45 })
            {
                var day = today.AddDays(-daysAgo);
                foreach (var app in Apps)
                {
                    var used = random.NextDouble() < app.DayChance * 0.7;
                    var amount = 0.2 + random.NextDouble() * 0.8;
                    if (!used)
                        continue;

                    var received = (long)(app.DailyMb * Mb * amount);
                    var sent = (long)(received * app.UploadRatio);
                    writer.Add(EthernetAdapter, app.Name, day, received, sent);
                    ethernetTotal += received + sent;
                }
            }

            transaction.Commit();
            summary.Add($"{WifiAdapter}: {wifiTotal / (double)(1024 * Mb):0.0} GB over {HistoryDays} days, {wifiMonth / (double)(1024 * Mb):0.0} GB this month");
            summary.Add($"{EthernetAdapter}: {ethernetTotal / (double)(1024 * Mb):0.0} GB over 9 days");
        }

        // The app opens the file read-only from other connections; nothing of this one may stay behind.
        SqliteConnection.ClearAllPools();
        return summary;
    }

    private static double WeekdayFactor(DayOfWeek day) => day switch
    {
        DayOfWeek.Saturday => 1.45,
        DayOfWeek.Sunday => 1.3,
        DayOfWeek.Friday => 1.1,
        DayOfWeek.Wednesday => 0.8,
        _ => 0.9
    };

    /// <summary>
    /// One second of traffic. Tick 0 is everything the session moved before the minute the screenshots show, as one
    /// lump (it gives the totals their size, and has left the chart by the time of the capture); the rest is live
    /// traffic, shaped by how far each second is from the capture so the chart's last half minute always looks alike.
    /// </summary>
    public static IReadOnlyList<ProcessTraffic> GetTick(int tick, int totalTicks)
    {
        var traffic = new List<ProcessTraffic>();
        // Seeded per tick, so a scene that plays more seconds still gets the same values for the ones they share.
        var random = new Random(7919 * (totalTicks - tick) + 17);

        if (tick == 0)
        {
            var lump = new Random(4421);
            foreach (var app in Apps)
            {
                var share = 0.18 + lump.NextDouble() * 0.3;
                var used = lump.NextDouble() < Math.Min(1, app.DayChance + 0.25);
                if (!used || app.Name is "EpicGamesLauncher" or "Zoom")
                    continue;

                // The game download is what the live minute shows starting, so it has little behind it yet.
                var megabytes = app.Name == "Steam" ? 310 : app.DailyMb * share;
                var received = (long)(megabytes * Mb);
                traffic.Add(new ProcessTraffic(app.Name, received, (long)(received * app.UploadRatio)));
            }

            return traffic;
        }

        // Seconds until the capture: 0 is the last second.
        var remaining = totalTicks - tick;
        double Jitter(double low, double high) => low + random.NextDouble() * (high - low);

        void Add(string name, double receivedBytes, double sentBytes)
        {
            if (receivedBytes >= 1 || sentBytes >= 1)
                traffic.Add(new ProcessTraffic(name, (long)receivedBytes, (long)sentBytes));
        }

        // A video buffering, a game download in two pushes, and a cloud sync going up in between.
        var browserHump = Hump(remaining, 33, 25) * 2.4 * Mb;
        var gameHump = Hump(remaining, 21, 10) * 7.6 * Mb + Hump(remaining, 7, -5) * 9.2 * Mb;
        var syncHump = Hump(remaining, 17, 8) * 0.9 * Mb;

        Add("chrome", Jitter(140, 420) * Kb + browserHump, Jitter(9, 34) * Kb + browserHump * 0.02);
        Add("Steam", gameHump * Jitter(0.93, 1.05), gameHump * 0.006 + (gameHump > 0 ? Jitter(2, 9) * Kb : 0));
        Add("Spotify", remaining % 9 == 4 ? Jitter(260, 340) * Kb : Jitter(14, 30) * Kb, Jitter(0.4, 1.6) * Kb);
        Add("Discord", Jitter(3, 15) * Kb, Jitter(2, 11) * Kb);
        Add("OneDrive", Jitter(1, 6) * Kb + syncHump * 0.04, syncHump * Jitter(0.9, 1.1) + Jitter(0.5, 3) * Kb);

        if (remaining % 3 == 0)
            Add("svchost", Jitter(0.6, 9) * Kb, Jitter(0.3, 4) * Kb);
        if (remaining % 4 == 1)
            Add("Code", Jitter(0.8, 22) * Kb, Jitter(0.5, 6) * Kb);
        if (remaining % 5 == 2)
            Add("slack", Jitter(1, 12) * Kb, Jitter(0.6, 5) * Kb);
        if (remaining % 6 == 0)
            Add("ms-teams", Jitter(2, 26) * Kb, Jitter(1, 14) * Kb);
        if (remaining % 7 == 3)
            Add("System", Jitter(0.2, 3) * Kb, Jitter(0.2, 2.4) * Kb);
        if (remaining % 8 == 5)
            Add("OUTLOOK", Jitter(1, 40) * Kb, Jitter(0.5, 9) * Kb);
        if (remaining % 11 == 6)
            Add("WhatsApp", Jitter(0.5, 8) * Kb, Jitter(0.4, 5) * Kb);
        if (remaining % 13 == 2)
            Add("MsMpEng", Jitter(4, 60) * Kb, Jitter(0.8, 6) * Kb);
        if (remaining % 17 == 9)
            Add("Dropbox", Jitter(0.6, 6) * Kb, Jitter(0.6, 12) * Kb);

        return traffic;
    }

    /// <summary>
    /// A smooth bump: 0 outside <paramref name="from"/>..<paramref name="to"/> (seconds before the capture, from the
    /// earlier one to the later one) and 1 halfway between them.
    /// </summary>
    private static double Hump(int remaining, int from, int to)
    {
        if (remaining > from || remaining < to)
            return 0;

        var progress = (from - remaining) / (double)(from - to);
        var sine = Math.Sin(progress * Math.PI);
        return sine * sine;
    }

    private sealed class UsageWriter(SqliteConnection connection, SqliteTransaction transaction)
    {
        public void Add(string adapter, string process, DateTime day, long received, long sent)
        {
            Execute("INSERT OR IGNORE INTO Adapter(Name) VALUES(@A)", ("@A", adapter));
            Execute("INSERT OR IGNORE INTO Process(Name) VALUES(@P)", ("@P", process));
            Execute("INSERT OR IGNORE INTO Date(Year, Month, Day) VALUES(@Y, @M, @D)",
                ("@Y", day.Year), ("@M", day.Month), ("@D", day.Day));
            Execute(
                "INSERT INTO ProcessDate(ProcessID, DateID, AdapterID, DataReceived, DataSent) VALUES(" +
                "(SELECT ID FROM Process WHERE Name = @P), " +
                "(SELECT ID FROM Date WHERE Year = @Y AND Month = @M AND Day = @D), " +
                "(SELECT ID FROM Adapter WHERE Name = @A), @R, @S)",
                ("@P", process), ("@Y", day.Year), ("@M", day.Month), ("@D", day.Day),
                ("@A", adapter), ("@R", received), ("@S", sent));
        }

        private void Execute(string sql, params (string Name, object Value)[] parameters)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = sql;
            foreach (var (name, value) in parameters)
                command.Parameters.AddWithValue(name, value);
            command.ExecuteNonQuery();
        }
    }
}
