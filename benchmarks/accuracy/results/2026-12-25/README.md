# Accuracy benchmark results, 25 December 2026

Three runs of the [accuracy benchmark](../../README.md) on one Windows 11 laptop (build 26200) on Wi-Fi, against
the capture code of OpenNetMeter 0.17.0 (`main` at 653f5c9). Each run generates about 310 MB of traffic of known
size and reads OpenNetMeter, Windows' *Data usage* and the network adapter's counter over the same minutes.

This is the comparison promised in [issue #51](https://github.com/Ashfaaq18/OpenNetMeter/issues/51).

## Short answer

- **OpenNetMeter is exact for what it measures.** In every TCP and UDP test, in all three runs, the figure on
  screen and the figure in the database equalled the program's own count of the bytes it sent and received, to
  the byte.
- **Windows' Data usage measures something larger.** OpenNetMeter counts the data programs send and receive.
  Windows counts whole packets: the same data plus the headers around it, and the packets that carry no data at
  all (acknowledgements, connection setup). It also counts data that was lost and sent again, and traffic that
  is neither TCP nor UDP, such as ping.
- **So Windows shows more for the same traffic, never less.** How much more depends on the size of the packets:

  | Kind of traffic | Windows shows more than OpenNetMeter by |
  |---|---:|
  | Large download | about 1% |
  | Large upload | about 5%, and up to 26% on a poor link |
  | Many short connections | 34% received, 50% sent |
  | Small packets (DNS) | 2 to 3 times as much |

- **Over a whole run, everything on the machine together,** OpenNetMeter's total was 2.0% to 2.7% below the
  adapter's counter for received data and 8% to 20% below it for sent data. Windows' total was within 0.5%
  (received) and 6% (sent) of the adapter's counter.
- **The case in issue #51 is not explained.** There OpenNetMeter showed more than Windows (316 MB against
  204 MB). Nothing in these runs produces a difference in that direction. See [About issue #51](#about-issue-51).

## OpenNetMeter against the sender's own count

The load generator counts every byte it writes to and reads from its sockets. OpenNetMeter's row for that
program should show the same number. It did, in every test of every run:

| Traffic | Direction | Sender's count | OpenNetMeter, on screen | OpenNetMeter, database |
|---|---|---:|---:|---:|
| HTTP download, 25 MB | received | 25,001,509 | 25,001,509 | 25,001,509 |
| HTTPS download, 25 MB | received | 25,040,523 | 25,040,523 | 25,040,523 |
| HTTP upload, 25 MB | sent | 25,000,185 | 25,000,185 | 25,000,185 |
| HTTPS upload, 25 MB | sent | 25,034,306 | 25,034,306 | 25,034,306 |
| HTTP download through a dual-mode socket | received | 25,001,506 | 25,001,506 | 25,001,506 |
| 150 short HTTPS connections | received | 292,647 | 292,647 | 292,647 |
| | sent | 138,795 | 138,795 | 138,795 |
| 1,000 DNS queries to a public server | received | 61,000 | 61,000 | 61,000 |
| | sent | 29,000 | 29,000 | 29,000 |
| 1,000 DNS queries to the router | received | 45,016 | 45,016 | 45,016 |
| | sent | 29,000 | 29,000 | 29,000 |
| 100 HTTP requests to the router | received | 168,200 | 168,200 | 168,200 |
| | sent | 10,500 | 10,500 | 10,500 |

The figures are from run 3. In the other runs the downloads differ by a few bytes, as the servers' response
headers do, and the three columns agree in the same way.

For two tests the sender cannot know the exact count, so OpenNetMeter is compared with an independent kernel
trace of the same traffic instead. It matched that to the byte as well: 25,537,297 bytes received for a 25 MB
download over HTTP/3, and 20,151,784 bytes received by 20 short runs of `curl.exe`.

Three more checks came out clean in every run:

- After capture stopped, the total handed to the screen equalled the total in the database
  (run 3: 203,785,890 bytes received, 102,524,739 sent).
- No kernel events were lost.
- A download through a dual-mode socket and DNS queries from an unconnected socket, two cases where the kernel
  could report an unexpected local address, were counted in full.

## Windows against the same traffic

Windows' per-app figure for the same program, over the same minute:

| Traffic | Direction | OpenNetMeter (= sender) | Windows | Windows shows more by (all runs) |
|---|---|---:|---:|---:|
| HTTP download, 25 MB | received | 25,001,509 | 25,209,529 | 0.75% to 1.08% |
| HTTPS download, 25 MB | received | 25,040,523 | 25,206,291 | 0.66% to 1.03% |
| HTTP upload, 25 MB | sent | 25,000,185 | 26,596,593 | 5.14% to 6.39%, and 26.30% once |
| HTTPS upload, 25 MB | sent | 25,034,306 | 26,862,434 | 5.15% to 7.30%, and 18.94% once |
| HTTP/3 download, 25 MB | received | 25,537,297 | 26,798,617 | 4.94% |
| 20 runs of `curl.exe`, 1 MB each | received | 20,151,784 | 20,351,872 | 0.98% to 1.00% |
| 150 short HTTPS connections | received | 292,647 | 394,077 | 34% to 35% |
| | sent | 138,795 | 206,655 | 49% to 50% |
| 100 HTTP requests to the router | received | 168,200 | 206,078 | 23% |
| | sent | 10,500 | 39,372 | 274% to 277% |
| 1,000 DNS queries to a public server | received | 61,000 | 121,000 | 98% |
| | sent | 29,000 | 89,000 | 207% |
| 1,000 DNS queries to the router | received | 45,016 | 105,016 | 133% |
| | sent | 29,000 | 89,000 | 207% |

The quiet direction of a large transfer shows the difference most plainly. During a 25 MB download the program
sends one small request: 135 bytes over HTTP. OpenNetMeter shows 135 bytes sent. Windows shows 184,000 to
266,000 bytes sent, because every acknowledgement the machine sends back while downloading is a packet.

### The rule behind Windows' figures

Windows' extra bytes follow one rule in every test: **a fixed amount for each packet, whether or not the packet
carries data.**

| Packet | Windows adds | Checked on |
|---|---:|---|
| UDP over IPv4 | 60 bytes | 1,000 queries and 1,000 answers: exactly 60,000 more each way, in all nine DNS tests. HTTP/3 downloads: 1,260,360 to 1,261,320 more, 60 times a whole number in all six (21,006 to 21,022) |
| UDP over IPv6 | 80 bytes | 500 queries and 500 answers: exactly 40,000 more each way, in all three runs |
| TCP over IPv4 | 72 bytes | 25 MB uploads: 1,286,136 to 1,292,328 more, which is 72 times a whole number of packets (17,863 to 17,949), in five uploads out of twelve |

The amounts are the packet's headers: 20 bytes of IPv4 header (40 for IPv6), 8 of UDP header (20 for TCP), and
32 more. The 32 matches the header of a Wi-Fi frame, so it is probably different on Ethernet; that part is an
inference, the totals are measured.

The other seven uploads are the ones where data was lost on the way and sent again. Windows counts the repeats;
OpenNetMeter showed the amount the program sent, 25,000,185 or 25,034,306 bytes, every time. Runs 2 and 3
recorded how many segments the network stack sent again, and Windows' surplus over the rule matches that number
of full packets (about 1,470 bytes each, as Windows counts them):

| Upload | Windows shows more by | Segments sent again (network stack, whole machine) | Windows' surplus over the rule, in full packets (about) |
|---|---:|---:|---:|
| Run 2, HTTP, first | 5.69% | 96 | 91 |
| Run 2, HTTP, second | 5.81% | 114 | 111 |
| Run 3, HTTPS, second | 6.07% | 158 | 156 |
| Run 3, HTTP, first | 6.39% | 223 | 209 |
| Run 3, HTTPS, first | 7.30% | 367 | 366 |
| Run 3, HTTP, second | 26.30% | 3,625 | 3,592 |

The seventh, 18.94% in run 1, was made before those counters were recorded; the adapter sent 3.4 MB more than
in a clean upload.

The rule also explains the 1% on downloads against the 5% on uploads. The adapter merges incoming packets
before handing them on: a 25 MB download reached the network stack as about 4,000 segments, while a 25 MB upload
left as about 18,000. Fewer packets, fewer headers counted.

## The whole machine

Everything that crossed the adapter during a run, the benchmark's traffic and the machine's own background
traffic together. Only the windows with *Monitor these networks* on *Both* are added up (the two that test the
other settings drop traffic on purpose).

| Run | Direction | OpenNetMeter | Adapter counter | Windows, all apps | ONM vs adapter | ONM vs Windows | Windows vs adapter |
|---|---|---:|---:|---:|---:|---:|---:|
| 1 | received | 198,150,776 | 203,221,547 | 203,393,926 | -2.50% | -2.58% | +0.08% |
| | sent | 101,895,180 | 111,241,656 | 113,027,018 | -8.40% | -9.85% | +1.60% |
| 2 | received | 1,563,871,050 | 1,595,763,914 | 1,602,462,926 | -2.00% | -2.41% | +0.42% |
| | sent | 107,387,256 | 134,519,183 | 141,965,913 | -20.17% | -24.36% | +5.54% |
| 3 | received | 198,635,341 | 204,226,992 | 204,582,498 | -2.74% | -2.91% | +0.17% |
| | sent | 102,396,648 | 114,755,846 | 116,592,165 | -10.77% | -12.18% | +1.60% |

Run 2 is larger because another program on the machine started a download of about 1.4 GB halfway through. That
is also why its "sent" gap is wider: while it downloaded, the machine sent about 2 MB a minute in the other
direction, nearly all of it packets without data, which the adapter and Windows count and OpenNetMeter does not.
In runs 1 and 3 the "sent" gap is mostly the uploads: the headers of about 18,000 packets each, and the data they
had to send again.

Windows also reports one figure for the connection as a whole. In run 3 it was 1.0% above the adapter's counter
for received data and 1.8% above for sent data.

In single windows, OpenNetMeter against the adapter's counter, for the direction the transfer went:

| Traffic | OpenNetMeter vs adapter | Windows (all apps) vs adapter |
|---|---:|---:|
| HTTP or HTTPS download, 25 MB | -0.8% to -1.2% | -0.1% to +0.1% |
| HTTP or HTTPS upload, 25 MB | -3.8% to -5.7%, and -14.9% and -19.9% in the two with the most data sent again | +1.2% |
| HTTP/3 download, 25 MB | -2.8% to -3.5% | +1.4% to +2.1% |

What the kernel trace shows OpenNetMeter skipped, other than headers and empty packets, was small: 50,000 to
90,000 bytes received per run on the adapter's other addresses (see below; 22,500 of them the benchmark's own
test), and multicast traffic from other devices on the network.

## What OpenNetMeter does not count

| Traffic | Sent by the benchmark | OpenNetMeter | Windows |
|---|---|---:|---:|
| Ping (ICMP): 150 requests of 1,000 bytes and their replies | 150,000 bytes each way | 0 | about 160,000 each way, under its "System" entry |
| Loopback: 50 MB over TCP to 127.0.0.1 | 50,000,000 bytes each way | 0 | 0 |
| DNS to the router's IPv6 link-local address | 22,500 received, 14,500 sent | 0 | 62,500 received, 54,500 sent |
| DNS from the adapter's second IPv6 address | 145 sent | 0 | 545 sent |
| The same from the IPv6 address OpenNetMeter tracks | 145 sent | 145 | 545 sent |
| *Monitor these networks* = Public: internet download plus LAN DNS | 5,014,812 received, 8,834 sent | 5,001,296 received, 134 sent (the download only) | 5,065,878 received, 57,302 sent |
| *Monitor these networks* = Private: the same | 5,014,792 received, 8,834 sent | 13,500 received, 8,700 sent (the DNS only) | 5,073,272 received, 66,218 sent |

Ping is neither TCP nor UDP, and OpenNetMeter listens to TCP and UDP events only. Loopback never reaches a
network, and neither meter counts it. The two settings kept exactly the traffic they should, to the byte.

The IPv6 rows show a limit of the app. OpenNetMeter recognises its own traffic by one IPv4 and one IPv6 address
of the adapter. An adapter has several IPv6 addresses (here two public ones and a link-local one), and traffic
that uses one of the others is not counted. On this network that was only LAN traffic, and little of it. The
router answered none of the queries sent from the two public addresses, which is why those rows are so small:
five queries each, sent and given up on. This limit has been removed since these runs; see the next section.

Windows counts traffic to the router and other LAN addresses like any other. Its Data usage is not limited to
internet traffic.

## Found in the app along the way

Three faults showed up in the runs. All three were fixed afterwards, and a shorter fourth run with the fixed code,
[after-fixes](after-fixes/report.md), repeated the tests that had shown them. Every table above is from before
the fixes.

1. **One address per IP version.** As above: traffic from any other address of the adapter was dropped. It
   matters most with IPv6, where an adapter always has several addresses.
   *Fixed:* OpenNetMeter now matches packets against every address of the adapter. In the run after the fix it
   counted the DNS traffic to the router's link-local address in full (22,500 received and 14,500 sent, the
   sender's own count, where it had shown 0) and the 145 bytes sent from each of the two public IPv6 addresses
   (before, from one of them only). This network has no working public IPv6, so the effect on internet traffic
   could not be measured, before or after.
2. **Multicast and broadcast counted as "Public".** Discovery traffic the machine sends to the LAN (to multicast
   addresses and to broadcast addresses) was classed as public, so the *Public* setting included it. It came to
   31,000 to 67,000 bytes received and 27,000 to 36,000 sent per run.
   *Fixed:* it now counts as private. In the run after the fix, with the setting on *Public*, OpenNetMeter's total
   for the minute was exactly the public traffic in the kernel trace (5,001,987 received, 348 sent). The 1,360
   bytes received and 1,020 sent as multicast in that minute were left out.
3. **A program's last bytes went to "System" when it exited.** Of 20 runs of `curl.exe`, each lasting about 0.2
   seconds, every received byte was credited to `curl`. Of the 14,160 bytes sent, 480 (24 per process) went to
   "System". They are the last bytes each process sends, and Windows reports them after the process has ended,
   when the trace no longer has a name for it. The same in every run.
   *Fixed:* OpenNetMeter remembers the names of processes that have just ended. In the run after the fix all
   14,160 bytes were credited to `curl`, on screen and in the database.

## About issue #51

The report: OpenNetMeter showed 175 MB downloaded and 141 MB uploaded, 316 MB together, where Windows showed
204 MB, with *Monitor these networks* on its default, *Both*.

What these runs say about it:

- The direction is the opposite of everything measured here. On identical traffic Windows showed more than
  OpenNetMeter every time, per program and for the whole machine.
- The explanation suggested in the issue, that Windows leaves out traffic inside the local network while
  OpenNetMeter on *Both* includes it, does not hold on this machine: Windows counted traffic to the router in
  full. Traffic between programs on the same machine (loopback) is counted by neither.
- The other comparison in the issue, with .NET's `IPv4InterfaceStatistics`, is the adapter counter of these
  runs. OpenNetMeter is expected to be below it, by the amounts in the tables above.

What could still produce the reported difference, none of it tested here:

- The two figures covering different periods or different networks. Windows keeps a separate total for each
  network and shows the last 30 days; OpenNetMeter shows its current session or a range of dates.
- A VPN or a second adapter, where the same data can pass through two interfaces.
- The version of the time (0.9.0, June 2022). Its packet filter worked the same way as today's, but it was not
  run here.

## Limits

- One machine, one Wi-Fi adapter, one network, three runs of about half an hour in one night. Ethernet, VPNs,
  mobile broadband and networks with public IPv6 were not measured.
- The machine was not idle. Background traffic is in every whole-machine figure, and the per-program figures
  are the precise ones.
- Whole-machine figures for a single minute are rough: the meters are not read at the same instant, so a second
  or two of background traffic can land in the neighbouring minute. Totals over a run do not have that problem.
- Windows keeps its minute-by-minute figures only briefly. Runs 1 and 2 asked for them at the end of the run.
  By the end of run 2, Windows had dropped the connection's series for the run's first five minutes; its per-app
  figures were still complete. Run 3 asked 200 seconds after each minute instead and has every figure. Run 1 has
  no network stack counters, which were added after it.

## Files

Each run's folder holds `report.md` (every table), `results.json` (every number) and `run-log.txt`.

| Run | Time | |
|---|---|---|
| [run-1](run-1/report.md) | 01:54 to 02:21 | |
| [run-2](run-2/report.md) | 02:27 to 02:57 | A 1.4 GB download by another program runs through the second half |
| [run-3](run-3/report.md) | 03:18 to 03:48 | The most complete: Windows asked during the run, network stack counters recorded |
| [after-fixes](after-fixes/report.md) | 21:13 to 21:22 | Seven of the tests only, with the three faults above fixed |
