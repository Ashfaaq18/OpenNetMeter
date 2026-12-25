# Accuracy benchmark

How close is the usage OpenNetMeter shows to what actually crossed the network, and why does it differ from the
figure on Windows' own *Data usage* page? This benchmark answers both by generating traffic of a known size and
reading five meters over the same minutes.

Results: [results/2026-12-25](results/2026-12-25/README.md).

## What is compared

| Meter | What it is |
|---|---|
| **Sender's count** | The load generator's own count of the bytes it wrote to and read from its sockets. For TCP and UDP this is exact, and it is the reference. |
| **OpenNetMeter** | The app's real capture pipeline (`NetworkProcess` and `WindowsNetworkCaptureService`), run without the window. Both of its outputs are read: the per-second figures the screen shows, and the database behind the History tab. |
| **Kernel trace** | A second, independent ETW session over the same kernel TCP/UDP events the app listens to. It keeps what the app discards (process id, protocol, IP version, and why a packet would be skipped), so a difference can be traced to its cause. |
| **Adapter counter** | The network adapter's byte counter (`GetIfEntry2`, what `Get-NetAdapterStatistics` and .NET's `IPv4InterfaceStatistics` report). |
| **Windows data usage** | The figures behind *Settings > Network & internet > Data usage*, read through the same public API (`ConnectionProfile.GetAttributedNetworkUsageAsync` per app, `GetNetworkUsageAsync` for the connection). |

The network stack's TCP and UDP counters (the figures behind `netstat -s`) are recorded as well, for the number of
segments and retransmissions.

## Scenarios

Each scenario gets its own window of whole minutes, because Windows only reports usage per minute. The load runs
at the start of the window, in a separate process, and the rest of the minute lets every meter catch up.

| Scenario | Traffic |
|---|---|
| `idle-start`, `idle-end` | None generated: the machine's own background traffic |
| `tcp-http-download`, `tcp-https-download` | 25 MB download over plain HTTP and over HTTPS (twice each) |
| `tcp-http-upload`, `tcp-https-upload` | 25 MB upload over plain HTTP and over HTTPS (twice each) |
| `udp-http3-download` | 25 MB download over HTTP/3, which is QUIC over UDP (twice) |
| `tcp-dual-mode-socket-download` | 25 MB download through a dual-mode IPv6 socket carrying IPv4 (the default socket in .NET) |
| `tcp-many-short-connections` | 150 small HTTPS requests, a new connection each |
| `udp-dns-public-connected`, `-unconnected` | 1,000 DNS queries to a public server, from a connected and from a wildcard-bound socket |
| `udp-dns-private`, `tcp-http-private` | DNS queries and HTTP requests to the router, a private address |
| `udp-dns-ipv6-last-address`, `-other-address`, `-link-local` | DNS queries to the router over IPv6, leaving from each of the adapter's own IPv6 addresses in turn |
| `loopback-tcp` | 50 MB over TCP to 127.0.0.1 |
| `icmp-ping` | 150 pings of 1,000 bytes |
| `short-lived-processes` | 20 runs of `curl.exe`, each downloading 1 MB and exiting |
| `setting-public-only`, `setting-private-only` | An internet download plus LAN DNS queries, with *Monitor these networks* on Public, then on Private |

Scenarios that need something the network does not have (a router that answers DNS, IPv6) are left out and the
report says so.

## Running it

From an elevated shell (an ETW kernel session needs administrator rights):

```powershell
dotnet build tools\OpenNetMeter.AccuracyBenchmark -c Release
tools\OpenNetMeter.AccuracyBenchmark\bin\Release\net11.0-windows10.0.19041.0\OpenNetMeter.AccuracyBenchmark.exe run --out <folder>
```

A full run takes about 30 minutes and moves about 310 MB. It writes `results.json` (every number), `report.md`
(the same numbers as tables) and `run-log.txt` to the folder.

| Command | Does |
|---|---|
| `run --out <folder>` | The full run |
| `run --only upload,icmp` | Only the scenarios whose name contains one of the words, plus the idle windows |
| `run --bulk-bytes <n>`, `--reps <n>` | Size of the bulk transfers (default 25,000,000) and how often each is repeated (default 2) |
| `run --settle <s>` | How many seconds after a window ends Windows is asked for its figures of that window (default 200) |
| `run --quick` | A two-minute smoke test: small transfers and 20-second windows. Its Windows figures mean nothing, since Windows reports per minute |
| `windows <results.json>` | Asks Windows for its per-app figures again and rewrites the report, to check that they had settled. Only useful within a few minutes of the run (see below) |
| `report <results.json>` | Rewrites `report.md` from `results.json` |

The run is safe next to an installed OpenNetMeter. The app's settings and database go to a folder inside the
output folder, never to the real ones, and the two ETW sessions have their own names
(`OpenNetMeter-Benchmark-App` and `OpenNetMeter-Benchmark-Raw`), so a running OpenNetMeter keeps its session. If a
run is killed, remove what it left behind with `logman stop OpenNetMeter-Benchmark-App -ets` and the same for
`-Raw`.

The traffic goes to public endpoints: Cloudflare's speed test (`speed.cloudflare.com`) for the HTTP and HTTPS
transfers, a static file on `dl.google.com` for HTTP/3, `1.1.1.1` for DNS and pings, and the local router. Every
request carries the user agent `onm-accuracy-benchmark` and nothing about the machine.

## Reading the report

`report.md` has two kinds of table.

**Benchmark traffic only** compares the meters on the traffic the benchmark generated, by its own process. This
is the precise comparison: the sender's count is exact, and nothing else on the machine is in it.

**Whole machine** compares the meters on everything that crossed the adapter in each window, background traffic
included. Here the meters are not read at the same instant. The app hands traffic over once a second, ETW
delivers events up to a second late, and so a second or two of background traffic can land in the neighbouring
window. That shows up as a large percentage in a quiet window and means nothing; the Total row is free of it.

Four things about Windows' figures are worth knowing before reading them:

- Windows' per-minute series for the connection runs one minute behind its per-app figures and every other meter.
  A transfer made during the minute starting 02:00 appears in the entry for 02:01. The report moves the series
  back by that minute, and prints it unmoved at the end, next to the adapter's counter, so the lag can be seen.
- The last entry Windows returns for a range of minutes also holds the usage of the minute after the range. The
  benchmark asks for one minute more than it needs and drops that entry.
- Windows does not keep its minute-by-minute detail. In the first runs, the per-minute series and then the per-app
  figures for a window came back as zero once the window was about half an hour old, while the hourly totals
  still held the traffic. So the benchmark asks Windows about each window 200 seconds after it ends, during the
  run, and a later `windows` query can only confirm figures that are a few minutes old.
- The kernel raises one receive event per listening socket for a multicast or broadcast packet. The trace's
  "all non-loopback" column therefore counts such a packet several times and can exceed the adapter's counter.

## Limits

- The reference is exact for TCP and UDP only. For HTTP/3 the sender knows the size of the file, not the size of
  the QUIC packets that carried it, so those rows are compared against the kernel trace.
- The adapter's counter is not a perfect measure of the wire either. On the test machine a 25 MB download reached
  the network stack as about 4,000 TCP segments, where the sender must have sent about 17,000 packets: the adapter
  merges received packets before it counts them, so the header bytes in its counter are fewer than the real ones.
- One run describes one machine, one adapter and one network. VPNs, Ethernet, mobile broadband and public IPv6
  behave differently enough to deserve their own runs.
