# OpenNetMeter accuracy benchmark: numbers

- Run: 2026-12-25 01:54 to 02:21 (local time), OpenNetMeter 0.17.0 capture pipeline
- System: Microsoft Windows 10.0.26200; adapter: Realtek 8922AE WiFi 7 PCI-E NIC (Wireless80211)
- Addresses: the app tracks the adapter's private IPv4 address and tracks the temporary (privacy) one of the adapter's 2 non-link-local IPv6 addresses
- Bulk transfer size: 25,000,000 bytes; windows aligned to 60 s
- Private (LAN) DNS server answering: True; router serving HTTP on port 80: True; router answering DNS on its IPv6 link-local address: True; public IPv6 reachable: False
- This network has no working public IPv6, so traffic to the internet over IPv6 could not be measured.

All figures are bytes. "Kernel trace" is an independent ETW session over the same TCP/UDP events the app uses.

## Benchmark traffic only: received (download)

The traffic the benchmark generated, by its own process. "Counted by the sender" is the TCP/UDP payload the load generator moved, exact where marked. "ONM" is the app's row for the benchmark's programs.

| Window | Counted by the sender | Exact | Kernel trace | Kernel, kept by the app's filter | ONM | ONM database | ONM vs sender | ONM vs kernel kept | Windows (per app) | Windows vs sender |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| tcp-http-download-1 | 25,001,505 | yes | 25,001,505 | 25,001,505 | 25,001,505 | 25,001,505 | 0.00% | 0.00% | 25,227,911 | +0.91% |
| tcp-https-download-1 | 25,040,878 | yes | 25,040,878 | 25,040,878 | 25,040,878 | 25,040,878 | 0.00% | 0.00% | 25,244,380 | +0.81% |
| tcp-http-upload-1 | 1,095 | yes | 1,095 | 1,095 | 1,095 | 1,095 | 0.00% | 0.00% | 97,653 | +8818.08% |
| tcp-https-upload-1 | 4,545 | yes | 4,545 | 4,545 | 4,545 | 4,545 | 0.00% | 0.00% | 220,137 | +4743.50% |
| udp-http3-download-1 | n/a |  | 25,536,753 | 25,536,753 | 25,536,753 | 25,536,753 |  | 0.00% | 26,797,953 |  |
| tcp-http-download-2 | 25,001,511 | yes | 25,001,511 | 25,001,511 | 25,001,511 | 25,001,511 | 0.00% | 0.00% | 25,250,536 | +1.00% |
| tcp-https-download-2 | 25,040,289 | yes | 25,040,289 | 25,040,289 | 25,040,289 | 25,040,289 | 0.00% | 0.00% | 25,286,711 | +0.98% |
| tcp-http-upload-2 | 1,090 | yes | 1,090 | 1,090 | 1,090 | 1,090 | 0.00% | 0.00% | 72,862 | +6584.59% |
| tcp-https-upload-2 | 4,543 | yes | 4,543 | 4,543 | 4,543 | 4,543 | 0.00% | 0.00% | 79,081 | +1640.72% |
| udp-http3-download-2 | n/a |  | 25,536,763 | 25,536,763 | 25,536,763 | 25,536,763 |  | 0.00% | 26,797,843 |  |
| tcp-dual-mode-socket-download | 25,001,503 | yes | 25,001,503 | 25,001,503 | 25,001,503 | 25,001,503 | 0.00% | 0.00% | 25,237,531 | +0.94% |
| tcp-many-short-connections | 295,157 | yes | 295,157 | 295,157 | 295,157 | 295,157 | 0.00% | 0.00% | 396,905 | +34.47% |
| udp-dns-public-connected | 61,000 | yes | 61,000 | 61,000 | 61,000 | 61,000 | 0.00% | 0.00% | 121,000 | +98.36% |
| udp-dns-public-unconnected | 61,000 | yes | 61,000 | 61,000 | 61,000 | 61,000 | 0.00% | 0.00% | 121,000 | +98.36% |
| udp-dns-private | 45,016 | yes | 45,016 | 45,016 | 45,016 | 45,016 | 0.00% | 0.00% | 105,016 | +133.29% |
| tcp-http-private | 168,200 | yes | 168,200 | 168,200 | 168,200 | 168,200 | 0.00% | 0.00% | 206,078 | +22.52% |
| udp-dns-ipv6-link-local | 22,500 | yes | 22,500 | 0 | 0 | 0 | -100.00% | = | 62,500 | +177.78% |
| loopback-tcp | n/a |  | 0 | 0 | 0 | 0 |  | = | 0 |  |
| icmp-ping | n/a |  | 0 | 0 | 0 | 0 |  | = | 0 |  |
| short-lived-processes | n/a |  | 20,151,792 | 20,151,792 | 20,151,792 | 20,151,792 |  | 0.00% | 20,353,195 |  |
| setting-public-only | 5,014,812 | yes | 5,014,812 | 5,001,296 | 5,001,296 | 5,001,296 | -0.27% | 0.00% | 5,075,808 | +1.22% |
| setting-private-only | 5,014,805 | yes | 5,014,805 | 13,500 | 13,500 | 13,500 | -99.73% | 0.00% | 5,076,212 | +1.22% |

## Benchmark traffic only: sent (upload)

The traffic the benchmark generated, by its own process. "Counted by the sender" is the TCP/UDP payload the load generator moved, exact where marked. "ONM" is the app's row for the benchmark's programs.

| Window | Counted by the sender | Exact | Kernel trace | Kernel, kept by the app's filter | ONM | ONM database | ONM vs sender | ONM vs kernel kept | Windows (per app) | Windows vs sender |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| tcp-http-download-1 | 135 | yes | 135 | 135 | 135 | 135 | 0.00% | 0.00% | 232,011 | +171760.00% |
| tcp-https-download-1 | 684 | yes | 684 | 684 | 684 | 684 | 0.00% | 0.00% | 225,336 | +32843.86% |
| tcp-http-upload-1 | 25,000,185 | yes | 25,000,185 | 25,000,185 | 25,000,185 | 25,000,185 | 0.00% | 0.00% | 26,286,465 | +5.15% |
| tcp-https-upload-1 | 25,034,306 | yes | 25,034,306 | 25,034,306 | 25,034,306 | 25,034,306 | 0.00% | 0.00% | 29,775,049 | +18.94% |
| udp-http3-download-1 | n/a |  | 165,338 | 165,338 | 165,338 | 165,338 |  | 0.00% | 335,010 |  |
| tcp-http-download-2 | 135 | yes | 135 | 135 | 135 | 135 | 0.00% | 0.00% | 246,035 | +182148.15% |
| tcp-https-download-2 | 684 | yes | 684 | 684 | 684 | 684 | 0.00% | 0.00% | 243,432 | +35489.47% |
| tcp-http-upload-2 | 25,000,185 | yes | 25,000,185 | 25,000,185 | 25,000,185 | 25,000,185 | 0.00% | 0.00% | 26,286,321 | +5.14% |
| tcp-https-upload-2 | 25,034,306 | yes | 25,034,306 | 25,034,306 | 25,034,306 | 25,034,306 | 0.00% | 0.00% | 26,322,890 | +5.15% |
| udp-http3-download-2 | n/a |  | 145,708 | 145,708 | 145,708 | 145,708 |  | 0.00% | 294,080 |  |
| tcp-dual-mode-socket-download | 135 | yes | 135 | 135 | 135 | 135 | 0.00% | 0.00% | 233,559 | +172906.67% |
| tcp-many-short-connections | 138,795 | yes | 138,795 | 138,795 | 138,795 | 138,795 | 0.00% | 0.00% | 206,667 | +48.90% |
| udp-dns-public-connected | 29,000 | yes | 29,000 | 29,000 | 29,000 | 29,000 | 0.00% | 0.00% | 89,000 | +206.90% |
| udp-dns-public-unconnected | 29,000 | yes | 29,000 | 29,000 | 29,000 | 29,000 | 0.00% | 0.00% | 89,000 | +206.90% |
| udp-dns-private | 29,000 | yes | 29,000 | 29,000 | 29,000 | 29,000 | 0.00% | 0.00% | 89,000 | +206.90% |
| tcp-http-private | 10,500 | yes | 10,500 | 10,500 | 10,500 | 10,500 | 0.00% | 0.00% | 39,300 | +274.29% |
| udp-dns-ipv6-link-local | 14,500 | yes | 14,500 | 0 | 0 | 0 | -100.00% | = | 54,500 | +275.86% |
| loopback-tcp | n/a |  | 0 | 0 | 0 | 0 |  | = | 0 |  |
| icmp-ping | n/a |  | 0 | 0 | 0 | 0 |  | = | 0 |  |
| short-lived-processes | n/a |  | 14,160 | 14,160 | 13,680 | 13,680 |  | -3.39% | 178,356 |  |
| setting-public-only | 8,834 | yes | 8,834 | 134 | 134 | 134 | -98.48% | 0.00% | 68,810 | +678.92% |
| setting-private-only | 8,834 | yes | 8,834 | 8,700 | 8,700 | 8,700 | -1.52% | 0.00% | 67,814 | +667.65% |

## Whole machine: received

Everything on the monitored adapter during each window, benchmark and background together. "Adapter" is the interface byte counter. "Windows (connection)" comes from Windows' per-minute series, moved back by the minute it runs late. The meters do not read at the same instant, so a second or two of background traffic can land in a neighbouring window; the Total row is free of that.

| Window | Setting | ONM (all processes) | Kernel, kept by the app's filter | Kernel, all non-loopback | Adapter counter | Windows (connection) | Windows (sum of apps) | ONM vs adapter | Windows apps vs adapter | ONM vs Windows apps |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| idle-start | Both | 4,280 | 4,280 | 53,296 | 61,231 | 73,387 | 19,661 | -93.01% | -67.89% | -78.23% |
| tcp-http-download-1 | Both | 25,012,145 | 25,012,145 | 25,073,369 | 25,241,018 | 25,309,178 | 25,249,322 | -0.91% | +0.03% | -0.94% |
| tcp-https-download-1 | Both | 25,134,502 | 25,134,502 | 25,173,178 | 25,341,653 | 25,404,653 | 25,350,808 | -0.82% | +0.04% | -0.85% |
| tcp-http-upload-1 | Both | 12,794 | 12,794 | 72,942 | 142,985 | 177,017 | 119,936 | -91.05% | -16.12% | -89.33% |
| tcp-https-upload-1 | Both | 21,140 | 21,140 | 39,628 | 240,277 | 296,749 | 250,862 | -91.20% | +4.41% | -91.57% |
| udp-http3-download-1 | Both | 25,540,915 | 25,540,915 | 25,558,763 | 26,401,208 | 26,859,786 | 26,815,324 | -3.26% | +1.57% | -4.75% |
| tcp-http-download-2 | Both | 25,100,275 | 25,100,275 | 25,130,731 | 25,353,208 | 25,434,310 | 25,368,476 | -1.00% | +0.06% | -1.06% |
| tcp-https-download-2 | Both | 25,355,066 | 25,355,066 | 25,419,646 | 25,630,523 | 25,716,941 | 25,635,219 | -1.07% | +0.02% | -1.09% |
| tcp-http-upload-2 | Both | 44,205 | 44,205 | 124,029 | 177,328 | 212,670 | 129,221 | -75.07% | -27.13% | -65.79% |
| tcp-https-upload-2 | Both | 77,271 | 77,271 | 211,719 | 235,129 | 273,947 | 174,987 | -67.14% | -25.58% | -55.84% |
| udp-http3-download-2 | Both | 25,540,690 | 25,540,690 | 25,719,122 | 26,458,883 | 26,918,361 | 26,819,142 | -3.47% | +1.36% | -4.77% |
| tcp-dual-mode-socket-download | Both | 25,020,608 | 25,020,608 | 25,172,692 | 25,287,291 | 25,361,383 | 25,271,049 | -1.05% | -0.06% | -0.99% |
| tcp-many-short-connections | Both | 413,153 | 413,153 | 622,225 | 612,160 | 656,018 | 534,469 | -32.51% | -12.69% | -22.70% |
| udp-dns-public-connected | Both | 156,910 | 156,910 | 281,758 | 285,513 | 320,009 | 238,244 | -45.04% | -16.56% | -34.14% |
| udp-dns-public-unconnected | Both | 77,330 | 77,330 | 135,270 | 185,812 | 217,906 | 155,059 | -58.38% | -16.55% | -50.13% |
| udp-dns-private | Both | 48,624 | 48,624 | 223,912 | 181,839 | 213,699 | 122,081 | -73.26% | -32.86% | -60.17% |
| tcp-http-private | Both | 184,872 | 184,872 | 317,224 | 293,683 | 316,291 | 233,697 | -37.05% | -20.43% | -20.89% |
| udp-dns-ipv6-link-local | Both | 125,697 | 125,697 | 188,061 | 237,913 | 259,837 | 206,001 | -47.17% | -13.41% | -38.98% |
| loopback-tcp | Both | 5,607 | 5,607 | 61,015 | 67,181 | 78,197 | 23,367 | -91.65% | -65.22% | -76.00% |
| icmp-ping | Both | 10,052 | 10,052 | 40,789 | 212,986 | 228,280 | 170,344 | -95.28% | -20.02% | -94.10% |
| short-lived-processes | Both | 20,246,634 | 20,246,634 | 20,316,083 | 20,485,361 | 20,556,389 | 20,465,924 | -1.17% | -0.09% | -1.07% |
| setting-public-only | Public | 5,194,524 | 5,194,524 | 5,239,381 | 5,315,468 | 5,348,900 | 5,293,989 | -2.28% | -0.40% | -1.88% |
| setting-private-only | Private | 18,076 | 18,076 | 5,148,982 | 5,224,554 | 5,253,462 | 5,210,564 | -99.65% | -0.27% | -99.65% |
| idle-end | Both | 18,006 | 18,006 | 81,974 | 88,365 | 102,729 | 40,733 | -79.62% | -53.90% | -55.80% |
| **Total** |  | 203,363,376 | 203,363,376 | 210,405,789 | 213,761,569 | 215,590,099 | 213,898,479 | -4.86% | +0.06% | -4.93% |

## Whole machine: sent

Everything on the monitored adapter during each window, benchmark and background together. "Adapter" is the interface byte counter. "Windows (connection)" comes from Windows' per-minute series, moved back by the minute it runs late. The meters do not read at the same instant, so a second or two of background traffic can land in a neighbouring window; the Total row is free of that.

| Window | Setting | ONM (all processes) | Kernel, kept by the app's filter | Kernel, all non-loopback | Adapter counter | Windows (connection) | Windows (sum of apps) | ONM vs adapter | Windows apps vs adapter | ONM vs Windows apps |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| idle-start | Both | 56,024 | 56,024 | 56,024 | 69,489 | 74,096 | 70,416 | -19.38% | +1.33% | -20.44% |
| tcp-http-download-1 | Both | 17,605 | 17,605 | 17,605 | 203,541 | 262,384 | 259,336 | -91.35% | +27.41% | -93.21% |
| tcp-https-download-1 | Both | 27,039 | 27,039 | 27,039 | 216,130 | 268,474 | 264,094 | -87.49% | +22.19% | -89.76% |
| tcp-http-upload-1 | Both | 25,019,994 | 25,019,994 | 25,019,994 | 25,994,413 | 26,319,565 | 26,316,277 | -3.75% | +1.24% | -4.93% |
| tcp-https-upload-1 | Both | 25,085,590 | 25,085,590 | 25,085,590 | 29,474,014 | 29,843,337 | 29,839,309 | -14.89% | +1.24% | -15.93% |
| udp-http3-download-1 | Both | 182,093 | 182,093 | 182,093 | 309,873 | 366,484 | 363,844 | -41.24% | +17.42% | -49.95% |
| tcp-http-download-2 | Both | 86,438 | 86,438 | 89,066 | 310,055 | 384,775 | 358,757 | -72.12% | +15.71% | -75.91% |
| tcp-https-download-2 | Both | 155,280 | 155,280 | 158,224 | 392,698 | 470,914 | 438,673 | -60.46% | +11.71% | -64.60% |
| tcp-http-upload-2 | Both | 25,049,601 | 25,049,601 | 25,051,413 | 26,039,332 | 26,369,768 | 26,352,788 | -3.80% | +1.20% | -4.95% |
| tcp-https-upload-2 | Both | 25,106,410 | 25,106,410 | 25,107,914 | 26,104,471 | 26,437,053 | 26,419,851 | -3.82% | +1.21% | -4.97% |
| udp-http3-download-2 | Both | 163,436 | 163,436 | 163,496 | 279,679 | 330,853 | 327,793 | -41.56% | +17.20% | -50.14% |
| tcp-dual-mode-socket-download | Both | 16,814 | 16,814 | 16,814 | 204,153 | 266,919 | 262,891 | -91.76% | +28.77% | -93.60% |
| tcp-many-short-connections | Both | 167,956 | 167,956 | 167,956 | 245,175 | 270,465 | 254,321 | -31.50% | +3.73% | -33.96% |
| udp-dns-public-connected | Both | 67,285 | 67,285 | 67,285 | 126,775 | 150,859 | 146,255 | -46.93% | +15.37% | -53.99% |
| udp-dns-public-unconnected | Both | 406,025 | 406,025 | 406,025 | 473,373 | 500,013 | 497,025 | -14.23% | +5.00% | -18.31% |
| udp-dns-private | Both | 54,017 | 54,017 | 54,017 | 108,016 | 130,119 | 126,067 | -49.99% | +16.71% | -57.15% |
| tcp-http-private | Both | 27,560 | 27,560 | 27,560 | 66,018 | 78,709 | 67,213 | -58.25% | +1.81% | -59.00% |
| udp-dns-ipv6-link-local | Both | 32,455 | 32,455 | 46,955 | 92,843 | 106,991 | 102,839 | -65.04% | +10.77% | -68.44% |
| loopback-tcp | Both | 20,369 | 20,369 | 20,369 | 32,692 | 36,274 | 33,370 | -37.69% | +2.07% | -38.96% |
| icmp-ping | Both | 18,292 | 18,292 | 18,673 | 184,058 | 190,840 | 183,391 | -90.06% | -0.36% | -90.03% |
| short-lived-processes | Both | 108,605 | 108,605 | 112,194 | 270,486 | 324,671 | 297,592 | -59.85% | +10.02% | -63.51% |
| setting-public-only | Public | 64,299 | 64,299 | 86,522 | 163,935 | 191,414 | 167,942 | -60.78% | +2.44% | -61.71% |
| setting-private-only | Private | 15,474 | 15,474 | 38,438 | 99,750 | 121,224 | 114,156 | -84.49% | +14.44% | -86.44% |
| idle-end | Both | 26,292 | 26,292 | 26,292 | 44,372 | 50,384 | 44,916 | -40.75% | +1.23% | -41.46% |
| **Total** |  | 101,974,953 | 101,974,953 | 102,047,558 | 111,505,341 | 113,546,585 | 113,309,116 | -8.55% | +1.62% | -10.00% |

## Windows' own entries

What Windows attributes to its "System" entry and to its entry without a name, next to the benchmark's programs.

| Window | Benchmark programs: received | sent | System: received | sent | No name: received | sent | All other apps: received | sent |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| idle-start | 0 | 0 | 3,620 | 7,554 | 306 | 185 | 15,735 | 62,677 |
| tcp-http-download-1 | 25,227,911 | 232,011 | 3,900 | 7,812 | 870 | 448 | 16,641 | 19,065 |
| tcp-https-download-1 | 25,244,380 | 225,336 | 4,120 | 8,510 | 144 | 112 | 102,164 | 30,136 |
| tcp-http-upload-1 | 97,653 | 26,286,465 | 4,280 | 8,680 | 801 | 430 | 17,202 | 20,702 |
| tcp-https-upload-1 | 220,137 | 29,775,049 | 4,028 | 8,205 | 626 | 507 | 26,071 | 55,548 |
| udp-http3-download-1 | 26,797,953 | 335,010 | 3,510 | 7,161 | 678 | 294 | 13,183 | 21,379 |
| tcp-http-download-2 | 25,250,536 | 246,035 | 9,728 | 18,436 | 12,144 | 9,520 | 96,068 | 84,766 |
| tcp-https-download-2 | 25,286,711 | 243,432 | 8,960 | 15,393 | 10,629 | 8,534 | 328,919 | 171,314 |
| tcp-http-upload-2 | 72,862 | 26,286,321 | 7,740 | 12,951 | 5,774 | 4,676 | 42,845 | 48,840 |
| tcp-https-upload-2 | 79,081 | 26,322,890 | 5,820 | 10,671 | 5,026 | 3,840 | 85,060 | 82,450 |
| udp-http3-download-2 | 26,797,843 | 294,080 | 4,230 | 8,639 | 678 | 434 | 16,391 | 24,640 |
| tcp-dual-mode-socket-download | 25,237,531 | 233,559 | 4,070 | 8,029 | 12,269 | 3,351 | 17,179 | 17,952 |
| tcp-many-short-connections | 396,905 | 206,667 | 4,198 | 8,422 | 11,416 | 2,722 | 121,950 | 36,510 |
| udp-dns-public-connected | 121,000 | 89,000 | 4,220 | 8,768 | 2,202 | 1,179 | 110,822 | 47,308 |
| udp-dns-public-unconnected | 121,000 | 89,000 | 3,900 | 7,988 | 535 | 431 | 29,624 | 399,606 |
| udp-dns-private | 105,016 | 89,000 | 3,290 | 6,815 | 144 | 112 | 13,631 | 30,140 |
| tcp-http-private | 206,078 | 39,300 | 3,620 | 7,554 | 15,035 | 3,901 | 8,964 | 16,458 |
| udp-dns-ipv6-link-local | 62,500 | 54,500 | 3,180 | 6,598 | 26,112 | 6,632 | 114,209 | 35,109 |
| loopback-tcp | 0 | 0 | 3,638 | 7,554 | 994 | 579 | 18,735 | 25,237 |
| icmp-ping | 0 | 0 | 162,130 | 165,453 | 325 | 851 | 7,889 | 17,087 |
| short-lived-processes | 20,353,195 | 178,356 | 8,890 | 17,240 | 9,047 | 7,395 | 94,792 | 94,601 |
| setting-public-only | 5,075,808 | 68,810 | 6,310 | 12,510 | 126,917 | 8,158 | 84,954 | 78,464 |
| setting-private-only | 5,076,212 | 67,814 | 4,368 | 8,551 | 4,651 | 3,744 | 125,333 | 34,047 |
| idle-end | 0 | 0 | 3,790 | 7,771 | 878 | 427 | 36,065 | 36,718 |

## Kernel trace by category, whole run

How the app's filter sorts every TCP/UDP event: "counted" is kept with the setting on Both (the suffix is the half the Private or Public setting keeps), "skipped" is dropped, with the reason.

| Category | Protocol | IP | Received | Sent | Receive events | Send events |
|---|---:|---:|---:|---:|---:|---:|
| counted:multicast-as-public | UDP | IPv4 | 30,640 | 27,230 | 766 | 352 |
| counted:private | TCP | IPv4 | 168,200 | 10,500 | 100 | 100 |
| counted:private | UDP | IPv4 | 171,798 | 235,515 | 2,981 | 3,007 |
| counted:public | TCP | IPv4 | 156,929,977 | 101,375,377 | 8,382 | 4,970 |
| counted:public | UDP | IPv4 | 51,195,516 | 369,046 | 44,038 | 7,505 |
| skipped:loopback | TCP | IPv4 | 50,000,000 | 50,000,000 | 773 | 763 |
| skipped:multicast-or-broadcast-received | UDP | IPv4 | 927,968 | 300 | 3,560 | 1 |
| skipped:multicast-or-broadcast-received | UDP | IPv6 | 927,728 | 0 | 3,548 | 0 |
| skipped:other-local-address | UDP | IPv4 | 822 | 822 | 6 | 6 |
| skipped:other-local-address | UDP | IPv6 | 53,140 | 28,768 | 1,266 | 827 |

## Benchmark traffic by category, per window

| Window | Category | Protocol | IP | Received | Sent | Receive events | Send events |
|---|---:|---:|---:|---:|---:|---:|---:|
| tcp-http-download-1 | counted:public | TCP | IPv4 | 25,001,505 | 135 | 459 | 1 |
| tcp-https-download-1 | counted:public | TCP | IPv4 | 25,040,878 | 684 | 926 | 3 |
| tcp-http-upload-1 | counted:public | TCP | IPv4 | 1,095 | 25,000,185 | 1 | 383 |
| tcp-https-upload-1 | counted:public | TCP | IPv4 | 4,545 | 25,034,306 | 2 | 1,529 |
| udp-http3-download-1 | counted:public | UDP | IPv4 | 25,536,753 | 165,338 | 21,020 | 2,930 |
| tcp-http-download-2 | counted:public | TCP | IPv4 | 25,001,511 | 135 | 531 | 1 |
| tcp-https-download-2 | counted:public | TCP | IPv4 | 25,040,289 | 684 | 2,261 | 3 |
| tcp-http-upload-2 | counted:public | TCP | IPv4 | 1,090 | 25,000,185 | 1 | 383 |
| tcp-https-upload-2 | counted:public | TCP | IPv4 | 4,543 | 25,034,306 | 3 | 1,529 |
| udp-http3-download-2 | counted:public | UDP | IPv4 | 25,536,763 | 145,708 | 21,018 | 2,575 |
| tcp-dual-mode-socket-download | counted:public | TCP | IPv4 | 25,001,503 | 135 | 521 | 1 |
| tcp-many-short-connections | counted:public | TCP | IPv4 | 295,157 | 138,795 | 321 | 450 |
| udp-dns-public-connected | counted:public | UDP | IPv4 | 61,000 | 29,000 | 1,000 | 1,000 |
| udp-dns-public-unconnected | counted:public | UDP | IPv4 | 61,000 | 29,000 | 1,000 | 1,000 |
| udp-dns-private | counted:private | UDP | IPv4 | 45,016 | 29,000 | 1,000 | 1,000 |
| tcp-http-private | counted:private | TCP | IPv4 | 168,200 | 10,500 | 100 | 100 |
| udp-dns-ipv6-link-local | skipped:other-local-address | UDP | IPv6 | 22,500 | 14,500 | 500 | 500 |
| loopback-tcp | skipped:loopback | TCP | IPv4 | 50,000,000 | 50,000,000 | 773 | 763 |
| short-lived-processes | counted:public | TCP | IPv4 | 20,151,792 | 14,160 | 2,165 | 80 |
| setting-public-only | counted:private | UDP | IPv4 | 13,516 | 8,700 | 300 | 300 |
| setting-public-only | counted:public | TCP | IPv4 | 5,001,296 | 134 | 122 | 1 |
| setting-private-only | counted:private | UDP | IPv4 | 13,500 | 8,700 | 300 | 300 |
| setting-private-only | counted:public | TCP | IPv4 | 5,001,305 | 134 | 114 | 1 |

## Process names

The name the kernel trace resolved for the benchmark's process ids (an empty name becomes "System" in the app), next to the app's own "System" row for the window.

| Window | Name resolved | Received | Sent | ONM "System" row received | ONM "System" row sent |
|---|---:|---:|---:|---:|---:|
| tcp-http-download-1 | OpenNetMeter.AccuracyBenchmark | 25,001,505 | 135 | 1,750 | 5,495 |
| tcp-https-download-1 | OpenNetMeter.AccuracyBenchmark | 25,040,878 | 684 | 1,950 | 6,123 |
| tcp-http-upload-1 | OpenNetMeter.AccuracyBenchmark | 1,095 | 25,000,185 | 2,000 | 6,280 |
| tcp-https-upload-1 | OpenNetMeter.AccuracyBenchmark | 4,545 | 25,034,306 | 1,850 | 5,809 |
| udp-http3-download-1 | OpenNetMeter.AccuracyBenchmark | 25,536,753 | 165,338 | 1,650 | 5,181 |
| tcp-http-download-2 | OpenNetMeter.AccuracyBenchmark | 25,001,511 | 135 | 4,950 | 15,543 |
| tcp-https-download-2 | OpenNetMeter.AccuracyBenchmark | 25,040,289 | 684 | 4,450 | 13,973 |
| tcp-http-upload-2 | OpenNetMeter.AccuracyBenchmark | 1,090 | 25,000,185 | 3,850 | 12,089 |
| tcp-https-upload-2 | OpenNetMeter.AccuracyBenchmark | 4,543 | 25,034,306 | 2,800 | 8,792 |
| udp-http3-download-2 | OpenNetMeter.AccuracyBenchmark | 25,536,763 | 145,708 | 1,950 | 6,123 |
| tcp-dual-mode-socket-download | OpenNetMeter.AccuracyBenchmark | 25,001,503 | 135 | 1,850 | 5,809 |
| tcp-many-short-connections | OpenNetMeter.AccuracyBenchmark | 295,157 | 138,795 | 1,942 | 5,966 |
| udp-dns-public-connected | OpenNetMeter.AccuracyBenchmark | 61,000 | 29,000 | 2,000 | 6,280 |
| udp-dns-public-unconnected | OpenNetMeter.AccuracyBenchmark | 61,000 | 29,000 | 1,800 | 5,652 |
| udp-dns-private | OpenNetMeter.AccuracyBenchmark | 45,016 | 29,000 | 1,550 | 4,867 |
| tcp-http-private | OpenNetMeter.AccuracyBenchmark | 168,200 | 10,500 | 1,700 | 5,338 |
| udp-dns-ipv6-link-local | OpenNetMeter.AccuracyBenchmark | 22,500 | 14,500 | 1,500 | 4,710 |
| loopback-tcp | OpenNetMeter.AccuracyBenchmark | 0 | 0 | 1,700 | 5,338 |
| short-lived-processes | (not resolved) | 0 | 480 | 4,550 | 14,767 |
| short-lived-processes | curl | 20,151,792 | 13,680 | 4,550 | 14,767 |
| setting-public-only | OpenNetMeter.AccuracyBenchmark | 5,014,812 | 8,834 | 0 | 0 |
| setting-private-only | OpenNetMeter.AccuracyBenchmark | 5,014,805 | 8,834 | 1,950 | 6,123 |

## Loads

| Window | Load | OK | Seconds | Body down | Body up | TCP received | TCP sent | UDP received | UDP sent | ICMP received | ICMP sent | Notes |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| tcp-http-download-1 | http-down | yes | 0.5 | 25,000,000 | 0 | 25,001,505 | 135 | 0 | 0 | 0 | 0 | http GET x1, IPv4 socket, last status 200 |
| tcp-https-download-1 | https-down | yes | 0.7 | 25,000,000 | 0 | 25,040,878 | 684 | 0 | 0 | 0 | 0 | https GET x1, IPv4 socket, last status 200 |
| tcp-http-upload-1 | http-up | yes | 0.7 | 0 | 25,000,000 | 1,095 | 25,000,185 | 0 | 0 | 0 | 0 | http POST x1, IPv4 socket, last status 200 |
| tcp-https-upload-1 | https-up | yes | 0.9 | 0 | 25,000,000 | 4,545 | 25,034,306 | 0 | 0 | 0 | 0 | https POST x1, IPv4 socket, last status 200 |
| udp-http3-download-1 | h3-down | yes | 1.1 | 25,000,000 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | HTTP/3.0 status 206 |
| tcp-http-download-2 | http-down | yes | 0.6 | 25,000,000 | 0 | 25,001,511 | 135 | 0 | 0 | 0 | 0 | http GET x1, IPv4 socket, last status 200 |
| tcp-https-download-2 | https-down | yes | 0.6 | 25,000,000 | 0 | 25,040,289 | 684 | 0 | 0 | 0 | 0 | https GET x1, IPv4 socket, last status 200 |
| tcp-http-upload-2 | http-up | yes | 2.8 | 0 | 25,000,000 | 1,090 | 25,000,185 | 0 | 0 | 0 | 0 | http POST x1, IPv4 socket, last status 200 |
| tcp-https-upload-2 | https-up | yes | 2.8 | 0 | 25,000,000 | 4,543 | 25,034,306 | 0 | 0 | 0 | 0 | https POST x1, IPv4 socket, last status 200 |
| udp-http3-download-2 | h3-down | yes | 1.0 | 25,000,000 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | HTTP/3.0 status 206 |
| tcp-dual-mode-socket-download | http-down-dual | yes | 0.5 | 25,000,000 | 0 | 25,001,503 | 135 | 0 | 0 | 0 | 0 | http GET x1, dual-mode IPv6 socket to an IPv4 address, last status 200 |
| tcp-many-short-connections | https-many | yes | 14.1 | 34,155 | 0 | 295,157 | 138,795 | 0 | 0 | 0 | 0 | https GET x150, IPv4 socket, last status 200 |
| udp-dns-public-connected | dns-public | yes | 11.6 | 0 | 0 | 0 | 0 | 61,000 | 29,000 | 0 | 0 | 1000 DNS A queries for example.com to a public IPv4 server, connected socket, 0 unanswered |
| udp-dns-public-unconnected | dns-public-unconnected | yes | 11.7 | 0 | 0 | 0 | 0 | 61,000 | 29,000 | 0 | 0 | 1000 DNS A queries for example.com to a public IPv4 server, unconnected (wildcard-bound) socket, 0 unanswered |
| udp-dns-private | dns-private | yes | 3.4 | 0 | 0 | 0 | 0 | 45,016 | 29,000 | 0 | 0 | 1000 DNS A queries for example.com to a private IPv4 server, connected socket, 0 unanswered |
| tcp-http-private | http-private | yes | 0.5 | 131,000 | 0 | 168,200 | 10,500 | 0 | 0 | 0 | 0 | http GET x100, IPv4 socket, last status 200 |
| udp-dns-ipv6-link-local | dns-v6-link-local | yes | 2.2 | 0 | 0 | 0 | 0 | 22,500 | 14,500 | 0 | 0 | 500 DNS A queries for example.com to a private IPv6 server, connected socket, 0 unanswered |
| loopback-tcp | loopback | yes | 0.1 | 0 | 0 | 50,000,000 | 50,000,000 | 0 | 0 | 0 | 0 | one TCP connection to 127.0.0.1, both ends in this process |
| icmp-ping | icmp | yes | 9.3 | 0 | 0 | 0 | 0 | 0 | 0 | 150,000 | 150,000 | 150 echo requests with 1000 payload bytes each, 0 without a reply |
| short-lived-processes | curl | yes | 4.1 | 20,000,000 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 20 curl.exe processes, 0.21 s each on average, 0 failed |
| setting-public-only | http-down-public | yes | 0.2 | 5,000,000 | 0 | 5,001,296 | 134 | 0 | 0 | 0 | 0 | http GET x1, IPv4 socket, last status 200 |
| setting-public-only | dns-private | yes | 2.1 | 0 | 0 | 0 | 0 | 13,516 | 8,700 | 0 | 0 | 300 DNS A queries for example.com to a private IPv4 server, connected socket, 0 unanswered |
| setting-private-only | http-down-public | yes | 0.3 | 5,000,000 | 0 | 5,001,305 | 134 | 0 | 0 | 0 | 0 | http GET x1, IPv4 socket, last status 200 |
| setting-private-only | dns-private | yes | 2.1 | 0 | 0 | 0 | 0 | 13,500 | 8,700 | 0 | 0 | 300 DNS A queries for example.com to a private IPv4 server, connected socket, 0 unanswered |

## Checks

- After capture stopped, handed to the UI: 203,371,242 received, 101,976,135 sent; in the database: 203,371,242 received, 101,976,135 sent (identical).
- One-second batches raised: 1,452. ETW events lost: 0 in the app's session, 0 in the trace's.
- Adapter packets: 93,593 in, 40,507 out.

## Windows' figures, asked again later

| Window | First: received | First: sent | Asked at | Later: received | Later: sent | Asked at |
|---|---:|---:|---:|---:|---:|---:|
| idle-start | 206,255 | 183,839 | 02:21:31 | 206,255 | 183,839 | 02:27:23 |
| tcp-http-download-1 | 25,382,565 | 336,480 | 02:21:31 | 25,382,565 | 336,480 | 02:27:23 |
| tcp-https-download-1 | 50,713,831 | 530,858 | 02:21:31 | 50,713,831 | 530,858 | 02:27:23 |
| tcp-http-upload-1 | 25,581,670 | 26,588,039 | 02:21:31 | 25,581,670 | 26,588,039 | 02:27:23 |
| tcp-https-upload-1 | 473,766 | 56,162,902 | 02:21:31 | 473,766 | 56,162,902 | 02:27:23 |
| udp-http3-download-1 | 27,156,535 | 30,209,821 | 02:21:31 | 27,156,535 | 30,209,821 | 02:27:23 |
| tcp-http-download-2 | 52,294,096 | 751,259 | 02:21:31 | 52,294,096 | 751,259 | 02:27:23 |
| tcp-https-download-2 | 51,151,251 | 855,689 | 02:21:31 | 51,151,251 | 855,689 | 02:27:23 |
| tcp-http-upload-2 | 25,929,611 | 26,840,682 | 02:21:32 | 25,929,611 | 26,840,682 | 02:27:23 |
| tcp-https-upload-2 | 486,617 | 52,806,821 | 02:21:32 | 486,617 | 52,806,821 | 02:27:23 |
| udp-http3-download-2 | 27,192,308 | 26,767,906 | 02:21:32 | 27,192,308 | 26,767,906 | 02:27:23 |
| tcp-dual-mode-socket-download | 52,279,744 | 597,772 | 02:21:32 | 52,279,744 | 597,772 | 02:27:23 |
| tcp-many-short-connections | 26,017,401 | 537,384 | 02:21:32 | 26,017,401 | 537,384 | 02:27:23 |
| udp-dns-public-connected | 976,027 | 421,324 | 02:21:32 | 976,027 | 421,324 | 02:27:23 |
| udp-dns-public-unconnected | 537,915 | 650,872 | 02:21:32 | 537,915 | 650,872 | 02:27:23 |
| udp-dns-private | 431,605 | 630,132 | 02:21:32 | 431,605 | 630,132 | 02:27:24 |
| tcp-http-private | 529,990 | 208,828 | 02:21:32 | 529,990 | 208,828 | 02:27:24 |
| udp-dns-ipv6-link-local | 576,128 | 185,700 | 02:21:32 | 576,128 | 185,700 | 02:27:24 |
| loopback-tcp | 338,034 | 143,265 | 02:21:32 | 338,034 | 143,265 | 02:27:24 |
| icmp-ping | 306,477 | 227,114 | 02:21:32 | 306,477 | 227,114 | 02:27:24 |
| short-lived-processes | 20,784,669 | 515,511 | 02:21:32 | 20,784,669 | 515,511 | 02:27:24 |
| setting-public-only | 25,905,289 | 516,085 | 02:21:32 | 25,905,289 | 516,085 | 02:27:24 |
| setting-private-only | 10,602,362 | 312,638 | 02:21:32 | 10,602,362 | 312,638 | 02:27:24 |
| idle-end | 5,356,191 | 171,608 | 02:21:32 | 5,356,191 | 171,608 | 02:27:24 |

## Windows' connection usage per minute

As Windows returns it, next to what the adapter counted during the same minute. Windows' entries run one minute late.

| Minute starting | Windows: received | Windows: sent | Adapter: received | Adapter: sent | Window |
|---|---:|---:|---:|---:|---:|
| 01:55:00 | 132,868 | 109,743 | 61,231 | 69,489 | idle-start |
| 01:56:00 | 73,387 | 74,096 | 25,241,018 | 203,541 | tcp-http-download-1 |
| 01:57:00 | 25,309,178 | 262,384 | 25,341,653 | 216,130 | tcp-https-download-1 |
| 01:58:00 | 25,404,653 | 268,474 | 142,985 | 25,994,413 | tcp-http-upload-1 |
| 01:59:00 | 177,017 | 26,319,565 | 240,277 | 29,474,014 | tcp-https-upload-1 |
| 02:00:00 | 296,749 | 29,843,337 | 26,401,208 | 309,873 | udp-http3-download-1 |
| 02:01:00 | 26,859,786 | 366,484 | 25,353,208 | 310,055 | tcp-http-download-2 |
| 02:02:00 | 25,434,310 | 384,775 | 25,630,523 | 392,698 | tcp-https-download-2 |
| 02:03:00 | 25,716,941 | 470,914 | 177,328 | 26,039,332 | tcp-http-upload-2 |
| 02:04:00 | 212,670 | 26,369,768 | 235,129 | 26,104,471 | tcp-https-upload-2 |
| 02:05:00 | 273,947 | 26,437,053 | 26,458,883 | 279,679 | udp-http3-download-2 |
| 02:06:00 | 26,918,361 | 330,853 | 25,287,291 | 204,153 | tcp-dual-mode-socket-download |
| 02:07:00 | 25,361,383 | 266,919 | 612,160 | 245,175 | tcp-many-short-connections |
| 02:08:00 | 656,018 | 270,465 | 285,513 | 126,775 | udp-dns-public-connected |
| 02:09:00 | 320,009 | 150,859 | 185,812 | 473,373 | udp-dns-public-unconnected |
| 02:10:00 | 217,906 | 500,013 | 181,839 | 108,016 | udp-dns-private |
| 02:11:00 | 213,699 | 130,119 | 293,683 | 66,018 | tcp-http-private |
| 02:12:00 | 316,291 | 78,709 | 237,913 | 92,843 | udp-dns-ipv6-link-local |
| 02:13:00 | 259,837 | 106,991 | 67,181 | 32,692 | loopback-tcp |
| 02:14:00 | 78,197 | 36,274 | 212,986 | 184,058 | icmp-ping |
| 02:15:00 | 228,280 | 190,840 | 20,485,361 | 270,486 | short-lived-processes |
| 02:16:00 | 20,556,389 | 324,671 | 5,315,468 | 163,935 | setting-public-only |
| 02:17:00 | 5,348,900 | 191,414 | 5,224,554 | 99,750 | setting-private-only |
| 02:18:00 | 5,253,462 | 121,224 | 88,365 | 44,372 | idle-end |
| 02:19:00 | 102,729 | 50,384 |  |  |  |
| 02:20:00 | 338,696 | 501,541 |  |  |  |

