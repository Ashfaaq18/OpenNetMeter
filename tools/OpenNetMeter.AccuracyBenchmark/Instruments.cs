using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Reflection;
using Microsoft.Data.Sqlite;
using Microsoft.Diagnostics.Tracing.Parsers;
using Microsoft.Diagnostics.Tracing.Session;
using OpenNetMeter.Models;
using OpenNetMeter.PlatformAbstractions;
using OpenNetMeter.Services;
using Windows.Networking.Connectivity;

namespace OpenNetMeter.AccuracyBenchmark;

public sealed class Counter
{
    public long Received { get; set; }
    public long Sent { get; set; }

    public Counter()
    {
    }

    public Counter(long received, long sent)
    {
        Received = received;
        Sent = sent;
    }
}

// ---------------------------------------------------------------------------------------------------------------
// The app's own pipeline

/// <summary>
/// The app's real capture pipeline, headless: NetworkProcess (ETW session, local-address filter, network-type
/// filter) feeding WindowsNetworkCaptureService (the per-second batches the UI shows, staged for the database).
/// Only the ETW session's name differs from the app's, so a running OpenNetMeter is left alone.
/// </summary>
internal sealed class OnmPipeline
{
    public const string SessionName = "OpenNetMeter-Benchmark-App";

    private readonly NetworkProcess process;
    private readonly WindowsNetworkCaptureService service;
    private readonly Dictionary<string, Counter> totals = new(StringComparer.OrdinalIgnoreCase);
    private long batches;
    private volatile TaskCompletionSource nextBatch = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public OnmPipeline()
    {
        process = new NetworkProcess();
        process.TestUseKernelCapture(handler => new EtwKernelCaptureSession(SessionName, handler));
        service = new WindowsNetworkCaptureService(process);
        service.TrafficBatchObserved += OnBatch;
    }

    public void Start() => process.Initialize();

    /// <summary>Stops capture; the app hands over its last partial second and writes it to the database.</summary>
    public void Stop() => service.Stop();

    public bool IsOnline => !string.Equals(process.IsNetworkOnline, "Disconnected", StringComparison.Ordinal);
    public string AdapterId => process.CurrentAdapterId;
    public long Batches => Interlocked.Read(ref batches);

    /// <summary>
    /// Completes when the app raises its next one-second batch. Taking a snapshot right then keeps the app's
    /// figures and the trace's as close together as the two can be.
    /// </summary>
    public Task NextBatchAsync() => nextBatch.Task;

    /// <summary>The addresses the app filters packets by.</summary>
    public LocalAddresses TrackedAddresses() => process.TestLocalAddresses;

    /// <summary>Everything the UI has been handed so far, per process.</summary>
    public Dictionary<string, Counter> Snapshot()
    {
        lock (totals)
        {
            var copy = new Dictionary<string, Counter>(totals.Count, StringComparer.OrdinalIgnoreCase);
            foreach (var (name, counter) in totals)
                copy[name] = new Counter(counter.Received, counter.Sent);
            return copy;
        }
    }

    public int EventsLost()
    {
        try
        {
            using var attached = TraceEventSession.GetActiveSession(SessionName);
            return attached?.EventsLost ?? -1;
        }
        catch
        {
            return -1;
        }
    }

    private void OnBatch(object? sender, NetworkTrafficBatchEventArgs e)
    {
        Interlocked.Increment(ref batches);
        lock (totals)
        {
            foreach (var traffic in e.Traffic)
            {
                if (!totals.TryGetValue(traffic.Name, out var counter))
                {
                    counter = new Counter();
                    totals[traffic.Name] = counter;
                }

                counter.Received += traffic.Received;
                counter.Sent += traffic.Sent;
            }
        }

        var waiting = nextBatch;
        nextBatch = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        waiting.TrySetResult();
    }
}

/// <summary>What the app wrote to its database (what History shows), per process, summed over days and adapters.</summary>
internal static class OnmDatabase
{
    public static Dictionary<string, Counter> Read(string path)
    {
        var result = new Dictionary<string, Counter>(StringComparer.OrdinalIgnoreCase);
        if (!File.Exists(path))
            return result;

        try
        {
            var connectionString = new SqliteConnectionStringBuilder
            {
                DataSource = path,
                Mode = SqliteOpenMode.ReadOnly,
                Pooling = false,
            }.ToString();

            using var connection = new SqliteConnection(connectionString);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText =
                "SELECT p.Name, SUM(pd.DataReceived), SUM(pd.DataSent) FROM ProcessDate pd " +
                "JOIN Process p ON p.ID = pd.ProcessID GROUP BY p.Name";
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                var name = reader.GetString(0);
                if (!result.TryGetValue(name, out var counter))
                {
                    counter = new Counter();
                    result[name] = counter;
                }

                counter.Received += reader.GetInt64(1);
                counter.Sent += reader.GetInt64(2);
            }
        }
        catch (SqliteException)
        {
            // Not created yet (the app sets its database up in the background).
        }

        return result;
    }
}

// ---------------------------------------------------------------------------------------------------------------
// Independent kernel trace

/// <summary>Which addresses are this machine's, and which of them the app filters by.</summary>
internal sealed class AddressBook
{
    private readonly LocalAddresses tracked;
    private readonly HashSet<IPAddress> local = new();

    public AddressBook(LocalAddresses tracked)
    {
        this.tracked = tracked;

        foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
        {
            try
            {
                foreach (var unicast in adapter.GetIPProperties().UnicastAddresses)
                    local.Add(new IPAddress(unicast.Address.GetAddressBytes())); // drops the IPv6 scope id
            }
            catch (NetworkInformationException)
            {
            }
        }
    }

    public bool SameTracked(LocalAddresses other) => tracked.Equals(other);

    public const string CountedPublic = "counted:public";
    public const string CountedPrivate = "counted:private";
    public const string CountedMulticastAsPublic = "counted:multicast-as-public";
    public const string CountedMulticastAsPrivate = "counted:multicast-as-private";
    public const string SkippedLoopback = "skipped:loopback";
    public const string SkippedOtherLocal = "skipped:other-local-address";
    public const string SkippedNoLocal = "skipped:no-local-address";
    public const string SkippedMulticastReceived = "skipped:multicast-or-broadcast-received";
    public const string SkippedMapped = "skipped:ipv4-mapped-address";

    /// <summary>
    /// Sorts a packet the way the app's filter does (NetworkProcess.ProcessPacket), and says why when the app skips
    /// it. "counted" means counted with "Monitor these networks" on Both; :private/:public is the half each of the
    /// other two options keeps.
    /// </summary>
    public string Classify(IPAddress src, IPAddress dst)
    {
        bool srcTracked = tracked.Contains(src);
        bool dstTracked = tracked.Contains(dst);

        if (srcTracked ^ dstTracked)
        {
            var remote = srcTracked ? dst : src;
            bool isPrivate = NetworkProcess.IsPrivateIP(remote, tracked);
            if (IsMulticastOrBroadcast(remote))
                return isPrivate ? CountedMulticastAsPrivate : CountedMulticastAsPublic;
            return isPrivate ? CountedPrivate : CountedPublic;
        }

        if (srcTracked && dstTracked)
            return SkippedLoopback;

        if (src.IsIPv4MappedToIPv6 || dst.IsIPv4MappedToIPv6)
            return SkippedMapped;

        bool srcLocal = IsLocal(src);
        bool dstLocal = IsLocal(dst);
        if (srcLocal && dstLocal)
            return SkippedLoopback;
        if (srcLocal || dstLocal)
            return SkippedOtherLocal;

        // Somebody else's multicast or broadcast. The kernel raises one receive event per listening socket, so
        // these bytes can exceed what crossed the adapter.
        return IsMulticastOrBroadcast(dst) ? SkippedMulticastReceived : SkippedNoLocal;
    }

    public static bool IsCounted(string category, int networkType) => networkType switch
    {
        0 => category is CountedPrivate or CountedMulticastAsPrivate,
        1 => category is CountedPublic or CountedMulticastAsPublic,
        2 => category.StartsWith("counted:", StringComparison.Ordinal),
        _ => false,
    };

    private bool IsLocal(IPAddress ip) => IPAddress.IsLoopback(ip) || local.Contains(ip);

    private bool IsMulticastOrBroadcast(IPAddress ip)
    {
        if (ip.AddressFamily == AddressFamily.InterNetworkV6)
            return ip.IsIPv6Multicast;

        var b = ip.GetAddressBytes();
        if (b[0] >= 224 && b[0] <= 239)
            return true;

        // 255.255.255.255, or the broadcast address of one of the adapter's subnets.
        return tracked.IsBroadcast(ip);
    }

    /// <summary>The app's own rule for "on the local network", for an address that is not a broadcast address.</summary>
    public static bool IsPrivateIp(IPAddress ip) => NetworkProcess.IsPrivateIP(ip, LocalAddresses.None);
}

/// <summary>
/// A second, independent ETW kernel session over the same TCP/UDP events the app listens to. It keeps what the
/// app throws away (process id, protocol, IP version, and the reason a packet would be skipped), so a difference
/// between the app and another meter can be traced to its cause.
/// </summary>
internal sealed class RawCapture : IDisposable
{
    public const string SessionName = "OpenNetMeter-Benchmark-Raw";

    public readonly record struct Key(int Pid, string Name, bool Tcp, bool V6, bool Recv, string Category);

    public sealed class Totals
    {
        public Dictionary<Key, (long Bytes, long Events)> Traffic { get; init; } = new();
        public int EventsLost { get; init; }
    }

    private readonly TraceEventSession session;
    private readonly Dictionary<Key, (long Bytes, long Events)> traffic = new();
    private readonly object gate = new();
    private volatile AddressBook book;
    private Task? pump;

    public RawCapture(AddressBook book)
    {
        this.book = book;
        session = new TraceEventSession(SessionName);
        try
        {
            session.EnableKernelProvider(KernelTraceEventParser.Keywords.NetworkTCPIP);
            var kernel = session.Source.Kernel;

            kernel.TcpIpRecv += d => On(d.ProcessID, d.ProcessName, d.saddr, d.daddr, d.size, recv: true, tcp: true, v6: false);
            kernel.TcpIpRecvIPV6 += d => On(d.ProcessID, d.ProcessName, d.saddr, d.daddr, d.size, recv: true, tcp: true, v6: true);
            kernel.UdpIpRecv += d => On(d.ProcessID, d.ProcessName, d.saddr, d.daddr, d.size, recv: true, tcp: false, v6: false);
            kernel.UdpIpRecvIPV6 += d => On(d.ProcessID, d.ProcessName, d.saddr, d.daddr, d.size, recv: true, tcp: false, v6: true);

            kernel.TcpIpSend += d => On(d.ProcessID, d.ProcessName, d.saddr, d.daddr, d.size, recv: false, tcp: true, v6: false);
            kernel.TcpIpSendIPV6 += d => On(d.ProcessID, d.ProcessName, d.saddr, d.daddr, d.size, recv: false, tcp: true, v6: true);
            kernel.UdpIpSend += d => On(d.ProcessID, d.ProcessName, d.saddr, d.daddr, d.size, recv: false, tcp: false, v6: false);
            kernel.UdpIpSendIPV6 += d => On(d.ProcessID, d.ProcessName, d.saddr, d.daddr, d.size, recv: false, tcp: false, v6: true);

            // No retransmission events: this session is not delivered any. StackCounters has that figure.
        }
        catch
        {
            session.Dispose();
            throw;
        }
    }

    public void Start() => pump = Task.Run(() => session.Source.Process());

    public void UseAddresses(AddressBook newBook) => book = newBook;

    public Totals Snapshot()
    {
        lock (gate)
        {
            return new Totals
            {
                Traffic = new Dictionary<Key, (long Bytes, long Events)>(traffic),
                EventsLost = session.EventsLost,
            };
        }
    }

    public void Dispose()
    {
        session.Dispose();
        try
        {
            pump?.Wait(TimeSpan.FromSeconds(2));
        }
        catch (AggregateException)
        {
        }
    }

    private void On(int pid, string name, IPAddress src, IPAddress dst, int size, bool recv, bool tcp, bool v6)
    {
        var key = new Key(pid, name ?? "", tcp, v6, recv, book.Classify(src, dst));
        lock (gate)
        {
            traffic.TryGetValue(key, out var total);
            traffic[key] = (total.Bytes + size, total.Events + 1);
        }
    }
}

// ---------------------------------------------------------------------------------------------------------------
// The adapter's own counters

public sealed class NicCounters
{
    public long BytesReceived { get; set; }
    public long BytesSent { get; set; }
    public long UnicastPacketsReceived { get; set; }
    public long UnicastPacketsSent { get; set; }
    public long NonUnicastPacketsReceived { get; set; }
    public long NonUnicastPacketsSent { get; set; }

    /// <summary>
    /// The interface counters Windows keeps per adapter (GetIfEntry2): every byte of every frame, whatever the
    /// protocol. This is what .NET's IPv4InterfaceStatistics reports, the class the issue's reporter compared against.
    /// </summary>
    public static NicCounters Read(string adapterId)
    {
        var adapter = NetworkInterface.GetAllNetworkInterfaces().FirstOrDefault(a => a.Id == adapterId)
                      ?? throw new InvalidOperationException("the monitored adapter is gone");
        var stats = adapter.GetIPStatistics();
        return new NicCounters
        {
            BytesReceived = stats.BytesReceived,
            BytesSent = stats.BytesSent,
            UnicastPacketsReceived = stats.UnicastPacketsReceived,
            UnicastPacketsSent = stats.UnicastPacketsSent,
            NonUnicastPacketsReceived = stats.NonUnicastPacketsReceived,
            NonUnicastPacketsSent = stats.NonUnicastPacketsSent,
        };
    }

    public NicCounters Minus(NicCounters earlier) => new()
    {
        BytesReceived = BytesReceived - earlier.BytesReceived,
        BytesSent = BytesSent - earlier.BytesSent,
        UnicastPacketsReceived = UnicastPacketsReceived - earlier.UnicastPacketsReceived,
        UnicastPacketsSent = UnicastPacketsSent - earlier.UnicastPacketsSent,
        NonUnicastPacketsReceived = NonUnicastPacketsReceived - earlier.NonUnicastPacketsReceived,
        NonUnicastPacketsSent = NonUnicastPacketsSent - earlier.NonUnicastPacketsSent,
    };
}

/// <summary>
/// The TCP and UDP counters of the Windows network stack (the figures behind "netstat -s"), IPv4 and IPv6 added
/// together. They cover the whole machine, loopback included, and give what the byte counts cannot: how many
/// segments carried the traffic, and how many had to be sent again.
/// </summary>
public sealed class StackCounters
{
    public long TcpSegmentsReceived { get; set; }
    public long TcpSegmentsSent { get; set; }
    public long TcpSegmentsResent { get; set; }
    public long UdpDatagramsReceived { get; set; }
    public long UdpDatagramsSent { get; set; }

    public static StackCounters Read()
    {
        var result = new StackCounters();
        var global = IPGlobalProperties.GetIPGlobalProperties();

        foreach (var read in new Func<TcpStatistics>[] { global.GetTcpIPv4Statistics, global.GetTcpIPv6Statistics })
        {
            try
            {
                var tcp = read();
                result.TcpSegmentsReceived += tcp.SegmentsReceived;
                result.TcpSegmentsSent += tcp.SegmentsSent;
                result.TcpSegmentsResent += tcp.SegmentsResent;
            }
            catch (Exception ex) when (ex is NetworkInformationException or PlatformNotSupportedException)
            {
            }
        }

        foreach (var read in new Func<UdpStatistics>[] { global.GetUdpIPv4Statistics, global.GetUdpIPv6Statistics })
        {
            try
            {
                var udp = read();
                result.UdpDatagramsReceived += udp.DatagramsReceived;
                result.UdpDatagramsSent += udp.DatagramsSent;
            }
            catch (Exception ex) when (ex is NetworkInformationException or PlatformNotSupportedException)
            {
            }
        }

        return result;
    }

    public StackCounters Minus(StackCounters earlier) => new()
    {
        TcpSegmentsReceived = TcpSegmentsReceived - earlier.TcpSegmentsReceived,
        TcpSegmentsSent = TcpSegmentsSent - earlier.TcpSegmentsSent,
        TcpSegmentsResent = TcpSegmentsResent - earlier.TcpSegmentsResent,
        UdpDatagramsReceived = UdpDatagramsReceived - earlier.UdpDatagramsReceived,
        UdpDatagramsSent = UdpDatagramsSent - earlier.UdpDatagramsSent,
    };
}

// ---------------------------------------------------------------------------------------------------------------
// Windows' own data usage (Settings > Network & internet > Data usage)

public sealed class WindowsAppUsage
{
    public string App { get; set; } = "";
    public long Received { get; set; }
    public long Sent { get; set; }
}

public sealed class WindowsUsageResult
{
    public DateTimeOffset QueriedAt { get; set; }
    public string? Error { get; set; }

    /// <summary>
    /// What the API returns for the window at "Total" granularity. Not shown in the report: it adds the minute
    /// after the window to the window itself (see <see cref="ScenarioResult.WindowsConnection"/>).
    /// </summary>
    public long Received { get; set; }
    public long Sent { get; set; }

    /// <summary>The sum over every app Windows attributes usage to in the window.</summary>
    public long AttributedReceived { get; set; }
    public long AttributedSent { get; set; }

    /// <summary>The benchmark's own programs, plus everything else as one "(other)" entry.</summary>
    public List<WindowsAppUsage> Apps { get; set; } = new();
}

/// <summary>
/// The figures behind Windows' Data usage page, through the same public API (ConnectionProfile.GetNetworkUsageAsync
/// and GetAttributedNetworkUsageAsync).
/// </summary>
internal static class WindowsUsage
{
    public const string SystemApp = "System";
    public const string UnnamedApp = "(no name)";
    public const string OtherApps = "(other)";

    public static async Task<WindowsUsageResult> QueryAsync(DateTimeOffset start, DateTimeOffset end, IReadOnlyCollection<string> benchExeNames)
    {
        var result = new WindowsUsageResult { QueriedAt = DateTimeOffset.Now };
        try
        {
            var profile = NetworkInformation.GetInternetConnectionProfile()
                          ?? throw new InvalidOperationException("no internet connection profile");
            var states = new NetworkUsageStates { Roaming = TriStates.DoNotCare, Shared = TriStates.DoNotCare };

            var usage = await profile.GetNetworkUsageAsync(start, end, DataUsageGranularity.Total, states);
            foreach (var item in usage)
            {
                result.Received += (long)item.BytesReceived;
                result.Sent += (long)item.BytesSent;
            }

            var attributed = await profile.GetAttributedNetworkUsageAsync(start, end, states);
            var other = new WindowsAppUsage { App = OtherApps };
            foreach (var item in attributed)
            {
                result.AttributedReceived += (long)item.BytesReceived;
                result.AttributedSent += (long)item.BytesSent;

                var id = item.AttributionId ?? "";
                var exe = benchExeNames.FirstOrDefault(name => id.EndsWith("\\" + name, StringComparison.OrdinalIgnoreCase));

                // Windows' own "System" entry and its entry without a name are kept apart from the other apps:
                // they are where traffic that belongs to no program ends up.
                var app = exe ?? (id.Length == 0 ? UnnamedApp : string.Equals(id, SystemApp, StringComparison.OrdinalIgnoreCase) ? SystemApp : null);
                if (app != null)
                {
                    result.Apps.Add(new WindowsAppUsage { App = app, Received = (long)item.BytesReceived, Sent = (long)item.BytesSent });
                }
                else
                {
                    other.Received += (long)item.BytesReceived;
                    other.Sent += (long)item.BytesSent;
                }
            }

            result.Apps.Add(other);
        }
        catch (Exception ex)
        {
            result.Error = $"{ex.GetType().Name}: {ex.Message}";
        }

        return result;
    }

    /// <summary>
    /// The connection's usage minute by minute, one entry per minute from <paramref name="start"/> up to
    /// <paramref name="end"/>. The last entry Windows returns for a range also holds the usage of the minute after
    /// the range, so one more minute is asked for and its entry dropped.
    /// </summary>
    public static async Task<List<Counter>> PerMinuteAsync(DateTimeOffset start, DateTimeOffset end)
    {
        var minutes = new List<Counter>();
        var profile = NetworkInformation.GetInternetConnectionProfile();
        if (profile == null)
            return minutes;

        var states = new NetworkUsageStates { Roaming = TriStates.DoNotCare, Shared = TriStates.DoNotCare };
        var usage = await profile.GetNetworkUsageAsync(start, end.AddMinutes(1), DataUsageGranularity.PerMinute, states);
        foreach (var item in usage)
            minutes.Add(new Counter((long)item.BytesReceived, (long)item.BytesSent));
        if (minutes.Count > 0)
            minutes.RemoveAt(minutes.Count - 1);
        return minutes;
    }
}
