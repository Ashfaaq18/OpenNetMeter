using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text.Json;
using OpenNetMeter.Models;
using OpenNetMeter.Properties;

namespace OpenNetMeter.AccuracyBenchmark;

public sealed class RawRow
{
    public string Protocol { get; set; } = "";
    public int IpVersion { get; set; }
    public string Category { get; set; } = "";
    public long Received { get; set; }
    public long Sent { get; set; }
    public long ReceiveEvents { get; set; }
    public long SendEvents { get; set; }
}

public sealed class ScenarioResult
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";

    /// <summary>The app's "Monitor these networks" setting during the window: 0 private, 1 public, 2 both.</summary>
    public int NetworkType { get; set; } = 2;
    public DateTimeOffset Start { get; set; }
    public DateTimeOffset End { get; set; }
    public List<LoadResult> Loads { get; set; } = new();
    public List<int> BenchPids { get; set; } = new();

    // ---- the benchmark's own traffic

    /// <summary>TCP + UDP payload the load generator moved off the machine, by its own count.</summary>
    public Counter AppTransport { get; set; } = new();
    public bool AppTransportExact { get; set; }
    public Counter AppBody { get; set; } = new();

    /// <summary>Kernel trace, the benchmark's process ids: everything not on loopback.</summary>
    public Counter KernelBench { get; set; } = new();

    /// <summary>Kernel trace, the benchmark's process ids: what the app's filter keeps with this window's setting.</summary>
    public Counter KernelBenchKept { get; set; } = new();
    public List<RawRow> KernelBenchRows { get; set; } = new();

    /// <summary>The process names the trace resolved for the benchmark's process ids ("" = not resolved).</summary>
    public Dictionary<string, Counter> KernelBenchNames { get; set; } = new();

    /// <summary>The app, rows named after the benchmark's programs: as handed to the UI, and as written to the database.</summary>
    public Counter OnmBench { get; set; } = new();
    public Counter OnmDbBench { get; set; } = new();

    // ---- the whole machine

    public Counter OnmTotal { get; set; } = new();
    public Counter OnmDbTotal { get; set; } = new();
    public Counter OnmSystemRow { get; set; } = new();
    public Counter KernelAll { get; set; } = new();
    public Counter KernelAllKept { get; set; } = new();
    public List<RawRow> KernelAllRows { get; set; } = new();
    public NicCounters Nic { get; set; } = new();
    public StackCounters Stack { get; set; } = new();
    public WindowsUsageResult? Windows { get; set; }

    /// <summary>
    /// The connection's usage for the window, from Windows' per-minute series. That series reports each minute's
    /// traffic one minute late, so the minutes taken are the ones starting one minute after the window's own.
    /// Null when the window is not made of whole minutes, or when Windows no longer had the series.
    /// </summary>
    public Counter? WindowsConnection { get; set; }
    public WindowsUsageResult? WindowsRequery { get; set; }
}

public sealed class RunResult
{
    public string Tool { get; set; } = "OpenNetMeter.AccuracyBenchmark";
    public string AppVersion { get; set; } = "";
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset FinishedAt { get; set; }
    public string Os { get; set; } = "";
    public string Adapter { get; set; } = "";
    public string TrackedAddresses { get; set; } = "";
    public long BulkBytes { get; set; }
    public int AlignSeconds { get; set; }
    public List<string> Notes { get; set; } = new();
    public List<ScenarioResult> Scenarios { get; set; } = new();

    /// <summary>After capture stopped: everything handed to the UI, and everything in the database. They must match.</summary>
    public Counter FinalUiTotal { get; set; } = new();
    public Counter FinalDbTotal { get; set; } = new();
    public long Batches { get; set; }
    public int EventsLostApp { get; set; }
    public int EventsLostRaw { get; set; }

    /// <summary>Windows' usage for the connection, minute by minute from the first window's start.</summary>
    public List<Counter> WindowsPerMinute { get; set; } = new();
    public DateTimeOffset WindowsPerMinuteStart { get; set; }
}

internal sealed class Options
{
    public string OutDir { get; set; } = Path.Combine(Environment.CurrentDirectory, "accuracy-run");
    public long BulkBytes { get; set; } = 25_000_000;
    public int Reps { get; set; } = 2;
    public int AlignSeconds { get; set; } = 60;

    /// <summary>How long after a window ends Windows is asked for its figures of that window.</summary>
    public int SettleSeconds { get; set; } = 200;
    public bool Quick { get; set; }

    /// <summary>When set, only the scenarios whose name contains one of these run (plus the idle windows).</summary>
    public List<string> Only { get; set; } = new();

    public static Options Parse(string[] args)
    {
        var o = new Options();
        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--out": o.OutDir = Path.GetFullPath(args[++i]); break;
                case "--bulk-bytes": o.BulkBytes = long.Parse(args[++i]); break;
                case "--reps": o.Reps = int.Parse(args[++i]); break;
                case "--align": o.AlignSeconds = int.Parse(args[++i]); break;
                case "--settle": o.SettleSeconds = int.Parse(args[++i]); break;
                case "--only": o.Only.AddRange(args[++i].Split(',', StringSplitOptions.RemoveEmptyEntries)); break;
                case "--quick":
                    o.Quick = true;
                    o.BulkBytes = 2_000_000;
                    o.Reps = 1;
                    o.AlignSeconds = 20;
                    o.SettleSeconds = 20;
                    break;
                case "run": break;
                default: throw new ArgumentException($"unknown option '{args[i]}'");
            }
        }

        return o;
    }
}

internal sealed class Scenario
{
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    public int NetworkType { get; init; } = 2;
    public List<LoadSpec> Loads { get; init; } = new();
    public CurlSpec? Curl { get; init; }
}

internal sealed record LoadSpec(string Label, string[] Args);

internal sealed record CurlSpec(int Count, long Bytes);

internal static class Runner
{
    /// <summary>The names the app shows for the benchmark's programs.</summary>
    public static readonly string[] BenchProcessNames = { "OpenNetMeter.AccuracyBenchmark", "curl" };

    /// <summary>The executables Windows attributes the benchmark's usage to.</summary>
    public static readonly string[] BenchExeNames = { "OpenNetMeter.AccuracyBenchmark.exe", "curl.exe" };

    public static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    private static StreamWriter? log;

    private sealed class Snapshot
    {
        public DateTimeOffset Time { get; init; }
        public Dictionary<string, Counter> Ui { get; init; } = new();
        public Dictionary<string, Counter> Db { get; init; } = new();
        public RawCapture.Totals Raw { get; init; } = new();
        public NicCounters Nic { get; init; } = new();
        public StackCounters Stack { get; init; } = new();
    }

    public static async Task<int> RunAsync(Options options)
    {
        using (var identity = WindowsIdentity.GetCurrent())
        {
            if (!new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator))
            {
                Console.Error.WriteLine("Run this from an elevated shell: an ETW kernel session needs administrator rights.");
                return 2;
            }
        }

        // The loads run as further processes of this exe, and the meters are read by its name.
        if (!string.Equals(Path.GetFileName(Environment.ProcessPath), BenchExeNames[0], StringComparison.OrdinalIgnoreCase))
        {
            Console.Error.WriteLine($"Start the benchmark through {BenchExeNames[0]} (\"dotnet run\" does that), not through \"dotnet <dll>\".");
            return 2;
        }

        Directory.CreateDirectory(options.OutDir);
        log = new StreamWriter(Path.Combine(options.OutDir, "run-log.txt"), append: false) { AutoFlush = true };

        // The app's settings and database go to a folder of this run, never to the user's real ones. Must be set
        // before anything reads a setting.
        var dataDir = Path.Combine(options.OutDir, "app-data");
        Directory.CreateDirectory(dataDir);
        Global.DataDirectoryOverride = dataDir;
        SettingsManager.Current.NetworkType = 2;
        SettingsManager.Current.NetworkAdapterId = string.Empty;
        var databasePath = ApplicationDB.GetUnifiedDBFullPath();

        var run = new RunResult
        {
            StartedAt = DateTimeOffset.Now,
            AppVersion = typeof(NetworkProcess).Assembly.GetName().Version?.ToString(3) ?? "",
            Os = RuntimeInformation.OSDescription,
            BulkBytes = options.BulkBytes,
            AlignSeconds = options.AlignSeconds,
        };

        var onm = new OnmPipeline();
        RawCapture? raw = null;
        bool stopped = false;

        try
        {
            onm.Start();
            for (int i = 0; i < 100 && !onm.IsOnline; i++)
                await Task.Delay(100);
            if (!onm.IsOnline)
                throw new InvalidOperationException("the app's pipeline found no network to monitor");

            var adapterId = onm.AdapterId;
            var adapter = NetworkInterface.GetAllNetworkInterfaces().First(a => a.Id == adapterId);
            var tracked = onm.TrackedAddresses();
            var book = new AddressBook(tracked);
            run.Adapter = $"{adapter.Description} ({adapter.NetworkInterfaceType})";
            run.TrackedAddresses = DescribeTracked(adapter, tracked);
            Log($"Monitoring {run.Adapter}; {run.TrackedAddresses}");

            raw = new RawCapture(book);
            raw.Start();

            var scenarios = BuildScenarios(options, adapter, run.Notes);
            if (options.Only.Count > 0)
            {
                scenarios = scenarios
                    .Where(s => s.Name.StartsWith("idle", StringComparison.Ordinal)
                                || options.Only.Any(o => s.Name.Contains(o, StringComparison.OrdinalIgnoreCase)))
                    .ToList();
            }
            Log($"{scenarios.Count} windows of at least {options.AlignSeconds} s each");
            foreach (var note in run.Notes)
                Log("note: " + note);

            var capture = raw;
            async Task<Snapshot> TakeAsync(DateTimeOffset time)
            {
                // The adapter's counters are read at the boundary itself. The app hands traffic over once a
                // second; its figures and the trace's are read right after that moment, so both hold the same
                // events as nearly as two separate sessions can.
                var nic = NicCounters.Read(adapterId);
                var stack = StackCounters.Read();
                await Task.WhenAny(onm.NextBatchAsync(), Task.Delay(2_000));

                // The app's tracked addresses can change (DHCP renewal, a new temporary IPv6 address); keep the
                // trace sorting packets by the same ones.
                var current = onm.TrackedAddresses();
                if (!book.SameTracked(current))
                {
                    book = new AddressBook(current);
                    capture.UseAddresses(book);
                    var note = $"{time:HH:mm:ss}: the app's tracked addresses changed; now {DescribeTracked(adapter, current)}";
                    run.Notes.Add(note);
                    Log("note: " + note);
                }

                return new Snapshot
                {
                    Time = time,
                    Ui = onm.Snapshot(),
                    Db = OnmDatabase.Read(databasePath),
                    Raw = capture.Snapshot(),
                    Nic = nic,
                    Stack = stack,
                };
            }

            // Windows keeps its minute-by-minute detail only for a while (it was gone within half an hour in the
            // runs so far), so each window is asked for once it is --settle seconds old, not when the run ends.
            async Task AskWindowsAsync(bool waitForTheRest)
            {
                foreach (var done in run.Scenarios.Where(s => s.Windows == null))
                {
                    var wait = done.End.AddSeconds(options.SettleSeconds) - DateTimeOffset.Now;
                    if (wait > TimeSpan.Zero)
                    {
                        if (!waitForTheRest)
                            break;
                        await Task.Delay(wait);
                    }

                    done.Windows = await WindowsUsage.QueryAsync(done.Start, done.End, BenchExeNames);
                    await ReadConnectionAsync(run, done);
                }
            }

            var boundary = await WaitForBoundaryAsync(options.AlignSeconds, TimeSpan.FromSeconds(5));
            var before = await TakeAsync(boundary);

            if (scenarios.Count > 0)
                SettingsManager.Current.NetworkType = scenarios[0].NetworkType;

            for (int index = 0; index < scenarios.Count; index++)
            {
                var scenario = scenarios[index];
                Log($"--- {scenario.Name}: {scenario.Description}");
                await Task.Delay(TimeSpan.FromSeconds(3));

                var loads = new List<LoadResult>();
                var pids = new List<int>();

                foreach (var spec in scenario.Loads)
                {
                    var result = await RunChildAsync(spec, pids);
                    loads.Add(result);
                    Log($"    {spec.Label}: ok={result.Ok} {result.Seconds:F1}s tcp {result.TcpReceived:N0}/{result.TcpSent:N0} udp {result.UdpReceived:N0}/{result.UdpSent:N0} body {result.BodyDown:N0}/{result.BodyUp:N0} (recv/sent) {result.Notes} {result.Error}");
                }

                if (scenario.Curl != null)
                {
                    var result = await RunCurlAsync(scenario.Curl, pids);
                    loads.Add(result);
                    Log($"    curl: ok={result.Ok} {result.Seconds:F1}s body {result.BodyDown:N0} {result.Notes} {result.Error}");
                }

                // The settle time lets the last packets reach every meter: the trace's buffers flush about once a
                // second, the app hands traffic over every second and writes its database every five.
                boundary = await WaitForBoundaryAsync(options.AlignSeconds, TimeSpan.FromSeconds(12));
                var after = await TakeAsync(boundary);

                // The next window's setting takes effect right at the boundary. Set any later, the app would sort
                // the first packets of the next window by this window's setting.
                SettingsManager.Current.NetworkType = index + 1 < scenarios.Count ? scenarios[index + 1].NetworkType : 2;

                var built = Build(scenario, before, after, loads, pids);
                run.Scenarios.Add(built);
                Log($"    window {built.Start:HH:mm:ss}-{built.End:HH:mm:ss}  app-count {built.AppTransport.Received:N0}/{built.AppTransport.Sent:N0}  kernel {built.KernelBench.Received:N0}/{built.KernelBench.Sent:N0}  ONM {built.OnmBench.Received:N0}/{built.OnmBench.Sent:N0}  ONM-all {built.OnmTotal.Received:N0}/{built.OnmTotal.Sent:N0}  NIC {built.Nic.BytesReceived:N0}/{built.Nic.BytesSent:N0}");

                before = after;
                await AskWindowsAsync(waitForTheRest: false);
                Save(run, options, partial: true);
            }

            SettingsManager.Current.NetworkType = 2;

            // Stop the app's pipeline the way closing the app does, then check that everything it handed to the UI
            // also reached its database.
            run.EventsLostApp = onm.EventsLost();
            run.EventsLostRaw = raw.Snapshot().EventsLost;
            onm.Stop();
            stopped = true;
            run.Batches = onm.Batches;
            run.FinalUiTotal = Sum(onm.Snapshot().Values);
            run.FinalDbTotal = Sum(OnmDatabase.Read(databasePath).Values);
            Log($"After stop: handed to the UI {run.FinalUiTotal.Received:N0}/{run.FinalUiTotal.Sent:N0}, in the database {run.FinalDbTotal.Received:N0}/{run.FinalDbTotal.Sent:N0}; events lost app={run.EventsLostApp} raw={run.EventsLostRaw}");

            raw.Dispose();
            raw = null;

            Log($"Waiting for Windows' data usage of the last windows to settle ({options.SettleSeconds} s after each)");
            await AskWindowsAsync(waitForTheRest: true);

            run.FinishedAt = DateTimeOffset.Now;
            Save(run, options, partial: false);
            Log("Done");

            // To the console only: the log is meant to be shared, and a path names the user.
            Console.WriteLine("Results: " + options.OutDir);
            return 0;
        }
        catch (Exception ex)
        {
            Log("FAILED: " + ex);
            Save(run, options, partial: true);
            return 1;
        }
        finally
        {
            raw?.Dispose();
            if (!stopped)
            {
                try
                {
                    onm.Stop();
                }
                catch (Exception ex)
                {
                    Log("stop failed: " + ex.Message);
                }
            }

            log?.Dispose();
            log = null;
        }
    }

    /// <summary>Queries Windows again for every window of a finished run, to see whether its figures moved.</summary>
    public static async Task<int> RequeryWindowsAsync(string resultsPath)
    {
        var run = JsonSerializer.Deserialize<RunResult>(File.ReadAllText(resultsPath), Json)
                  ?? throw new InvalidDataException("not a results file");

        foreach (var scenario in run.Scenarios)
        {
            scenario.WindowsRequery = await WindowsUsage.QueryAsync(scenario.Start, scenario.End, BenchExeNames);
            var first = scenario.Windows;
            var again = scenario.WindowsRequery;
            Console.WriteLine($"{scenario.Name,-34} apps first {first?.AttributedReceived,13:N0}/{first?.AttributedSent,13:N0}  now {again.AttributedReceived,13:N0}/{again.AttributedSent,13:N0}  {again.Error}");
        }

        // The connection's series is only read here for a run that has none. Asked late, Windows answers zero for
        // minutes it had figures for earlier, and those zeros must not replace what the run recorded.
        if (run.WindowsPerMinute.Count == 0)
            await ReadConnectionTotalsAsync(run);
        File.WriteAllText(resultsPath, JsonSerializer.Serialize(run, Json));
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(resultsPath)!, "report.md"), Report.Build(run));
        return 0;
    }

    /// <summary>
    /// Reads the connection's usage for one window, minute by minute. Windows' per-minute series runs one minute
    /// behind its per-app figures and every other meter: a transfer made during the minute that starts at 02:00
    /// shows up in the entry for 02:01. So a window gets the entries that start one minute after each of its own
    /// minutes. The entries are also kept as returned, in <see cref="RunResult.WindowsPerMinute"/>.
    /// </summary>
    private static async Task ReadConnectionAsync(RunResult run, ScenarioResult scenario)
    {
        if (scenario.Start.Second != 0 || scenario.End.Second != 0)
            return;

        var first = run.Scenarios[0].Start;
        run.WindowsPerMinuteStart = first;

        // The first window also reads its own first minute, so the series kept starts where the run does.
        var shifted = scenario.Start.AddMinutes(1);
        var from = scenario.Start == first ? first : shifted;
        var to = scenario.End.AddMinutes(1);
        var series = await WindowsUsage.PerMinuteAsync(from, to);
        if (series.Count != (int)Math.Round((to - from).TotalMinutes))
            return;

        int index = (int)Math.Round((from - first).TotalMinutes);
        while (run.WindowsPerMinute.Count < index + series.Count)
            run.WindowsPerMinute.Add(new Counter());
        for (int i = 0; i < series.Count; i++)
            run.WindowsPerMinute[index + i] = series[i];

        scenario.WindowsConnection = Sum(series.Skip((int)Math.Round((shifted - from).TotalMinutes)));
    }

    /// <summary>The same for every window of a finished run at once, from one reading of the series.</summary>
    private static async Task ReadConnectionTotalsAsync(RunResult run)
    {
        if (run.Scenarios.Count == 0)
            return;

        var first = run.Scenarios[0].Start;
        var last = run.Scenarios[^1].End;
        run.WindowsPerMinuteStart = first;
        run.WindowsPerMinute = await WindowsUsage.PerMinuteAsync(first, last.AddMinutes(2));

        foreach (var scenario in run.Scenarios)
        {
            scenario.WindowsConnection = null;
            if (scenario.Start.Second != 0 || scenario.End.Second != 0)
                continue;

            int from = (int)Math.Round((scenario.Start - first).TotalMinutes) + 1;
            int to = (int)Math.Round((scenario.End - first).TotalMinutes) + 1;
            if (to > run.WindowsPerMinute.Count)
                continue;

            scenario.WindowsConnection = Sum(run.WindowsPerMinute.Skip(from).Take(to - from));
        }
    }

    public static int RebuildReport(string resultsPath)
    {
        var run = JsonSerializer.Deserialize<RunResult>(File.ReadAllText(resultsPath), Json)
                  ?? throw new InvalidDataException("not a results file");
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(resultsPath)!, "report.md"), Report.Build(run));
        return 0;
    }

    private static void Save(RunResult run, Options options, bool partial)
    {
        var name = partial ? "results.partial.json" : "results.json";
        File.WriteAllText(Path.Combine(options.OutDir, name), JsonSerializer.Serialize(run, Json));
        if (!partial)
            File.WriteAllText(Path.Combine(options.OutDir, "report.md"), Report.Build(run));
    }

    private static void Log(string message)
    {
        var line = $"[{DateTime.Now:HH:mm:ss}] {message}";
        Console.WriteLine(line);
        log?.WriteLine(line);
    }

    // ---------------------------------------------------------------- scenarios

    private static List<Scenario> BuildScenarios(Options o, NetworkInterface adapter, List<string> notes)
    {
        const string bulkHost = "speed.cloudflare.com";

        // The speed-test host does not accept QUIC. A ranged request for a large static file on a host that does
        // gives an HTTP/3 download of an exact size. (No HTTP/3 upload: no public sink for one was found.)
        const string h3File = "https://dl.google.com/linux/direct/google-chrome-stable_current_amd64.deb";
        string down = $"path=/__down?bytes={o.BulkBytes}";
        long small = Math.Max(1_000_000, o.BulkBytes / 5);
        int scale = o.Quick ? 10 : 1;

        var properties = adapter.GetIPProperties();
        var gatewayV4 = properties.GatewayAddresses.Select(g => g.Address).FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork);
        var gatewayV6 = properties.GatewayAddresses.Select(g => g.Address).FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetworkV6 && a.IsIPv6LinkLocal);
        var dnsV4 = properties.DnsAddresses.FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork && AddressBook.IsPrivateIp(a));

        bool routerDns = dnsV4 != null && ProbeDns(dnsV4);
        bool routerHttp = gatewayV4 != null && ProbeTcp(gatewayV4, 80);
        bool routerDnsV6 = gatewayV6 != null && ProbeDns(gatewayV6);
        bool publicV6 = ProbePublicV6();

        notes.Add($"Private (LAN) DNS server answering: {routerDns}; router serving HTTP on port 80: {routerHttp}; "
                  + $"router answering DNS on its IPv6 link-local address: {routerDnsV6}; public IPv6 reachable: {publicV6}");
        if (!publicV6)
            notes.Add("This network has no working public IPv6, so traffic to the internet over IPv6 could not be measured.");

        var list = new List<Scenario>
        {
            new() { Name = "idle-start", Description = "No generated traffic; whatever the machine does on its own" },
        };

        for (int rep = 1; rep <= o.Reps; rep++)
        {
            list.Add(new Scenario
            {
                Name = $"tcp-http-download-{rep}",
                Description = $"Plain HTTP download of {o.BulkBytes:N0} bytes over IPv4",
                Loads = { new LoadSpec("http-down", new[] { "http", $"host={bulkHost}", down, "tls=0" }) },
            });
            list.Add(new Scenario
            {
                Name = $"tcp-https-download-{rep}",
                Description = $"HTTPS download of {o.BulkBytes:N0} bytes over IPv4",
                Loads = { new LoadSpec("https-down", new[] { "http", $"host={bulkHost}", down, "tls=1" }) },
            });
            list.Add(new Scenario
            {
                Name = $"tcp-http-upload-{rep}",
                Description = $"Plain HTTP upload of {o.BulkBytes:N0} bytes over IPv4",
                Loads = { new LoadSpec("http-up", new[] { "http", $"host={bulkHost}", "path=/__up", "tls=0", "method=POST", $"bytes={o.BulkBytes}" }) },
            });
            list.Add(new Scenario
            {
                Name = $"tcp-https-upload-{rep}",
                Description = $"HTTPS upload of {o.BulkBytes:N0} bytes over IPv4",
                Loads = { new LoadSpec("https-up", new[] { "http", $"host={bulkHost}", "path=/__up", "tls=1", "method=POST", $"bytes={o.BulkBytes}" }) },
            });
            list.Add(new Scenario
            {
                Name = $"udp-http3-download-{rep}",
                Description = $"HTTP/3 (QUIC over UDP) download of {o.BulkBytes:N0} bytes",
                Loads = { new LoadSpec("h3-down", new[] { "h3", $"url={h3File}", $"range={o.BulkBytes}" }) },
            });
        }

        list.Add(new Scenario
        {
            Name = "tcp-dual-mode-socket-download",
            Description = $"Plain HTTP download of {o.BulkBytes:N0} bytes over IPv4 through a dual-mode IPv6 socket (the .NET default)",
            Loads = { new LoadSpec("http-down-dual", new[] { "http", $"host={bulkHost}", down, "tls=0", "dual=1" }) },
        });

        list.Add(new Scenario
        {
            Name = "tcp-many-short-connections",
            Description = $"{150 / scale} HTTPS requests for a tiny page, a new connection each (handshake-heavy)",
            Loads = { new LoadSpec("https-many", new[] { "http", "host=www.cloudflare.com", "path=/cdn-cgi/trace", "tls=1", $"count={150 / scale}" }) },
        });

        list.Add(new Scenario
        {
            Name = "udp-dns-public-connected",
            Description = $"{1000 / scale} DNS queries to 1.1.1.1 from a connected UDP socket",
            Loads = { new LoadSpec("dns-public", new[] { "dns", "server=1.1.1.1", $"count={1000 / scale}", "connected=1" }) },
        });

        list.Add(new Scenario
        {
            Name = "udp-dns-public-unconnected",
            Description = $"{1000 / scale} DNS queries to 1.1.1.1 from an unconnected (wildcard-bound) UDP socket",
            Loads = { new LoadSpec("dns-public-unconnected", new[] { "dns", "server=1.1.1.1", $"count={1000 / scale}", "connected=0" }) },
        });

        if (routerDns)
        {
            list.Add(new Scenario
            {
                Name = "udp-dns-private",
                Description = $"{1000 / scale} DNS queries to the LAN's DNS server (a private address)",
                Loads = { new LoadSpec("dns-private", new[] { "dns", $"server={dnsV4}", $"count={1000 / scale}", "connected=1" }) },
            });
        }

        if (routerHttp)
        {
            list.Add(new Scenario
            {
                Name = "tcp-http-private",
                Description = $"{100 / scale} plain HTTP requests to the router (a private address)",
                Loads = { new LoadSpec("http-private", new[] { "http", $"host={gatewayV4}", $"ip={gatewayV4}", "path=/", "tls=0", $"count={100 / scale}" }) },
            });
        }

        // The same queries leaving from two of the adapter's own IPv6 addresses. Up to 0.17.0 the app matched
        // packets against one address per IP version, the last one the adapter lists, and missed the other.
        var globalsV6 = properties.UnicastAddresses.Select(u => u.Address)
            .Where(a => a.AddressFamily == AddressFamily.InterNetworkV6 && !a.IsIPv6LinkLocal)
            .ToList();
        if (routerDnsV6 && globalsV6.Count >= 2)
        {
            list.Add(new Scenario
            {
                Name = "udp-dns-ipv6-last-address",
                Description = $"{500 / scale} DNS queries to the router over IPv6, sent from the last of the adapter's {globalsV6.Count} non-link-local IPv6 addresses",
                Loads = { new LoadSpec("dns-v6-last", new[] { "dns", $"server={gatewayV6}", $"count={500 / scale}", $"bind={globalsV6[^1]}" }) },
            });
            list.Add(new Scenario
            {
                Name = "udp-dns-ipv6-other-address",
                Description = $"{500 / scale} DNS queries to the router over IPv6, sent from another of the adapter's IPv6 addresses",
                Loads = { new LoadSpec("dns-v6-other", new[] { "dns", $"server={gatewayV6}", $"count={500 / scale}", $"bind={globalsV6[0]}" }) },
            });
        }

        if (routerDnsV6)
        {
            list.Add(new Scenario
            {
                Name = "udp-dns-ipv6-link-local",
                Description = $"{500 / scale} DNS queries to the router's IPv6 link-local address",
                Loads = { new LoadSpec("dns-v6-link-local", new[] { "dns", $"server={gatewayV6}", $"count={500 / scale}", "connected=1" }) },
            });
        }

        list.Add(new Scenario
        {
            Name = "loopback-tcp",
            Description = $"{o.BulkBytes * 2:N0} bytes over TCP to 127.0.0.1 (never leaves the machine)",
            Loads = { new LoadSpec("loopback", new[] { "loopback", $"bytes={o.BulkBytes * 2}" }) },
        });

        list.Add(new Scenario
        {
            Name = "icmp-ping",
            Description = $"{150 / scale} ICMP echo requests of 1,000 bytes to 1.1.1.1 (neither TCP nor UDP)",
            Loads = { new LoadSpec("icmp", new[] { "icmp", "target=1.1.1.1", $"count={150 / scale}", "size=1000" }) },
        });

        list.Add(new Scenario
        {
            Name = "short-lived-processes",
            Description = $"{20 / Math.Min(scale, 4)} runs of curl.exe, each downloading 1,000,000 bytes over HTTPS and exiting",
            Curl = new CurlSpec(20 / Math.Min(scale, 4), 1_000_000),
        });

        var mixed = new List<LoadSpec>
        {
            new("http-down-public", new[] { "http", $"host={bulkHost}", $"path=/__down?bytes={small}", "tls=0" }),
        };
        if (routerDns)
            mixed.Add(new LoadSpec("dns-private", new[] { "dns", $"server={dnsV4}", $"count={300 / scale}", "connected=1" }));

        list.Add(new Scenario
        {
            Name = "setting-public-only",
            Description = $"\"Monitor these networks\" = Public: a {small:N0}-byte internet download plus DNS queries to the LAN's server",
            NetworkType = 1,
            Loads = mixed,
        });
        list.Add(new Scenario
        {
            Name = "setting-private-only",
            Description = $"\"Monitor these networks\" = Private: the same two loads",
            NetworkType = 0,
            Loads = mixed,
        });

        list.Add(new Scenario { Name = "idle-end", Description = "No generated traffic" });
        return list;
    }

    private static bool ProbeTcp(IPAddress address, int port)
    {
        try
        {
            using var socket = new Socket(address.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
            return socket.ConnectAsync(new IPEndPoint(address, port)).Wait(1_500) && socket.Connected;
        }
        catch
        {
            return false;
        }
    }

    private static bool ProbeDns(IPAddress server)
    {
        try
        {
            using var socket = new Socket(server.AddressFamily, SocketType.Dgram, ProtocolType.Udp);
            socket.ReceiveTimeout = 1_500;
            socket.Connect(new IPEndPoint(server, 53));
            // id 1, recursion desired, one question: example.com A IN
            socket.Send(new byte[]
            {
                0, 1, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0,
                7, (byte)'e', (byte)'x', (byte)'a', (byte)'m', (byte)'p', (byte)'l', (byte)'e',
                3, (byte)'c', (byte)'o', (byte)'m', 0, 0, 1, 0, 1,
            });
            return socket.Receive(new byte[2048]) > 0;
        }
        catch
        {
            return false;
        }
    }

    private static bool ProbePublicV6()
    {
        try
        {
            // Cloudflare's public resolver, by IPv6 address.
            return ProbeTcp(IPAddress.Parse("2606:4700:4700::1111"), 443);
        }
        catch
        {
            return false;
        }
    }

    private static string DescribeTracked(NetworkInterface adapter, LocalAddresses tracked)
    {
        // Addresses are described, not printed: results get shared.
        var all = adapter.GetIPProperties().UnicastAddresses.Select(u => u.Address).ToList();
        var v4 = all.Where(a => a.AddressFamily == AddressFamily.InterNetwork).ToList();
        var v6 = all.Where(a => a.AddressFamily == AddressFamily.InterNetworkV6).ToList();

        string v4Kind = v4.Count == 0 ? "" : v4.All(AddressBook.IsPrivateIp) ? " (private)" : " (public)";
        return $"the app tracks {v4.Count(tracked.Contains)} of the adapter's {v4.Count} IPv4 addresses{v4Kind} and " +
               $"{v6.Count(tracked.Contains)} of its {v6.Count} IPv6 addresses ({v6.Count(a => a.IsIPv6LinkLocal)} of them link-local)";
    }

    // ---------------------------------------------------------------- running loads

    private static async Task<LoadResult> RunChildAsync(LoadSpec spec, List<int> pids)
    {
        var info = new ProcessStartInfo(Environment.ProcessPath!)
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        info.ArgumentList.Add("load");
        foreach (var arg in spec.Args)
            info.ArgumentList.Add(arg);

        using var child = Process.Start(info) ?? throw new InvalidOperationException("could not start the load process");
        pids.Add(child.Id);
        var stdout = child.StandardOutput.ReadToEndAsync();
        var stderr = child.StandardError.ReadToEndAsync();

        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(8));
        try
        {
            await child.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            child.Kill(entireProcessTree: true);
            return new LoadResult { Kind = spec.Args[0], Label = spec.Label, Pid = child.Id, Error = "timed out after 8 minutes" };
        }

        var line = (await stdout).Split('\n').LastOrDefault(l => l.StartsWith(LoadGenerator.ResultPrefix, StringComparison.Ordinal));
        if (line == null)
        {
            return new LoadResult
            {
                Kind = spec.Args[0],
                Label = spec.Label,
                Pid = child.Id,
                Error = "no result from the load process: " + (await stderr).Trim(),
            };
        }

        var result = JsonSerializer.Deserialize<LoadResult>(line[LoadGenerator.ResultPrefix.Length..].Trim()) ?? new LoadResult();
        result.Label = spec.Label;
        return result;
    }

    private static async Task<LoadResult> RunCurlAsync(CurlSpec spec, List<int> pids)
    {
        var result = new LoadResult { Kind = "curl", Label = "curl" };
        var curl = Path.Combine(Environment.SystemDirectory, "curl.exe");
        var watch = Stopwatch.StartNew();
        double lifetimes = 0;

        for (int i = 0; i < spec.Count; i++)
        {
            var info = new ProcessStartInfo(curl)
            {
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            foreach (var arg in new[] { "-4", "-s", "-o", "NUL", "-A", "onm-accuracy-benchmark", "--max-time", "60", "-w", "%{size_download}", $"https://speed.cloudflare.com/__down?bytes={spec.Bytes}" })
                info.ArgumentList.Add(arg);

            var started = Stopwatch.StartNew();
            using var process = Process.Start(info) ?? throw new InvalidOperationException("could not start curl.exe");
            pids.Add(process.Id);
            var output = await process.StandardOutput.ReadToEndAsync();
            await process.WaitForExitAsync();
            lifetimes += started.Elapsed.TotalSeconds;

            result.Requests++;
            if (process.ExitCode == 0 && long.TryParse(output.Trim(), out var size))
                result.BodyDown += size;
            else
                result.Failures++;
        }

        result.Seconds = watch.Elapsed.TotalSeconds;
        result.Ok = result.Failures < spec.Count;
        result.Notes = $"{spec.Count} curl.exe processes, {lifetimes / spec.Count:F2} s each on average, {result.Failures} failed";
        return result;
    }

    // ---------------------------------------------------------------- windows

    /// <summary>
    /// Waits for the next wall-clock boundary that is at least <paramref name="lead"/> away. Windows are aligned to
    /// whole minutes because Windows' data usage can only be asked for per minute.
    /// </summary>
    private static async Task<DateTimeOffset> WaitForBoundaryAsync(int alignSeconds, TimeSpan lead)
    {
        var now = DateTimeOffset.Now;
        long period = TimeSpan.FromSeconds(alignSeconds).Ticks;
        var next = new DateTimeOffset((now.Ticks / period + 1) * period, now.Offset);
        while (next - now < lead)
            next = next.AddTicks(period);

        var wait = next - DateTimeOffset.Now;
        if (wait > TimeSpan.Zero)
            await Task.Delay(wait);
        return next;
    }

    private static ScenarioResult Build(Scenario scenario, Snapshot before, Snapshot after, List<LoadResult> loads, List<int> pids)
    {
        var result = new ScenarioResult
        {
            Name = scenario.Name,
            Description = scenario.Description,
            NetworkType = scenario.NetworkType,
            Start = before.Time,
            End = after.Time,
            Loads = loads,
            BenchPids = pids,
            Nic = after.Nic.Minus(before.Nic),
            Stack = after.Stack.Minus(before.Stack),
        };

        // What the load generator says it moved off the machine.
        var offMachine = loads.Where(l => !l.LoopbackOnly).ToList();
        result.AppTransport = new Counter(offMachine.Sum(l => l.TcpReceived + l.UdpReceived), offMachine.Sum(l => l.TcpSent + l.UdpSent));
        result.AppTransportExact = offMachine.Count > 0 && offMachine.All(l => l.Ok && l.TransportExact);
        result.AppBody = new Counter(loads.Sum(l => l.BodyDown), loads.Sum(l => l.BodyUp));

        // The app.
        var ui = Diff(after.Ui, before.Ui);
        var db = Diff(after.Db, before.Db);
        result.OnmTotal = Sum(ui.Values);
        result.OnmDbTotal = Sum(db.Values);
        result.OnmBench = Sum(ui.Where(e => IsBenchName(e.Key)).Select(e => e.Value));
        result.OnmDbBench = Sum(db.Where(e => IsBenchName(e.Key)).Select(e => e.Value));
        if (ui.TryGetValue("System", out var system))
            result.OnmSystemRow = system;

        // The kernel trace.
        var benchRows = new Dictionary<(bool Tcp, bool V6, string Category), RawRow>();
        var allRows = new Dictionary<(bool Tcp, bool V6, string Category), RawRow>();

        foreach (var (key, total) in after.Raw.Traffic)
        {
            before.Raw.Traffic.TryGetValue(key, out var earlier);
            long bytes = total.Bytes - earlier.Bytes;
            long events = total.Events - earlier.Events;
            if (bytes == 0 && events == 0)
                continue;

            bool bench = pids.Contains(key.Pid);
            bool onWire = key.Category != AddressBook.SkippedLoopback;
            bool kept = AddressBook.IsCounted(key.Category, scenario.NetworkType);

            AddRow(allRows, key, bytes, events);
            if (onWire)
                Add(result.KernelAll, key.Recv, bytes);
            if (kept)
                Add(result.KernelAllKept, key.Recv, bytes);

            if (!bench)
                continue;

            AddRow(benchRows, key, bytes, events);
            if (onWire)
                Add(result.KernelBench, key.Recv, bytes);
            if (kept)
                Add(result.KernelBenchKept, key.Recv, bytes);

            if (!result.KernelBenchNames.TryGetValue(key.Name, out var named))
            {
                named = new Counter();
                result.KernelBenchNames[key.Name] = named;
            }

            if (onWire)
                Add(named, key.Recv, bytes);
        }

        result.KernelBenchRows = benchRows.Values.OrderBy(r => r.Category).ThenBy(r => r.Protocol).ThenBy(r => r.IpVersion).ToList();
        result.KernelAllRows = allRows.Values.OrderBy(r => r.Category).ThenBy(r => r.Protocol).ThenBy(r => r.IpVersion).ToList();
        return result;
    }

    private static bool IsBenchName(string name) =>
        BenchProcessNames.Contains(name, StringComparer.OrdinalIgnoreCase);

    private static void Add(Counter counter, bool recv, long bytes)
    {
        if (recv)
            counter.Received += bytes;
        else
            counter.Sent += bytes;
    }

    private static void AddRow(Dictionary<(bool Tcp, bool V6, string Category), RawRow> rows, RawCapture.Key key, long bytes, long events)
    {
        var rowKey = (key.Tcp, key.V6, key.Category);
        if (!rows.TryGetValue(rowKey, out var row))
        {
            row = new RawRow { Protocol = key.Tcp ? "TCP" : "UDP", IpVersion = key.V6 ? 6 : 4, Category = key.Category };
            rows[rowKey] = row;
        }

        if (key.Recv)
        {
            row.Received += bytes;
            row.ReceiveEvents += events;
        }
        else
        {
            row.Sent += bytes;
            row.SendEvents += events;
        }
    }

    private static Dictionary<string, Counter> Diff(Dictionary<string, Counter> later, Dictionary<string, Counter> earlier)
    {
        var diff = new Dictionary<string, Counter>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, counter) in later)
        {
            earlier.TryGetValue(name, out var was);
            long received = counter.Received - (was?.Received ?? 0);
            long sent = counter.Sent - (was?.Sent ?? 0);
            if (received != 0 || sent != 0)
                diff[name] = new Counter(received, sent);
        }

        return diff;
    }

    public static Counter Sum(IEnumerable<Counter> counters)
    {
        var total = new Counter();
        foreach (var counter in counters)
        {
            total.Received += counter.Received;
            total.Sent += counter.Sent;
        }

        return total;
    }
}
