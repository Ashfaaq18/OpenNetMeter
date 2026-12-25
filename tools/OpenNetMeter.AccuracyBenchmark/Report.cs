using System.Globalization;
using System.Text;

namespace OpenNetMeter.AccuracyBenchmark;

/// <summary>Turns a run's numbers into Markdown tables. The tables carry no interpretation.</summary>
internal static class Report
{
    public static string Build(RunResult run)
    {
        var sb = new StringBuilder();
        var loaded = run.Scenarios.Where(s => s.Loads.Count > 0).ToList();

        sb.AppendLine("# OpenNetMeter accuracy benchmark: numbers");
        sb.AppendLine();
        sb.AppendLine($"- Run: {run.StartedAt:yyyy-MM-dd HH:mm} to {run.FinishedAt:HH:mm} (local time), OpenNetMeter {run.AppVersion} capture pipeline");
        sb.AppendLine($"- System: {run.Os}; adapter: {run.Adapter}");
        sb.AppendLine($"- Addresses: {run.TrackedAddresses}");
        sb.AppendLine($"- Bulk transfer size: {N(run.BulkBytes)} bytes; windows aligned to {run.AlignSeconds} s");
        foreach (var note in run.Notes)
            sb.AppendLine($"- {note}");
        sb.AppendLine();
        sb.AppendLine("All figures are bytes. \"Kernel trace\" is an independent ETW session over the same TCP/UDP events the app uses.");
        sb.AppendLine();

        foreach (bool received in new[] { true, false })
        {
            string direction = received ? "received (download)" : "sent (upload)";
            sb.AppendLine($"## Benchmark traffic only: {direction}");
            sb.AppendLine();
            sb.AppendLine("The traffic the benchmark generated, by its own process. \"Counted by the sender\" is the TCP/UDP payload the load generator moved, exact where marked. \"ONM\" is the app's row for the benchmark's programs.");
            sb.AppendLine();
            var table = new Table("Window", "Counted by the sender", "Exact", "Kernel trace", "Kernel, kept by the app's filter", "ONM", "ONM database", "ONM vs sender", "ONM vs kernel kept", "Windows (per app)", "Windows vs sender");
            foreach (var s in loaded)
            {
                long sender = Pick(s.AppTransport, received);
                long kernel = Pick(s.KernelBench, received);
                long kept = Pick(s.KernelBenchKept, received);
                long onm = Pick(s.OnmBench, received);
                long db = Pick(s.OnmDbBench, received);
                long? windows = WindowsBench(s, received);
                bool hasSender = s.Loads.Any(l => l.TcpSent + l.TcpReceived + l.UdpSent + l.UdpReceived > 0 && !l.LoopbackOnly);
                table.Add(
                    s.Name,
                    hasSender ? N(sender) : "n/a",
                    hasSender ? (s.AppTransportExact ? "yes" : "no") : "",
                    N(kernel),
                    N(kept),
                    N(onm),
                    N(db),
                    hasSender ? Pct(onm, sender) : "",
                    Pct(onm, kept),
                    windows.HasValue ? N(windows.Value) : "n/a",
                    hasSender && windows.HasValue ? Pct(windows.Value, sender) : "");
            }

            sb.Append(table.Render());
            sb.AppendLine();
        }

        foreach (bool received in new[] { true, false })
        {
            string direction = received ? "received" : "sent";
            sb.AppendLine($"## Whole machine: {direction}");
            sb.AppendLine();
            sb.AppendLine("Everything on the monitored adapter during each window, benchmark and background together. \"Adapter\" is the interface byte counter. \"Windows (connection)\" comes from Windows' per-minute series, moved back by the minute it runs late. The meters do not read at the same instant, so a second or two of background traffic can land in a neighbouring window; the Total row is free of that.");
            sb.AppendLine();
            var table = new Table("Window", "Setting", "ONM (all processes)", "Kernel, kept by the app's filter", "Kernel, all non-loopback", "Adapter counter", "Windows (connection)", "Windows (sum of apps)", "ONM vs adapter", "Windows apps vs adapter", "ONM vs Windows apps");
            var totals = new long[6];
            foreach (var s in run.Scenarios)
            {
                long onm = Pick(s.OnmTotal, received);
                long kept = Pick(s.KernelAllKept, received);
                long all = Pick(s.KernelAll, received);
                long nic = received ? s.Nic.BytesReceived : s.Nic.BytesSent;
                long? connection = s.WindowsConnection == null ? null : Pick(s.WindowsConnection, received);
                long? apps = s.Windows == null || s.Windows.Error != null ? null : received ? s.Windows.AttributedReceived : s.Windows.AttributedSent;
                totals[0] += onm;
                totals[1] += kept;
                totals[2] += all;
                totals[3] += nic;
                totals[4] += connection ?? 0;
                totals[5] += apps ?? 0;
                table.Add(s.Name, Setting(s.NetworkType), N(onm), N(kept), N(all), N(nic),
                    connection.HasValue ? N(connection.Value) : "n/a", apps.HasValue ? N(apps.Value) : "n/a",
                    Pct(onm, nic), apps.HasValue ? Pct(apps.Value, nic) : "", apps.HasValue ? Pct(onm, apps.Value) : "");
            }

            table.Add("**Total**", "", N(totals[0]), N(totals[1]), N(totals[2]), N(totals[3]), N(totals[4]), N(totals[5]),
                Pct(totals[0], totals[3]), Pct(totals[5], totals[3]), Pct(totals[0], totals[5]));
            sb.Append(table.Render());
            sb.AppendLine();
        }

        if (run.Scenarios.Any(s => s.Stack.TcpSegmentsReceived + s.Stack.TcpSegmentsSent + s.Stack.UdpDatagramsReceived + s.Stack.UdpDatagramsSent > 0))
        {
            sb.AppendLine("## Network stack counters");
            sb.AppendLine();
            sb.AppendLine("TCP segments and UDP datagrams the Windows network stack handled in each window (whole machine, loopback included), with the benchmark's payload next to them.");
            sb.AppendLine();
            var table = new Table("Window", "TCP segments received", "TCP segments sent", "of which sent again", "UDP datagrams received", "UDP datagrams sent", "Adapter packets in", "Adapter packets out", "Benchmark payload received", "Benchmark payload sent");
            foreach (var s in run.Scenarios)
            {
                table.Add(s.Name, N(s.Stack.TcpSegmentsReceived), N(s.Stack.TcpSegmentsSent), N(s.Stack.TcpSegmentsResent), N(s.Stack.UdpDatagramsReceived), N(s.Stack.UdpDatagramsSent),
                    N(s.Nic.UnicastPacketsReceived + s.Nic.NonUnicastPacketsReceived), N(s.Nic.UnicastPacketsSent + s.Nic.NonUnicastPacketsSent),
                    N(s.KernelBench.Received), N(s.KernelBench.Sent));
            }

            sb.Append(table.Render());
            sb.AppendLine();
        }

        sb.AppendLine("## Windows' own entries");
        sb.AppendLine();
        sb.AppendLine("What Windows attributes to its \"System\" entry and to its entry without a name, next to the benchmark's programs.");
        sb.AppendLine();
        {
            var table = new Table("Window", "Benchmark programs: received", "sent", "System: received", "sent", "No name: received", "sent", "All other apps: received", "sent");
            foreach (var s in run.Scenarios)
            {
                // The later answer when Windows was asked twice and still had one: a run made before these entries
                // were kept apart only has them there. (Asked too late, Windows answers with nothing.)
                var windows = s.WindowsRequery is { Error: null } again && again.AttributedReceived + again.AttributedSent > 0 ? again : s.Windows;
                if (windows == null || windows.Error != null)
                    continue;
                (long R, long S) Of(Func<WindowsAppUsage, bool> pick) => (windows.Apps.Where(pick).Sum(a => a.Received), windows.Apps.Where(pick).Sum(a => a.Sent));
                var bench = Of(IsBenchApp);
                var system = Of(a => a.App == WindowsUsage.SystemApp);
                var unnamed = Of(a => a.App == WindowsUsage.UnnamedApp);
                var other = Of(a => a.App == WindowsUsage.OtherApps);
                table.Add(s.Name, N(bench.R), N(bench.S), N(system.R), N(system.S), N(unnamed.R), N(unnamed.S), N(other.R), N(other.S));
            }

            sb.Append(table.Render());
            sb.AppendLine();
        }

        sb.AppendLine("## Kernel trace by category, whole run");
        sb.AppendLine();
        sb.AppendLine("How the app's filter sorts every TCP/UDP event: \"counted\" is kept with the setting on Both (the suffix is the half the Private or Public setting keeps), \"skipped\" is dropped, with the reason.");
        sb.AppendLine();
        {
            var table = new Table("Category", "Protocol", "IP", "Received", "Sent", "Receive events", "Send events");
            var groups = run.Scenarios.SelectMany(s => s.KernelAllRows)
                .GroupBy(r => (r.Category, r.Protocol, r.IpVersion))
                .OrderBy(g => g.Key.Category).ThenBy(g => g.Key.Protocol).ThenBy(g => g.Key.IpVersion);
            foreach (var g in groups)
                table.Add(g.Key.Category, g.Key.Protocol, "IPv" + g.Key.IpVersion, N(g.Sum(r => r.Received)), N(g.Sum(r => r.Sent)), N(g.Sum(r => r.ReceiveEvents)), N(g.Sum(r => r.SendEvents)));
            sb.Append(table.Render());
            sb.AppendLine();
        }

        sb.AppendLine("## Benchmark traffic by category, per window");
        sb.AppendLine();
        {
            var table = new Table("Window", "Category", "Protocol", "IP", "Received", "Sent", "Receive events", "Send events");
            foreach (var s in loaded)
            {
                foreach (var r in s.KernelBenchRows)
                    table.Add(s.Name, r.Category, r.Protocol, "IPv" + r.IpVersion, N(r.Received), N(r.Sent), N(r.ReceiveEvents), N(r.SendEvents));
            }

            sb.Append(table.Render());
            sb.AppendLine();
        }

        sb.AppendLine("## Process names");
        sb.AppendLine();
        sb.AppendLine("The name the kernel trace resolved for the benchmark's process ids (an empty name becomes \"System\" in the app), next to the app's own \"System\" row for the window.");
        sb.AppendLine();
        {
            var table = new Table("Window", "Name resolved", "Received", "Sent", "ONM \"System\" row received", "ONM \"System\" row sent");
            foreach (var s in loaded)
            {
                foreach (var (name, counter) in s.KernelBenchNames.OrderBy(e => e.Key))
                    table.Add(s.Name, name.Length == 0 ? "(not resolved)" : name, N(counter.Received), N(counter.Sent), N(s.OnmSystemRow.Received), N(s.OnmSystemRow.Sent));
            }

            sb.Append(table.Render());
            sb.AppendLine();
        }

        sb.AppendLine("## Loads");
        sb.AppendLine();
        {
            var table = new Table("Window", "Load", "OK", "Seconds", "Body down", "Body up", "TCP received", "TCP sent", "UDP received", "UDP sent", "ICMP received", "ICMP sent", "Notes");
            foreach (var s in loaded)
            {
                foreach (var l in s.Loads)
                    table.Add(s.Name, l.Label, l.Ok ? "yes" : "NO", l.Seconds.ToString("F1", CultureInfo.InvariantCulture), N(l.BodyDown), N(l.BodyUp), N(l.TcpReceived), N(l.TcpSent), N(l.UdpReceived), N(l.UdpSent), N(l.IcmpReceived), N(l.IcmpSent), (l.Notes + " " + l.Error).Trim());
            }

            sb.Append(table.Render());
            sb.AppendLine();
        }

        sb.AppendLine("## Checks");
        sb.AppendLine();
        sb.AppendLine($"- After capture stopped, handed to the UI: {N(run.FinalUiTotal.Received)} received, {N(run.FinalUiTotal.Sent)} sent; in the database: {N(run.FinalDbTotal.Received)} received, {N(run.FinalDbTotal.Sent)} sent ({(run.FinalUiTotal.Received == run.FinalDbTotal.Received && run.FinalUiTotal.Sent == run.FinalDbTotal.Sent ? "identical" : "DIFFERENT")}).");
        sb.AppendLine($"- One-second batches raised: {N(run.Batches)}. ETW events lost: {run.EventsLostApp} in the app's session, {run.EventsLostRaw} in the trace's.");
        if (run.Scenarios.Any(s => s.Stack.TcpSegmentsSent > 0))
            sb.AppendLine($"- TCP segments the network stack sent during the run: {N(run.Scenarios.Sum(s => s.Stack.TcpSegmentsSent))}, of which sent again: {N(run.Scenarios.Sum(s => s.Stack.TcpSegmentsResent))}.");
        long packetsIn = run.Scenarios.Sum(s => s.Nic.UnicastPacketsReceived + s.Nic.NonUnicastPacketsReceived);
        long packetsOut = run.Scenarios.Sum(s => s.Nic.UnicastPacketsSent + s.Nic.NonUnicastPacketsSent);
        sb.AppendLine($"- Adapter packets: {N(packetsIn)} in, {N(packetsOut)} out.");
        sb.AppendLine();

        if (run.Scenarios.Any(s => s.WindowsRequery != null))
        {
            sb.AppendLine("## Windows' figures, asked again later");
            sb.AppendLine();
            var table = new Table("Window", "First: received", "First: sent", "Asked at", "Later: received", "Later: sent", "Asked at");
            foreach (var s in run.Scenarios)
            {
                if (s.Windows == null || s.WindowsRequery == null)
                    continue;
                table.Add(s.Name, N(s.Windows.Received), N(s.Windows.Sent), s.Windows.QueriedAt.ToString("HH:mm:ss"), N(s.WindowsRequery.Received), N(s.WindowsRequery.Sent), s.WindowsRequery.QueriedAt.ToString("HH:mm:ss"));
            }

            sb.Append(table.Render());
            sb.AppendLine();
        }

        if (run.WindowsPerMinute.Count > 0 && run.Scenarios.Count > 0)
        {
            sb.AppendLine("## Windows' connection usage per minute");
            sb.AppendLine();
            sb.AppendLine("As Windows returns it, next to what the adapter counted during the same minute. Windows' entries run one minute late.");
            sb.AppendLine();
            var table = new Table("Minute starting", "Windows: received", "Windows: sent", "Adapter: received", "Adapter: sent", "Window");
            var start = run.Scenarios[0].Start;
            for (int i = 0; i < run.WindowsPerMinute.Count; i++)
            {
                var minute = start.AddMinutes(i);
                var window = run.Scenarios.FirstOrDefault(s => s.Start == minute && s.End == minute.AddMinutes(1));
                table.Add(minute.ToString("HH:mm:ss"), N(run.WindowsPerMinute[i].Received), N(run.WindowsPerMinute[i].Sent),
                    window == null ? "" : N(window.Nic.BytesReceived), window == null ? "" : N(window.Nic.BytesSent), window?.Name ?? "");
            }

            sb.Append(table.Render());
            sb.AppendLine();
        }

        return sb.ToString();
    }

    private static long Pick(Counter counter, bool received) => received ? counter.Received : counter.Sent;

    private static long? WindowsBench(ScenarioResult s, bool received)
    {
        if (s.Windows == null || s.Windows.Error != null)
            return null;
        return s.Windows.Apps.Where(IsBenchApp).Sum(a => received ? a.Received : a.Sent);
    }

    private static bool IsBenchApp(WindowsAppUsage app) =>
        Runner.BenchExeNames.Contains(app.App, StringComparer.OrdinalIgnoreCase);

    private static string Setting(int networkType) => networkType switch
    {
        0 => "Private",
        1 => "Public",
        _ => "Both",
    };

    private static string N(long value) => value.ToString("N0", CultureInfo.InvariantCulture);

    private static string Pct(long value, long reference)
    {
        if (reference == 0)
            return value == 0 ? "=" : "n/a";
        double percent = (value - reference) * 100.0 / reference;
        return percent.ToString("+0.00;-0.00;0.00", CultureInfo.InvariantCulture) + "%";
    }

    private sealed class Table(params string[] headers)
    {
        private readonly List<string[]> rows = new();

        public void Add(params string[] cells) => rows.Add(cells);

        public string Render()
        {
            var sb = new StringBuilder();
            sb.AppendLine("| " + string.Join(" | ", headers) + " |");
            sb.AppendLine("|" + string.Join("|", headers.Select((_, i) => i == 0 ? "---" : "---:")) + "|");
            foreach (var row in rows)
                sb.AppendLine("| " + string.Join(" | ", row) + " |");
            return sb.ToString();
        }
    }
}
