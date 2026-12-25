# OpenNetMeter accuracy benchmark: numbers

- Run: 2026-12-25 21:12 to 21:25 (local time), OpenNetMeter 0.17.0 capture pipeline
- System: Microsoft Windows 10.0.26200; adapter: Realtek 8922AE WiFi 7 PCI-E NIC (Wireless80211)
- Addresses: the app tracks 1 of the adapter's 1 IPv4 addresses (private) and 3 of its 3 IPv6 addresses (1 of them link-local)
- Bulk transfer size: 25,000,000 bytes; windows aligned to 60 s
- Private (LAN) DNS server answering: True; router serving HTTP on port 80: True; router answering DNS on its IPv6 link-local address: True; public IPv6 reachable: False
- This network has no working public IPv6, so traffic to the internet over IPv6 could not be measured.

All figures are bytes. "Kernel trace" is an independent ETW session over the same TCP/UDP events the app uses.

## Benchmark traffic only: received (download)

The traffic the benchmark generated, by its own process. "Counted by the sender" is the TCP/UDP payload the load generator moved, exact where marked. "ONM" is the app's row for the benchmark's programs.

| Window | Counted by the sender | Exact | Kernel trace | Kernel, kept by the app's filter | ONM | ONM database | ONM vs sender | ONM vs kernel kept | Windows (per app) | Windows vs sender |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| udp-dns-private | 45,000 | yes | 45,000 | 45,000 | 45,000 | 45,000 | 0.00% | 0.00% | 105,000 | +133.33% |
| udp-dns-ipv6-last-address | 0 | no | 0 | 0 | 0 | 0 | = | = | 0 | = |
| udp-dns-ipv6-other-address | 0 | no | 0 | 0 | 0 | 0 | = | = | 0 | = |
| udp-dns-ipv6-link-local | 22,500 | yes | 22,500 | 22,500 | 22,500 | 22,500 | 0.00% | 0.00% | 62,500 | +177.78% |
| short-lived-processes | n/a |  | 20,151,711 | 20,151,711 | 20,151,711 | 20,151,711 |  | 0.00% | 20,276,696 |  |
| setting-public-only | 5,014,749 | yes | 5,014,749 | 5,001,294 | 5,001,294 | 5,001,294 | -0.27% | 0.00% | 5,063,113 | +0.96% |
| setting-private-only | 5,014,794 | yes | 5,014,794 | 13,500 | 13,500 | 13,500 | -99.73% | 0.00% | 5,045,330 | +0.61% |

## Benchmark traffic only: sent (upload)

The traffic the benchmark generated, by its own process. "Counted by the sender" is the TCP/UDP payload the load generator moved, exact where marked. "ONM" is the app's row for the benchmark's programs.

| Window | Counted by the sender | Exact | Kernel trace | Kernel, kept by the app's filter | ONM | ONM database | ONM vs sender | ONM vs kernel kept | Windows (per app) | Windows vs sender |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| udp-dns-private | 29,000 | yes | 29,000 | 29,000 | 29,000 | 29,000 | 0.00% | 0.00% | 89,000 | +206.90% |
| udp-dns-ipv6-last-address | 145 | no | 145 | 145 | 145 | 145 | 0.00% | 0.00% | 545 | +275.86% |
| udp-dns-ipv6-other-address | 145 | no | 145 | 145 | 145 | 145 | 0.00% | 0.00% | 545 | +275.86% |
| udp-dns-ipv6-link-local | 14,500 | yes | 14,500 | 14,500 | 14,500 | 14,500 | 0.00% | 0.00% | 54,500 | +275.86% |
| short-lived-processes | n/a |  | 14,160 | 14,160 | 14,160 | 14,160 |  | 0.00% | 92,964 |  |
| setting-public-only | 8,834 | yes | 8,834 | 134 | 134 | 134 | -98.48% | 0.00% | 54,710 | +519.31% |
| setting-private-only | 8,834 | yes | 8,834 | 8,700 | 8,700 | 8,700 | -1.52% | 0.00% | 34,262 | +287.84% |

## Whole machine: received

Everything on the monitored adapter during each window, benchmark and background together. "Adapter" is the interface byte counter. "Windows (connection)" comes from Windows' per-minute series, moved back by the minute it runs late. The meters do not read at the same instant, so a second or two of background traffic can land in a neighbouring window; the Total row is free of that.

| Window | Setting | ONM (all processes) | Kernel, kept by the app's filter | Kernel, all non-loopback | Adapter counter | Windows (connection) | Windows (sum of apps) | ONM vs adapter | Windows apps vs adapter | ONM vs Windows apps |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| idle-start | Both | 19,700 | 19,700 | 70,272 | 113,526 | 136,998 | 30,369 | -82.65% | -73.25% | -35.13% |
| udp-dns-private | Both | 61,296 | 61,296 | 106,968 | 208,869 | 249,549 | 133,184 | -70.65% | -36.24% | -53.98% |
| udp-dns-ipv6-last-address | Both | 204,641 | 204,641 | 240,541 | 308,662 | 333,622 | 221,667 | -33.70% | -28.18% | -7.68% |
| udp-dns-ipv6-other-address | Both | 22,120 | 22,120 | 53,704 | 110,288 | 132,344 | 32,950 | -79.94% | -70.12% | -32.87% |
| udp-dns-ipv6-link-local | Both | 35,824 | 35,824 | 63,156 | 154,121 | 186,773 | 81,566 | -76.76% | -47.08% | -56.08% |
| short-lived-processes | Both | 20,165,341 | 20,165,341 | 20,208,613 | 20,355,034 | 20,408,228 | 20,302,224 | -0.93% | -0.26% | -0.67% |
| setting-public-only | Public | 5,001,987 | 5,001,987 | 5,059,400 | 5,148,099 | 5,182,259 | 5,079,384 | -2.84% | -1.33% | -1.52% |
| setting-private-only | Private | 19,479 | 19,654 | 5,146,569 | 5,217,883 | 5,248,177 | 5,155,768 | -99.63% | -1.19% | -99.62% |
| idle-end | Both | 13,589 | 13,589 | 110,749 | 115,118 | 137,690 | 19,872 | -88.20% | -82.74% | -31.62% |
| **Total** |  | 25,543,977 | 25,544,152 | 31,059,972 | 31,731,600 | 32,015,640 | 31,056,984 | -19.50% | -2.13% | -17.75% |

## Whole machine: sent

Everything on the monitored adapter during each window, benchmark and background together. "Adapter" is the interface byte counter. "Windows (connection)" comes from Windows' per-minute series, moved back by the minute it runs late. The meters do not read at the same instant, so a second or two of background traffic can land in a neighbouring window; the Total row is free of that.

| Window | Setting | ONM (all processes) | Kernel, kept by the app's filter | Kernel, all non-loopback | Adapter counter | Windows (connection) | Windows (sum of apps) | ONM vs adapter | Windows apps vs adapter | ONM vs Windows apps |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| idle-start | Both | 68,682 | 68,682 | 68,682 | 85,520 | 91,693 | 86,909 | -19.69% | +1.62% | -20.97% |
| udp-dns-private | Both | 42,880 | 42,880 | 42,880 | 98,591 | 121,614 | 116,890 | -56.51% | +18.56% | -63.32% |
| udp-dns-ipv6-last-address | Both | 62,182 | 62,182 | 62,182 | 87,771 | 95,474 | 89,114 | -29.15% | +1.53% | -30.22% |
| udp-dns-ipv6-other-address | Both | 27,023 | 27,023 | 27,023 | 40,159 | 45,002 | 40,674 | -32.71% | +1.28% | -33.56% |
| udp-dns-ipv6-link-local | Both | 25,965 | 25,965 | 25,965 | 71,146 | 84,874 | 79,014 | -63.50% | +11.06% | -67.14% |
| short-lived-processes | Both | 28,268 | 28,268 | 28,268 | 101,973 | 127,143 | 120,807 | -72.28% | +18.47% | -76.60% |
| setting-public-only | Public | 348 | 348 | 19,993 | 65,307 | 81,939 | 76,475 | -99.47% | +17.10% | -99.54% |
| setting-private-only | Private | 19,463 | 20,062 | 29,304 | 63,551 | 76,187 | 71,323 | -69.37% | +12.23% | -72.71% |
| idle-end | Both | 14,577 | 14,577 | 14,577 | 27,346 | 32,008 | 26,924 | -46.69% | -1.54% | -45.86% |
| **Total** |  | 289,388 | 289,987 | 318,874 | 641,364 | 755,934 | 708,130 | -54.88% | +10.41% | -59.13% |

## Network stack counters

TCP segments and UDP datagrams the Windows network stack handled in each window (whole machine, loopback included), with the benchmark's payload next to them.

| Window | TCP segments received | TCP segments sent | of which sent again | UDP datagrams received | UDP datagrams sent | Adapter packets in | Adapter packets out | Benchmark payload received | Benchmark payload sent |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| idle-start | 185 | 119 | 0 | 269 | 48 | 1,304 | 308 | 0 | 0 |
| udp-dns-private | 141 | 76 | 0 | 1,309 | 1,053 | 2,260 | 1,274 | 45,000 | 29,000 |
| udp-dns-ipv6-last-address | 266 | 222 | 0 | 270 | 76 | 1,400 | 407 | 0 | 145 |
| udp-dns-ipv6-other-address | 135 | 91 | 0 | 228 | 54 | 1,212 | 257 | 0 | 145 |
| udp-dns-ipv6-link-local | 130 | 77 | 0 | 719 | 559 | 1,822 | 776 | 22,500 | 14,500 |
| short-lived-processes | 1,827 | 1,193 | 0 | 259 | 58 | 2,973 | 1,384 | 20,151,711 | 14,160 |
| setting-public-only | 515 | 450 | 0 | 554 | 355 | 1,872 | 928 | 5,014,749 | 8,834 |
| setting-private-only | 319 | 202 | 2 | 502 | 358 | 1,683 | 694 | 5,014,794 | 8,834 |
| idle-end | 121 | 72 | 0 | 479 | 55 | 1,254 | 257 | 0 | 0 |

## Windows' own entries

What Windows attributes to its "System" entry and to its entry without a name, next to the benchmark's programs.

| Window | Benchmark programs: received | sent | System: received | sent | No name: received | sent | All other apps: received | sent |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| idle-start | 0 | 0 | 4,450 | 8,985 | 679 | 332 | 25,240 | 77,592 |
| udp-dns-private | 105,000 | 89,000 | 4,880 | 10,070 | 888 | 439 | 22,416 | 17,381 |
| udp-dns-ipv6-last-address | 0 | 545 | 5,100 | 10,504 | 1,485 | 746 | 215,082 | 77,319 |
| udp-dns-ipv6-other-address | 0 | 545 | 4,340 | 8,680 | 1,331 | 586 | 27,279 | 30,863 |
| udp-dns-ipv6-link-local | 62,500 | 54,500 | 5,268 | 10,938 | 144 | 112 | 13,654 | 13,464 |
| short-lived-processes | 20,276,696 | 92,964 | 5,700 | 11,806 | 893 | 503 | 18,935 | 15,534 |
| setting-public-only | 5,063,113 | 54,710 | 4,880 | 10,070 | 144 | 112 | 11,247 | 11,583 |
| setting-private-only | 5,045,330 | 34,262 | 5,480 | 11,372 | 378 | 302 | 104,580 | 25,387 |
| idle-end | 0 | 0 | 5,040 | 10,504 | 378 | 302 | 14,454 | 16,118 |

## Kernel trace by category, whole run

How the app's filter sorts every TCP/UDP event: "counted" is kept with the setting on Both (the suffix is the half the Private or Public setting keeps), "skipped" is dropped, with the reason.

| Category | Protocol | IP | Received | Sent | Receive events | Send events |
|---|---:|---:|---:|---:|---:|---:|
| counted:multicast-as-private | UDP | IPv4 | 2,720 | 4,080 | 32 | 28 |
| counted:multicast-as-private | UDP | IPv6 | 2,720 | 680 | 32 | 8 |
| counted:private | TCP | IPv4 | 25,664 | 25,272 | 216 | 216 |
| counted:private | UDP | IPv4 | 127,640 | 115,717 | 2,152 | 2,073 |
| counted:private | UDP | IPv6 | 22,500 | 14,790 | 500 | 510 |
| counted:public | TCP | IPv4 | 30,480,160 | 158,335 | 1,418 | 201 |
| skipped:loopback | TCP | IPv4 | 540 | 540 | 12 | 12 |
| skipped:multicast-or-broadcast-received | UDP | IPv4 | 202,236 | 0 | 896 | 0 |
| skipped:multicast-or-broadcast-received | UDP | IPv6 | 196,332 | 0 | 832 | 0 |

## Benchmark traffic by category, per window

| Window | Category | Protocol | IP | Received | Sent | Receive events | Send events |
|---|---:|---:|---:|---:|---:|---:|---:|
| udp-dns-private | counted:private | UDP | IPv4 | 45,000 | 29,000 | 1,000 | 1,000 |
| udp-dns-ipv6-last-address | counted:private | UDP | IPv6 | 0 | 145 | 0 | 5 |
| udp-dns-ipv6-other-address | counted:private | UDP | IPv6 | 0 | 145 | 0 | 5 |
| udp-dns-ipv6-link-local | counted:private | UDP | IPv6 | 22,500 | 14,500 | 500 | 500 |
| short-lived-processes | counted:public | TCP | IPv4 | 20,151,711 | 14,160 | 1,020 | 80 |
| setting-public-only | counted:private | UDP | IPv4 | 13,455 | 8,700 | 299 | 300 |
| setting-public-only | counted:public | TCP | IPv4 | 5,001,294 | 134 | 145 | 1 |
| setting-private-only | counted:private | UDP | IPv4 | 13,500 | 8,700 | 300 | 300 |
| setting-private-only | counted:public | TCP | IPv4 | 5,001,294 | 134 | 70 | 1 |

## Process names

The name the kernel trace resolved for the benchmark's process ids (an empty name becomes "System" in the app), next to the app's own "System" row for the window.

| Window | Name resolved | Received | Sent | ONM "System" row received | ONM "System" row sent |
|---|---:|---:|---:|---:|---:|
| udp-dns-private | OpenNetMeter.AccuracyBenchmark | 45,000 | 29,000 | 2,300 | 7,222 |
| udp-dns-ipv6-last-address | OpenNetMeter.AccuracyBenchmark | 0 | 145 | 2,400 | 7,536 |
| udp-dns-ipv6-other-address | OpenNetMeter.AccuracyBenchmark | 0 | 145 | 2,050 | 6,437 |
| udp-dns-ipv6-link-local | OpenNetMeter.AccuracyBenchmark | 22,500 | 14,500 | 2,350 | 7,379 |
| short-lived-processes | (not resolved) | 0 | 480 | 2,750 | 8,635 |
| short-lived-processes | curl | 20,151,711 | 13,680 | 2,750 | 8,635 |
| setting-public-only | OpenNetMeter.AccuracyBenchmark | 5,014,749 | 8,834 | 0 | 0 |
| setting-private-only | OpenNetMeter.AccuracyBenchmark | 5,014,794 | 8,834 | 2,450 | 7,693 |

## Loads

| Window | Load | OK | Seconds | Body down | Body up | TCP received | TCP sent | UDP received | UDP sent | ICMP received | ICMP sent | Notes |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| udp-dns-private | dns-private | yes | 4.7 | 0 | 0 | 0 | 0 | 45,000 | 29,000 | 0 | 0 | 1000 DNS A queries for example.com to a private IPv4 server, connected socket, 0 unanswered |
| udp-dns-ipv6-last-address | dns-v6-last | NO | 6.6 | 0 | 0 | 0 | 0 | 0 | 145 | 0 | 0 | 500 DNS A queries for example.com to a private IPv6 server, unconnected, bound to one of the adapter's addresses socket, 5 unanswered IOException: no DNS query was answered |
| udp-dns-ipv6-other-address | dns-v6-other | NO | 6.6 | 0 | 0 | 0 | 0 | 0 | 145 | 0 | 0 | 500 DNS A queries for example.com to a private IPv6 server, unconnected, bound to one of the adapter's addresses socket, 5 unanswered IOException: no DNS query was answered |
| udp-dns-ipv6-link-local | dns-v6-link-local | yes | 3.1 | 0 | 0 | 0 | 0 | 22,500 | 14,500 | 0 | 0 | 500 DNS A queries for example.com to a private IPv6 server, connected socket, 0 unanswered |
| short-lived-processes | curl | yes | 6.5 | 20,000,000 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 20 curl.exe processes, 0.32 s each on average, 0 failed |
| setting-public-only | http-down-public | yes | 0.5 | 5,000,000 | 0 | 5,001,294 | 134 | 0 | 0 | 0 | 0 | http GET x1, IPv4 socket, last status 200 |
| setting-public-only | dns-private | yes | 3.3 | 0 | 0 | 0 | 0 | 13,455 | 8,700 | 0 | 0 | 300 DNS A queries for example.com to a private IPv4 server, connected socket, 1 unanswered |
| setting-private-only | http-down-public | yes | 0.5 | 5,000,000 | 0 | 5,001,294 | 134 | 0 | 0 | 0 | 0 | http GET x1, IPv4 socket, last status 200 |
| setting-private-only | dns-private | yes | 2.5 | 0 | 0 | 0 | 0 | 13,500 | 8,700 | 0 | 0 | 300 DNS A queries for example.com to a private IPv4 server, connected socket, 0 unanswered |

## Checks

- After capture stopped, handed to the UI: 25,567,713 received, 616,783 sent; in the database: 25,567,713 received, 616,783 sent (identical).
- One-second batches raised: 551. ETW events lost: 0 in the app's session, 0 in the trace's.
- TCP segments the network stack sent during the run: 2,502, of which sent again: 2.
- Adapter packets: 15,780 in, 6,285 out.

## Windows' connection usage per minute

As Windows returns it, next to what the adapter counted during the same minute. Windows' entries run one minute late.

| Minute starting | Windows: received | Windows: sent | Adapter: received | Adapter: sent | Window |
|---|---:|---:|---:|---:|---:|
| 21:13:00 | 272,320 | 751,473 | 113,526 | 85,520 | idle-start |
| 21:14:00 | 136,998 | 91,693 | 208,869 | 98,591 | udp-dns-private |
| 21:15:00 | 249,549 | 121,614 | 308,662 | 87,771 | udp-dns-ipv6-last-address |
| 21:16:00 | 333,622 | 95,474 | 110,288 | 40,159 | udp-dns-ipv6-other-address |
| 21:17:00 | 132,344 | 45,002 | 154,121 | 71,146 | udp-dns-ipv6-link-local |
| 21:18:00 | 186,773 | 84,874 | 20,355,034 | 101,973 | short-lived-processes |
| 21:19:00 | 20,408,228 | 127,143 | 5,148,099 | 65,307 | setting-public-only |
| 21:20:00 | 5,182,259 | 81,939 | 5,217,883 | 63,551 | setting-private-only |
| 21:21:00 | 5,248,177 | 76,187 | 115,118 | 27,346 | idle-end |
| 21:22:00 | 137,690 | 32,008 |  |  |  |

