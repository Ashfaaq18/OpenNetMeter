using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Security;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace OpenNetMeter.AccuracyBenchmark;

/// <summary>What one load run moved, as the program that moved it knows it.</summary>
public sealed class LoadResult
{
    public string Kind { get; set; } = "";
    public string Label { get; set; } = "";
    public bool Ok { get; set; }
    public string? Error { get; set; }
    public int Pid { get; set; }

    /// <summary>Bytes written to and read from TCP sockets: the TCP payload, TLS records included.</summary>
    public long TcpSent { get; set; }
    public long TcpReceived { get; set; }

    /// <summary>UDP datagram payload bytes sent and received.</summary>
    public long UdpSent { get; set; }
    public long UdpReceived { get; set; }

    /// <summary>ICMP echo payload bytes sent and echoed back.</summary>
    public long IcmpSent { get; set; }
    public long IcmpReceived { get; set; }

    /// <summary>Application bodies (file contents), without HTTP headers or TLS.</summary>
    public long BodyDown { get; set; }
    public long BodyUp { get; set; }

    /// <summary>True when the Tcp*/Udp* figures are the exact transport payload of everything this run did.</summary>
    public bool TransportExact { get; set; }

    /// <summary>True when none of this run's traffic should leave the machine.</summary>
    public bool LoopbackOnly { get; set; }

    public int Requests { get; set; }
    public int Failures { get; set; }
    public string Notes { get; set; } = "";
    public double Seconds { get; set; }
}

/// <summary>
/// The traffic generator. It runs in a child process so that the capture pipeline in the parent is not competing
/// with it for threads, and so that its traffic has its own process id.
/// </summary>
internal static class LoadGenerator
{
    private const string UserAgent = "onm-accuracy-benchmark";
    public const string ResultPrefix = "RESULT ";

    public static async Task<int> RunAsync(string[] args)
    {
        var result = new LoadResult { Pid = Environment.ProcessId };
        var watch = Stopwatch.StartNew();

        try
        {
            result.Kind = args[0];
            var p = ParseParams(args.Skip(1));

            switch (result.Kind)
            {
                case "http": Http(p, result); break;
                case "h3": await H3Async(p, result); break;
                case "dns": Dns(p, result); break;
                case "loopback": Loopback(p, result); break;
                case "icmp": Icmp(p, result); break;
                default: throw new ArgumentException($"unknown load '{result.Kind}'");
            }

            result.Ok = true;
        }
        catch (Exception ex)
        {
            result.Ok = false;
            result.Error = Describe(ex);
            result.TransportExact = false;
        }

        result.Seconds = watch.Elapsed.TotalSeconds;
        Console.Out.WriteLine(ResultPrefix + JsonSerializer.Serialize(result));
        return result.Ok ? 0 : 1;
    }

    private static string Describe(Exception ex)
    {
        var parts = new List<string>();
        for (Exception? e = ex; e != null; e = e.InnerException)
            parts.Add($"{e.GetType().Name}: {e.Message}");
        return string.Join(" <- ", parts);
    }

    private static Dictionary<string, string> ParseParams(IEnumerable<string> args)
    {
        var p = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var arg in args)
        {
            int eq = arg.IndexOf('=');
            if (eq <= 0)
                throw new ArgumentException($"expected key=value, got '{arg}'");
            p[arg[..eq]] = arg[(eq + 1)..];
        }

        return p;
    }

    private static string Get(Dictionary<string, string> p, string key, string fallback) =>
        p.TryGetValue(key, out var value) ? value : fallback;

    // ---------------------------------------------------------------- HTTP/1.1 over TCP, plain or TLS

    /// <summary>
    /// Hand-written HTTP/1.1 with "Connection: close" over a socket this code owns, so the bytes that crossed the
    /// socket are counted exactly (below TLS when TLS is on). One connection per request.
    /// </summary>
    private static void Http(Dictionary<string, string> p, LoadResult result)
    {
        string host = p["host"];
        string path = Get(p, "path", "/");
        bool tls = Get(p, "tls", "0") == "1";
        bool dualMode = Get(p, "dual", "0") == "1";
        int port = int.Parse(Get(p, "port", tls ? "443" : "80"));
        string method = Get(p, "method", "GET").ToUpperInvariant();
        long uploadBytes = long.Parse(Get(p, "bytes", "0"));
        int count = int.Parse(Get(p, "count", "1"));

        IPAddress ip = p.TryGetValue("ip", out var ipText)
            ? IPAddress.Parse(ipText)
            : System.Net.Dns.GetHostAddresses(host, AddressFamily.InterNetwork)[0];

        result.TransportExact = true;
        string? lastStatus = null;
        string? lastError = null;

        for (int i = 0; i < count; i++)
        {
            result.Requests++;
            try
            {
                lastStatus = HttpExchange(ip, port, host, tls, dualMode, method, path, uploadBytes, result);
            }
            catch (Exception ex)
            {
                // The counters already hold what this attempt moved through the socket, but the kernel may have
                // received bytes this code never read, so the figures stop being exact.
                result.Failures++;
                result.TransportExact = false;
                lastError = $"{ex.GetType().Name}: {ex.Message}";
            }
        }

        result.Notes = $"{(tls ? "https" : "http")} {method} x{count}, {(dualMode ? "dual-mode IPv6 socket to an IPv4 address" : "IPv4 socket")}, last status {lastStatus ?? "none"}"
                       + (lastError == null ? "" : $", last error {lastError}");

        if (result.Failures == count)
            throw new IOException($"every request failed; last error {lastError}");
    }

    private static string HttpExchange(IPAddress ip, int port, string host, bool tls, bool dualMode, string method,
        string path, long uploadBytes, LoadResult result)
    {
        Socket socket;
        EndPoint endPoint;
        if (dualMode)
        {
            // What a socket created without an address family does in .NET (and what HttpClient uses): an IPv6
            // socket that carries IPv4 through an IPv4-mapped address.
            socket = new Socket(AddressFamily.InterNetworkV6, SocketType.Stream, ProtocolType.Tcp) { DualMode = true };
            endPoint = new IPEndPoint(ip.MapToIPv6(), port);
        }
        else
        {
            socket = new Socket(ip.AddressFamily, SocketType.Stream, ProtocolType.Tcp);
            endPoint = new IPEndPoint(ip, port);
        }

        using (socket)
        {
            socket.SendTimeout = 60_000;
            socket.ReceiveTimeout = 60_000;
            socket.Connect(endPoint);

            using var network = new NetworkStream(socket, ownsSocket: false);
            var counting = new CountingStream(network);
            SslStream? ssl = null;

            try
            {
                Stream stream = counting;
                if (tls)
                {
                    ssl = new SslStream(counting, leaveInnerStreamOpen: true);
                    ssl.AuthenticateAsClient(host);
                    stream = ssl;
                }

                var head = new StringBuilder();
                head.Append($"{method} {path} HTTP/1.1\r\n");
                head.Append($"Host: {host}\r\n");
                head.Append($"User-Agent: {UserAgent}\r\n");
                head.Append("Accept: */*\r\n");
                head.Append("Connection: close\r\n");
                if (method == "POST")
                {
                    head.Append("Content-Type: application/octet-stream\r\n");
                    head.Append($"Content-Length: {uploadBytes}\r\n");
                }

                head.Append("\r\n");
                stream.Write(Encoding.ASCII.GetBytes(head.ToString()));

                if (method == "POST" && uploadBytes > 0)
                {
                    var chunk = new byte[64 * 1024];
                    Random.Shared.NextBytes(chunk);
                    long left = uploadBytes;
                    while (left > 0)
                    {
                        int n = (int)Math.Min(chunk.Length, left);
                        stream.Write(chunk, 0, n);
                        left -= n;
                    }

                    result.BodyUp += uploadBytes;
                }

                stream.Flush();

                // Read to the end of the connection. The first bytes are kept to find the status and the length.
                var buffer = new byte[128 * 1024];
                var firstBytes = new MemoryStream();
                long appBytes = 0;
                long headerLength = -1;
                long contentLength = -1;
                string status = "?";
                bool shortened = false;

                while (true)
                {
                    int n;
                    try
                    {
                        n = stream.Read(buffer, 0, buffer.Length);
                    }
                    catch (IOException) when (appBytes > 0)
                    {
                        // Closed without a TLS close_notify, or nothing more came after a complete body.
                        break;
                    }

                    if (n <= 0)
                        break;

                    appBytes += n;

                    if (headerLength < 0)
                    {
                        firstBytes.Write(buffer, 0, (int)Math.Min(n, Math.Max(0, 32 * 1024 - firstBytes.Length)));
                        (headerLength, contentLength, status) = ParseHead(firstBytes.GetBuffer(), (int)firstBytes.Length);
                    }

                    // After a complete body only the close remains; don't wait a minute for a server that keeps
                    // the connection open.
                    if (!shortened && headerLength >= 0 && contentLength >= 0 && appBytes >= headerLength + contentLength)
                    {
                        socket.ReceiveTimeout = 3_000;
                        shortened = true;
                    }
                }

                if (headerLength >= 0)
                    result.BodyDown += appBytes - headerLength;

                return status;
            }
            finally
            {
                result.TcpSent += counting.Written;
                result.TcpReceived += counting.BytesRead;
                ssl?.Dispose();
            }
        }
    }

    private static (long HeaderLength, long ContentLength, string Status) ParseHead(byte[] bytes, int length)
    {
        var text = Encoding.ASCII.GetString(bytes, 0, length);
        int end = text.IndexOf("\r\n\r\n", StringComparison.Ordinal);
        if (end < 0)
            return (-1, -1, "?");

        string status = "?";
        long contentLength = -1;
        foreach (var line in text[..end].Split("\r\n"))
        {
            if (line.StartsWith("HTTP/", StringComparison.Ordinal))
            {
                var parts = line.Split(' ');
                if (parts.Length > 1)
                    status = parts[1];
            }
            else if (line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase))
            {
                long.TryParse(line["Content-Length:".Length..].Trim(), out contentLength);
            }
        }

        return (end + 4, contentLength, status);
    }

    // ---------------------------------------------------------------- HTTP/3 (QUIC, UDP)

    /// <summary>
    /// HTTP/3 through HttpClient. Only the body size is known here; the UDP payload (QUIC framing and its
    /// acknowledgements) is not, so this run is compared against the kernel trace rather than an exact figure.
    /// </summary>
    private static async Task H3Async(Dictionary<string, string> p, LoadResult result)
    {
        string url = p["url"];
        long uploadBytes = long.Parse(Get(p, "bytes", "0"));

        using var handler = new SocketsHttpHandler { AutomaticDecompression = DecompressionMethods.None };
        using var client = new HttpClient(handler) { Timeout = TimeSpan.FromMinutes(5) };

        using var request = new HttpRequestMessage(uploadBytes > 0 ? HttpMethod.Post : HttpMethod.Get, url)
        {
            Version = HttpVersion.Version30,
            VersionPolicy = HttpVersionPolicy.RequestVersionExact,
        };
        request.Headers.UserAgent.ParseAdd(UserAgent);

        // A ranged request turns any large static file into a download of an exact size.
        if (p.TryGetValue("range", out var rangeText))
            request.Headers.Range = new System.Net.Http.Headers.RangeHeaderValue(0, long.Parse(rangeText) - 1);

        if (uploadBytes > 0)
        {
            var body = new byte[uploadBytes];
            Random.Shared.NextBytes(body);
            request.Content = new ByteArrayContent(body);
            request.Content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("application/octet-stream");
            result.BodyUp = uploadBytes;
        }

        result.Requests = 1;
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
        await using var stream = await response.Content.ReadAsStreamAsync();

        var buffer = new byte[128 * 1024];
        long total = 0;
        int n;
        while ((n = await stream.ReadAsync(buffer)) > 0)
            total += n;

        result.BodyDown = total;
        result.TransportExact = false;
        result.Notes = $"HTTP/{response.Version} status {(int)response.StatusCode}";

        if (response.Version.Major != 3)
            throw new IOException($"expected HTTP/3, got HTTP/{response.Version}");
    }

    // ---------------------------------------------------------------- DNS over UDP

    private static void Dns(Dictionary<string, string> p, LoadResult result)
    {
        var server = IPAddress.Parse(p["server"]);
        int count = int.Parse(Get(p, "count", "500"));
        bool connected = Get(p, "connected", "1") == "1";
        string name = Get(p, "name", "example.com");
        var remote = new IPEndPoint(server, 53);

        // "bind" picks which of the machine's own addresses the queries leave from. Such a socket stays unconnected,
        // because the answer may come from another of the server's addresses than the one that was asked.
        IPAddress? bind = p.TryGetValue("bind", out var bindText) ? IPAddress.Parse(bindText) : null;
        if (bind != null)
            connected = false;

        using var socket = new Socket(server.AddressFamily, SocketType.Dgram, ProtocolType.Udp);
        if (connected)
            socket.Connect(remote);
        else
            socket.Bind(new IPEndPoint(bind ?? (server.AddressFamily == AddressFamily.InterNetwork ? IPAddress.Any : IPAddress.IPv6Any), 0));

        socket.ReceiveTimeout = 1_000;
        var buffer = new byte[4096];
        EndPoint from = new IPEndPoint(server.AddressFamily == AddressFamily.InterNetwork ? IPAddress.Any : IPAddress.IPv6Any, 0);

        for (int i = 0; i < count; i++)
        {
            var query = BuildDnsQuery((ushort)(i + 1), name);
            result.Requests++;
            result.UdpSent += connected ? socket.Send(query) : socket.SendTo(query, remote);

            try
            {
                result.UdpReceived += connected ? socket.Receive(buffer) : socket.ReceiveFrom(buffer, ref from);
            }
            catch (SocketException)
            {
                result.Failures++;

                // Nothing answers: don't spend a second on each of the remaining queries.
                if (result.Failures == result.Requests && result.Requests >= 5)
                    break;
            }
        }

        // Answers that arrived after their timeout still reached this socket; count them too.
        socket.ReceiveTimeout = 1_500;
        try
        {
            while (true)
                result.UdpReceived += connected ? socket.Receive(buffer) : socket.ReceiveFrom(buffer, ref from);
        }
        catch (SocketException)
        {
        }

        result.TransportExact = true;
        result.Notes = $"{count} DNS A queries for {name} to a {(AddressBook.IsPrivateIp(server) ? "private" : "public")} "
                       + $"{(server.AddressFamily == AddressFamily.InterNetwork ? "IPv4" : "IPv6")} server, "
                       + $"{(connected ? "connected" : bind != null ? "unconnected, bound to one of the adapter's addresses" : "unconnected (wildcard-bound)")} socket, {result.Failures} unanswered";

        if (result.Failures == result.Requests)
            throw new IOException("no DNS query was answered");
    }

    private static byte[] BuildDnsQuery(ushort id, string name)
    {
        var bytes = new List<byte>
        {
            (byte)(id >> 8), (byte)id,
            0x01, 0x00, // recursion desired
            0x00, 0x01, // one question
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
        };

        foreach (var label in name.Split('.'))
        {
            bytes.Add((byte)label.Length);
            bytes.AddRange(Encoding.ASCII.GetBytes(label));
        }

        bytes.Add(0);
        bytes.AddRange(new byte[] { 0x00, 0x01, 0x00, 0x01 }); // type A, class IN
        return bytes.ToArray();
    }

    // ---------------------------------------------------------------- loopback TCP

    private static void Loopback(Dictionary<string, string> p, LoadResult result)
    {
        long bytes = long.Parse(Get(p, "bytes", "50000000"));

        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try
        {
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            var server = Task.Run(() =>
            {
                using var accepted = listener.AcceptSocket();
                var buffer = new byte[128 * 1024];
                long total = 0;
                int n;
                while ((n = accepted.Receive(buffer)) > 0)
                    total += n;
                return total;
            });

            using var client = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            client.Connect(IPAddress.Loopback, port);
            var chunk = new byte[64 * 1024];
            long left = bytes;
            while (left > 0)
            {
                int n = (int)Math.Min(chunk.Length, left);
                client.Send(chunk, 0, n, SocketFlags.None);
                left -= n;
            }

            client.Shutdown(SocketShutdown.Send);
            result.TcpSent = bytes;
            result.TcpReceived = server.GetAwaiter().GetResult();
        }
        finally
        {
            listener.Stop();
        }

        result.Requests = 1;
        result.TransportExact = true;
        result.LoopbackOnly = true;
        result.Notes = "one TCP connection to 127.0.0.1, both ends in this process";
    }

    // ---------------------------------------------------------------- ICMP

    private static void Icmp(Dictionary<string, string> p, LoadResult result)
    {
        var target = IPAddress.Parse(p["target"]);
        int count = int.Parse(Get(p, "count", "100"));
        int size = int.Parse(Get(p, "size", "1000"));

        using var ping = new Ping();
        var payload = new byte[size];
        for (int i = 0; i < count; i++)
        {
            result.Requests++;
            result.IcmpSent += size;
            try
            {
                var reply = ping.Send(target, 2_000, payload);
                if (reply.Status == IPStatus.Success)
                    result.IcmpReceived += reply.Buffer.Length;
                else
                    result.Failures++;
            }
            catch (PingException)
            {
                result.Failures++;
            }

            Thread.Sleep(40);
        }

        result.Notes = $"{count} echo requests with {size} payload bytes each, {result.Failures} without a reply";
    }
}

/// <summary>Counts every byte that passes through to the stream below it.</summary>
internal sealed class CountingStream(Stream inner) : Stream
{
    private long bytesRead;
    private long written;

    public long BytesRead => Interlocked.Read(ref bytesRead);
    public long Written => Interlocked.Read(ref written);

    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => true;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

    public override void Flush() => inner.Flush();
    public override Task FlushAsync(CancellationToken cancellationToken) => inner.FlushAsync(cancellationToken);

    public override int Read(byte[] buffer, int offset, int count)
    {
        int n = inner.Read(buffer, offset, count);
        Interlocked.Add(ref bytesRead, n);
        return n;
    }

    public override int Read(Span<byte> buffer)
    {
        int n = inner.Read(buffer);
        Interlocked.Add(ref bytesRead, n);
        return n;
    }

    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        int n = await inner.ReadAsync(buffer, cancellationToken);
        Interlocked.Add(ref bytesRead, n);
        return n;
    }

    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    public override void Write(byte[] buffer, int offset, int count)
    {
        inner.Write(buffer, offset, count);
        Interlocked.Add(ref written, count);
    }

    public override void Write(ReadOnlySpan<byte> buffer)
    {
        inner.Write(buffer);
        Interlocked.Add(ref written, buffer.Length);
    }

    public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
    {
        await inner.WriteAsync(buffer, cancellationToken);
        Interlocked.Add(ref written, buffer.Length);
    }

    public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
        WriteAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
}
