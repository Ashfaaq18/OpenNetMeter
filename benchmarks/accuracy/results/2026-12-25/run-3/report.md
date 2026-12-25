# OpenNetMeter accuracy benchmark: numbers

- Run: 2026-12-25 03:18 to 03:48 (local time), OpenNetMeter 0.17.0 capture pipeline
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
| tcp-http-download-1 | 25,001,509 | yes | 25,001,509 | 25,001,509 | 25,001,509 | 25,001,509 | 0.00% | 0.00% | 25,209,529 | +0.83% |
| tcp-https-download-1 | 25,040,523 | yes | 25,040,523 | 25,040,523 | 25,040,523 | 25,040,523 | 0.00% | 0.00% | 25,206,291 | +0.66% |
| tcp-http-upload-1 | 1,091 | yes | 1,091 | 1,091 | 1,091 | 1,091 | 0.00% | 0.00% | 214,137 | +19527.59% |
| tcp-https-upload-1 | 4,543 | yes | 4,543 | 4,543 | 4,543 | 4,543 | 0.00% | 0.00% | 262,121 | +5669.78% |
| udp-http3-download-1 | n/a |  | 25,537,297 | 25,537,297 | 25,537,297 | 25,537,297 |  | 0.00% | 26,798,617 |  |
| tcp-http-download-2 | 25,001,507 | yes | 25,001,507 | 25,001,507 | 25,001,507 | 25,001,507 | 0.00% | 0.00% | 25,270,367 | +1.08% |
| tcp-https-download-2 | 25,040,221 | yes | 25,040,221 | 25,040,221 | 25,040,221 | 25,040,221 | 0.00% | 0.00% | 25,299,085 | +1.03% |
| tcp-http-upload-2 | 1,093 | yes | 1,093 | 1,093 | 1,093 | 1,093 | 0.00% | 0.00% | 279,215 | +25445.75% |
| tcp-https-upload-2 | 4,537 | yes | 4,537 | 4,537 | 4,537 | 4,537 | 0.00% | 0.00% | 238,459 | +5155.87% |
| udp-http3-download-2 | n/a |  | 25,536,824 | 25,536,824 | 25,536,824 | 25,536,824 |  | 0.00% | 26,797,184 |  |
| tcp-dual-mode-socket-download | 25,001,506 | yes | 25,001,506 | 25,001,506 | 25,001,506 | 25,001,506 | 0.00% | 0.00% | 25,242,574 | +0.96% |
| tcp-many-short-connections | 292,647 | yes | 292,647 | 292,647 | 292,647 | 292,647 | 0.00% | 0.00% | 394,077 | +34.66% |
| udp-dns-public-connected | 61,000 | yes | 61,000 | 61,000 | 61,000 | 61,000 | 0.00% | 0.00% | 121,000 | +98.36% |
| udp-dns-public-unconnected | 61,000 | yes | 61,000 | 61,000 | 61,000 | 61,000 | 0.00% | 0.00% | 121,000 | +98.36% |
| udp-dns-private | 45,016 | yes | 45,016 | 45,016 | 45,016 | 45,016 | 0.00% | 0.00% | 105,016 | +133.29% |
| tcp-http-private | 168,200 | yes | 168,200 | 168,200 | 168,200 | 168,200 | 0.00% | 0.00% | 206,078 | +22.52% |
| udp-dns-ipv6-tracked-address | 0 | no | 0 | 0 | 0 | 0 | = | = | 0 | = |
| udp-dns-ipv6-other-address | 0 | no | 0 | 0 | 0 | 0 | = | = | 0 | = |
| udp-dns-ipv6-link-local | 22,500 | yes | 22,500 | 0 | 0 | 0 | -100.00% | = | 62,500 | +177.78% |
| loopback-tcp | n/a |  | 0 | 0 | 0 | 0 |  | = | 0 |  |
| icmp-ping | n/a |  | 0 | 0 | 0 | 0 |  | = | 0 |  |
| short-lived-processes | n/a |  | 20,151,784 | 20,151,784 | 20,151,784 | 20,151,784 |  | 0.00% | 20,351,872 |  |
| setting-public-only | 5,014,812 | yes | 5,014,812 | 5,001,296 | 5,001,296 | 5,001,296 | -0.27% | 0.00% | 5,065,878 | +1.02% |
| setting-private-only | 5,014,792 | yes | 5,014,792 | 13,500 | 13,500 | 13,500 | -99.73% | 0.00% | 5,073,272 | +1.17% |

## Benchmark traffic only: sent (upload)

The traffic the benchmark generated, by its own process. "Counted by the sender" is the TCP/UDP payload the load generator moved, exact where marked. "ONM" is the app's row for the benchmark's programs.

| Window | Counted by the sender | Exact | Kernel trace | Kernel, kept by the app's filter | ONM | ONM database | ONM vs sender | ONM vs kernel kept | Windows (per app) | Windows vs sender |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| tcp-http-download-1 | 135 | yes | 135 | 135 | 135 | 135 | 0.00% | 0.00% | 203,031 | +150293.33% |
| tcp-https-download-1 | 684 | yes | 684 | 684 | 684 | 684 | 0.00% | 0.00% | 159,804 | +23263.16% |
| tcp-http-upload-1 | 25,000,185 | yes | 25,000,185 | 25,000,185 | 25,000,185 | 25,000,185 | 0.00% | 0.00% | 26,596,593 | +6.39% |
| tcp-https-upload-1 | 25,034,306 | yes | 25,034,306 | 25,034,306 | 25,034,306 | 25,034,306 | 0.00% | 0.00% | 26,862,434 | +7.30% |
| udp-http3-download-1 | n/a |  | 147,944 | 147,944 | 147,944 | 147,944 |  | 0.00% | 298,416 |  |
| tcp-http-download-2 | 135 | yes | 135 | 135 | 135 | 135 | 0.00% | 0.00% | 265,527 | +196586.67% |
| tcp-https-download-2 | 684 | yes | 684 | 684 | 684 | 684 | 0.00% | 0.00% | 253,404 | +36947.37% |
| tcp-http-upload-2 | 25,000,185 | yes | 25,000,185 | 25,000,185 | 25,000,185 | 25,000,185 | 0.00% | 0.00% | 31,575,950 | +26.30% |
| tcp-https-upload-2 | 25,034,306 | yes | 25,034,306 | 25,034,306 | 25,034,306 | 25,034,306 | 0.00% | 0.00% | 26,553,098 | +6.07% |
| udp-http3-download-2 | n/a |  | 144,110 | 144,110 | 144,110 | 144,110 |  | 0.00% | 288,942 |  |
| tcp-dual-mode-socket-download | 135 | yes | 135 | 135 | 135 | 135 | 0.00% | 0.00% | 246,567 | +182542.22% |
| tcp-many-short-connections | 138,795 | yes | 138,795 | 138,795 | 138,795 | 138,795 | 0.00% | 0.00% | 206,655 | +48.89% |
| udp-dns-public-connected | 29,000 | yes | 29,000 | 29,000 | 29,000 | 29,000 | 0.00% | 0.00% | 89,000 | +206.90% |
| udp-dns-public-unconnected | 29,000 | yes | 29,000 | 29,000 | 29,000 | 29,000 | 0.00% | 0.00% | 89,000 | +206.90% |
| udp-dns-private | 29,000 | yes | 29,000 | 29,000 | 29,000 | 29,000 | 0.00% | 0.00% | 89,000 | +206.90% |
| tcp-http-private | 10,500 | yes | 10,500 | 10,500 | 10,500 | 10,500 | 0.00% | 0.00% | 39,372 | +274.97% |
| udp-dns-ipv6-tracked-address | 145 | no | 145 | 145 | 145 | 145 | 0.00% | 0.00% | 545 | +275.86% |
| udp-dns-ipv6-other-address | 145 | no | 145 | 0 | 0 | 0 | -100.00% | = | 545 | +275.86% |
| udp-dns-ipv6-link-local | 14,500 | yes | 14,500 | 0 | 0 | 0 | -100.00% | = | 54,500 | +275.86% |
| loopback-tcp | n/a |  | 0 | 0 | 0 | 0 |  | = | 0 |  |
| icmp-ping | n/a |  | 0 | 0 | 0 | 0 |  | = | 0 |  |
| short-lived-processes | n/a |  | 14,160 | 14,160 | 13,680 | 13,680 |  | -3.39% | 174,156 |  |
| setting-public-only | 8,834 | yes | 8,834 | 134 | 134 | 134 | -98.48% | 0.00% | 57,302 | +548.65% |
| setting-private-only | 8,834 | yes | 8,834 | 8,700 | 8,700 | 8,700 | -1.52% | 0.00% | 66,218 | +649.58% |

## Whole machine: received

Everything on the monitored adapter during each window, benchmark and background together. "Adapter" is the interface byte counter. "Windows (connection)" comes from Windows' per-minute series, moved back by the minute it runs late. The meters do not read at the same instant, so a second or two of background traffic can land in a neighbouring window; the Total row is free of that.

| Window | Setting | ONM (all processes) | Kernel, kept by the app's filter | Kernel, all non-loopback | Adapter counter | Windows (connection) | Windows (sum of apps) | ONM vs adapter | Windows apps vs adapter | ONM vs Windows apps |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| idle-start | Both | 59,124 | 76,828 | 147,840 | 184,191 | 210,597 | 144,265 | -67.90% | -21.68% | -59.02% |
| tcp-http-download-1 | Both | 25,073,153 | 25,055,927 | 25,072,615 | 25,304,970 | 25,383,995 | 25,333,701 | -0.92% | +0.11% | -1.03% |
| tcp-https-download-1 | Both | 25,102,259 | 25,101,781 | 25,221,849 | 25,344,290 | 25,411,453 | 25,326,764 | -0.95% | -0.07% | -0.89% |
| tcp-http-upload-1 | Both | 146,358 | 146,358 | 239,062 | 398,367 | 464,417 | 389,977 | -63.26% | -2.11% | -62.47% |
| tcp-https-upload-1 | Both | 18,494 | 18,494 | 116,642 | 287,725 | 359,965 | 292,062 | -93.57% | +1.51% | -93.67% |
| udp-http3-download-1 | Both | 25,640,262 | 25,640,262 | 25,696,950 | 26,468,443 | 26,985,724 | 26,919,948 | -3.13% | +1.71% | -4.75% |
| tcp-http-download-2 | Both | 25,068,442 | 25,068,592 | 25,223,276 | 25,367,059 | 25,453,981 | 25,354,761 | -1.18% | -0.05% | -1.13% |
| tcp-https-download-2 | Both | 25,160,388 | 25,160,238 | 25,189,294 | 25,410,589 | 25,490,743 | 25,434,799 | -0.98% | +0.10% | -1.08% |
| tcp-http-upload-2 | Both | 94,041 | 94,041 | 145,469 | 370,906 | 441,556 | 385,793 | -74.65% | +4.01% | -75.62% |
| tcp-https-upload-2 | Both | 25,210 | 25,210 | 43,126 | 252,536 | 316,718 | 269,773 | -90.02% | +6.83% | -90.66% |
| udp-http3-download-2 | Both | 25,631,306 | 25,631,306 | 25,690,402 | 26,361,558 | 26,962,808 | 26,908,332 | -2.77% | +2.07% | -4.75% |
| tcp-dual-mode-socket-download | Both | 25,007,601 | 25,007,601 | 25,037,837 | 25,234,926 | 25,305,752 | 25,258,706 | -0.90% | +0.09% | -0.99% |
| tcp-many-short-connections | Both | 302,497 | 302,497 | 365,525 | 453,527 | 493,203 | 415,780 | -33.30% | -8.32% | -27.25% |
| udp-dns-public-connected | Both | 324,176 | 324,176 | 388,440 | 451,922 | 491,132 | 428,104 | -28.27% | -5.27% | -24.28% |
| udp-dns-public-unconnected | Both | 72,199 | 72,199 | 207,163 | 200,254 | 233,212 | 152,261 | -63.95% | -23.97% | -52.58% |
| udp-dns-private | Both | 50,424 | 50,424 | 76,552 | 142,050 | 172,410 | 124,840 | -64.50% | -12.12% | -59.61% |
| tcp-http-private | Both | 181,656 | 181,656 | 317,348 | 303,651 | 329,139 | 234,914 | -40.18% | -22.64% | -22.67% |
| udp-dns-ipv6-tracked-address | Both | 122,827 | 122,827 | 378,847 | 261,101 | 287,195 | 148,419 | -52.96% | -43.16% | -17.24% |
| udp-dns-ipv6-other-address | Both | 188,206 | 188,206 | 505,118 | 347,411 | 375,215 | 214,557 | -45.83% | -38.24% | -12.28% |
| udp-dns-ipv6-link-local | Both | 91,486 | 91,486 | 256,858 | 261,419 | 294,167 | 182,375 | -65.00% | -30.24% | -49.84% |
| loopback-tcp | Both | 15,569 | 15,569 | 159,213 | 87,847 | 99,403 | 12,661 | -82.28% | -85.59% | +22.97% |
| icmp-ping | Both | 19,565 | 19,565 | 114,357 | 237,740 | 251,258 | 184,310 | -91.77% | -22.47% | -89.38% |
| short-lived-processes | Both | 20,236,248 | 20,236,248 | 20,252,664 | 20,435,029 | 20,496,535 | 20,452,249 | -0.97% | +0.08% | -1.06% |
| setting-public-only | Public | 5,123,264 | 5,123,264 | 5,194,313 | 5,240,524 | 5,267,920 | 5,211,472 | -2.24% | -0.55% | -1.69% |
| setting-private-only | Private | 16,860 | 16,860 | 5,068,338 | 5,133,144 | 5,160,360 | 5,115,544 | -99.67% | -0.34% | -99.67% |
| idle-end | Both | 3,850 | 3,850 | 63,714 | 59,481 | 70,623 | 13,147 | -93.53% | -77.90% | -70.72% |
| **Total** |  | 203,775,465 | 203,775,465 | 211,172,812 | 214,600,660 | 216,809,481 | 214,909,514 | -5.04% | +0.14% | -5.18% |

## Whole machine: sent

Everything on the monitored adapter during each window, benchmark and background together. "Adapter" is the interface byte counter. "Windows (connection)" comes from Windows' per-minute series, moved back by the minute it runs late. The meters do not read at the same instant, so a second or two of background traffic can land in a neighbouring window; the Total row is free of that.

| Window | Setting | ONM (all processes) | Kernel, kept by the app's filter | Kernel, all non-loopback | Adapter counter | Windows (connection) | Windows (sum of apps) | ONM vs adapter | Windows apps vs adapter | ONM vs Windows apps |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| idle-start | Both | 38,813 | 43,923 | 43,923 | 99,884 | 116,534 | 113,402 | -61.14% | +13.53% | -65.77% |
| tcp-http-download-1 | Both | 56,889 | 51,779 | 51,779 | 248,803 | 316,915 | 312,707 | -77.13% | +25.68% | -81.81% |
| tcp-https-download-1 | Both | 56,659 | 56,659 | 56,659 | 220,266 | 275,022 | 272,010 | -74.28% | +23.49% | -79.17% |
| tcp-http-upload-1 | Both | 25,141,315 | 25,141,315 | 25,141,315 | 26,438,635 | 26,773,381 | 26,768,977 | -4.91% | +1.25% | -6.08% |
| tcp-https-upload-1 | Both | 25,063,365 | 25,063,365 | 25,063,365 | 26,575,851 | 26,909,463 | 26,906,187 | -5.69% | +1.24% | -6.85% |
| udp-http3-download-1 | Both | 250,644 | 250,644 | 253,656 | 395,707 | 457,125 | 428,502 | -36.66% | +8.29% | -41.51% |
| tcp-http-download-2 | Both | 69,306 | 69,777 | 71,961 | 302,109 | 380,037 | 356,769 | -77.06% | +18.09% | -80.57% |
| tcp-https-download-2 | Both | 60,701 | 60,230 | 61,798 | 276,988 | 348,929 | 332,640 | -78.09% | +20.09% | -81.75% |
| tcp-http-upload-2 | Both | 25,024,629 | 25,024,629 | 25,024,689 | 31,229,044 | 31,620,437 | 31,614,021 | -19.87% | +1.23% | -20.84% |
| tcp-https-upload-2 | Both | 25,054,130 | 25,054,130 | 25,054,130 | 26,258,007 | 26,586,777 | 26,582,665 | -4.58% | +1.24% | -5.75% |
| udp-http3-download-2 | Both | 183,889 | 183,889 | 183,889 | 297,061 | 346,939 | 343,807 | -38.10% | +15.74% | -46.51% |
| tcp-dual-mode-socket-download | Both | 16,971 | 16,971 | 16,971 | 213,419 | 276,743 | 272,355 | -92.05% | +27.62% | -93.77% |
| tcp-many-short-connections | Both | 158,602 | 158,602 | 158,602 | 230,027 | 253,445 | 237,605 | -31.05% | +3.29% | -33.25% |
| udp-dns-public-connected | Both | 455,864 | 455,864 | 455,864 | 545,487 | 578,949 | 572,225 | -16.43% | +4.90% | -20.33% |
| udp-dns-public-unconnected | Both | 47,716 | 47,716 | 47,716 | 106,667 | 130,012 | 126,724 | -55.27% | +18.80% | -62.35% |
| udp-dns-private | Both | 47,591 | 47,591 | 47,591 | 100,520 | 123,129 | 119,029 | -52.66% | +18.41% | -60.02% |
| tcp-http-private | Both | 36,183 | 36,183 | 36,183 | 77,772 | 91,434 | 79,950 | -53.48% | +2.80% | -54.74% |
| udp-dns-ipv6-tracked-address | Both | 103,372 | 103,372 | 106,704 | 155,496 | 172,557 | 141,272 | -33.52% | -9.15% | -26.83% |
| udp-dns-ipv6-other-address | Both | 88,543 | 88,543 | 91,224 | 134,759 | 150,066 | 123,527 | -34.30% | -8.33% | -28.32% |
| udp-dns-ipv6-link-local | Both | 81,292 | 81,292 | 98,268 | 163,919 | 184,863 | 161,994 | -50.41% | -1.17% | -49.82% |
| loopback-tcp | Both | 16,726 | 16,726 | 16,846 | 24,756 | 27,744 | 22,176 | -32.44% | -10.42% | -24.58% |
| icmp-ping | Both | 22,428 | 22,428 | 22,428 | 185,464 | 190,738 | 186,622 | -87.91% | +0.62% | -87.98% |
| short-lived-processes | Both | 304,485 | 304,485 | 304,485 | 449,797 | 497,551 | 492,211 | -32.31% | +9.43% | -38.14% |
| setting-public-only | Public | 47,628 | 47,628 | 62,886 | 111,876 | 130,470 | 125,854 | -57.43% | +12.49% | -62.16% |
| setting-private-only | Private | 14,772 | 14,772 | 37,228 | 92,125 | 111,817 | 108,517 | -83.97% | +17.79% | -86.39% |
| idle-end | Both | 16,535 | 16,535 | 16,535 | 25,408 | 28,648 | 24,788 | -34.92% | -2.44% | -33.29% |
| **Total** |  | 102,459,048 | 102,459,048 | 102,526,695 | 114,959,847 | 117,079,725 | 116,826,536 | -10.87% | +1.62% | -12.30% |

## Network stack counters

TCP segments and UDP datagrams the Windows network stack handled in each window (whole machine, loopback included), with the benchmark's payload next to them.

| Window | TCP segments received | TCP segments sent | of which sent again | UDP datagrams received | UDP datagrams sent | Adapter packets in | Adapter packets out | Benchmark payload received | Benchmark payload sent |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| idle-start | 879 | 640 | 0 | 356 | 42 | 1,467 | 901 | 0 | 0 |
| tcp-http-download-1 | 3,798 | 3,516 | 1 | 127 | 47 | 4,397 | 3,763 | 25,001,509 | 135 |
| tcp-https-download-1 | 3,076 | 2,817 | 0 | 537 | 38 | 3,736 | 3,013 | 25,040,523 | 684 |
| tcp-http-upload-1 | 3,004 | 18,164 | 223 | 472 | 48 | 3,613 | 1,063 | 1,091 | 25,000,185 |
| tcp-https-upload-1 | 3,375 | 17,963 | 367 | 341 | 42 | 3,925 | 822 | 4,543 | 25,034,306 |
| udp-http3-download-1 | 288 | 222 | 17 | 21,705 | 2,905 | 21,912 | 3,317 | 25,537,297 | 147,944 |
| tcp-http-download-2 | 3,955 | 3,855 | 31 | 912 | 208 | 4,776 | 4,260 | 25,001,507 | 135 |
| tcp-https-download-2 | 3,807 | 3,654 | 20 | 397 | 157 | 4,440 | 3,965 | 25,040,221 | 684 |
| tcp-http-upload-2 | 3,353 | 17,949 | 3,625 | 216 | 45 | 3,871 | 1,233 | 1,093 | 25,000,185 |
| tcp-https-upload-2 | 3,010 | 17,949 | 158 | 116 | 44 | 3,505 | 759 | 4,537 | 25,034,306 |
| udp-http3-download-2 | 167 | 101 | 0 | 21,238 | 2,564 | 21,528 | 2,753 | 25,536,824 | 144,110 |
| tcp-dual-mode-socket-download | 3,457 | 3,359 | 4 | 231 | 42 | 3,951 | 3,512 | 25,001,506 | 135 |
| tcp-many-short-connections | 1,626 | 1,127 | 4 | 296 | 40 | 2,188 | 1,293 | 292,647 | 138,795 |
| udp-dns-public-connected | 524 | 546 | 0 | 1,361 | 1,104 | 2,183 | 1,606 | 61,000 | 29,000 |
| udp-dns-public-unconnected | 210 | 44 | 0 | 1,487 | 1,043 | 1,831 | 1,294 | 61,000 | 29,000 |
| udp-dns-private | 172 | 31 | 0 | 1,201 | 1,045 | 1,682 | 1,246 | 45,016 | 29,000 |
| tcp-http-private | 766 | 543 | 0 | 621 | 41 | 1,416 | 749 | 168,200 | 10,500 |
| udp-dns-ipv6-tracked-address | 355 | 236 | 20 | 1,489 | 320 | 1,366 | 843 | 0 | 145 |
| udp-dns-ipv6-other-address | 356 | 255 | 32 | 1,552 | 249 | 1,487 | 771 | 0 | 145 |
| udp-dns-ipv6-link-local | 271 | 198 | 20 | 1,565 | 720 | 1,784 | 1,106 | 22,500 | 14,500 |
| loopback-tcp | 2,351 | 2,335 | 21 | 605 | 41 | 642 | 160 | 0 | 0 |
| icmp-ping | 62 | 51 | 0 | 384 | 44 | 751 | 284 | 0 | 0 |
| short-lived-processes | 2,942 | 2,543 | 0 | 121 | 51 | 3,417 | 2,460 | 20,151,784 | 14,160 |
| setting-public-only | 668 | 530 | 1 | 540 | 368 | 1,522 | 1,011 | 5,014,812 | 8,834 |
| setting-private-only | 711 | 625 | 1 | 451 | 347 | 1,512 | 1,083 | 5,014,792 | 8,834 |
| idle-end | 96 | 25 | 0 | 230 | 42 | 619 | 174 | 0 | 0 |

## Windows' own entries

What Windows attributes to its "System" entry and to its entry without a name, next to the benchmark's programs.

| Window | Benchmark programs: received | sent | System: received | sent | No name: received | sent | All other apps: received | sent |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| idle-start | 0 | 0 | 4,070 | 8,117 | 1,094 | 899 | 139,101 | 104,386 |
| tcp-http-download-1 | 25,209,529 | 203,031 | 4,160 | 8,768 | 497 | 467 | 119,515 | 100,441 |
| tcp-https-download-1 | 25,206,291 | 159,804 | 3,680 | 7,466 | 944 | 478 | 115,849 | 104,262 |
| tcp-http-upload-1 | 214,137 | 26,596,593 | 4,120 | 8,334 | 12,425 | 3,480 | 159,295 | 160,570 |
| tcp-https-upload-1 | 262,121 | 26,862,434 | 3,780 | 7,900 | 2,624 | 2,858 | 23,537 | 32,995 |
| udp-http3-download-1 | 26,798,617 | 298,416 | 10,070 | 18,066 | 5,269 | 5,231 | 105,992 | 106,789 |
| tcp-http-download-2 | 25,270,367 | 265,527 | 7,950 | 13,038 | 12,177 | 9,688 | 64,267 | 68,516 |
| tcp-https-download-2 | 25,299,085 | 253,404 | 6,580 | 13,073 | 2,667 | 2,974 | 126,467 | 63,189 |
| tcp-http-upload-2 | 279,215 | 31,575,950 | 3,720 | 7,900 | 1,100 | 632 | 101,758 | 29,539 |
| tcp-https-upload-2 | 238,459 | 26,553,098 | 3,968 | 8,117 | 11,173 | 2,105 | 16,173 | 19,345 |
| udp-http3-download-2 | 26,797,184 | 288,942 | 3,950 | 8,117 | 1,274 | 532 | 105,924 | 46,216 |
| tcp-dual-mode-socket-download | 25,242,574 | 246,567 | 3,960 | 7,988 | 436 | 283 | 11,736 | 17,517 |
| tcp-many-short-connections | 394,077 | 206,655 | 3,780 | 7,900 | 506 | 398 | 17,417 | 22,652 |
| udp-dns-public-connected | 121,000 | 89,000 | 4,220 | 8,768 | 1,734 | 1,065 | 301,150 | 473,392 |
| udp-dns-public-unconnected | 121,000 | 89,000 | 4,340 | 8,856 | 2,228 | 2,412 | 24,693 | 26,456 |
| udp-dns-private | 105,016 | 89,000 | 4,340 | 8,768 | 228 | 185 | 15,256 | 21,076 |
| tcp-http-private | 206,078 | 39,372 | 4,120 | 8,422 | 749 | 332 | 23,967 | 31,824 |
| udp-dns-ipv6-tracked-address | 0 | 545 | 10,800 | 19,576 | 6,877 | 6,899 | 130,742 | 114,252 |
| udp-dns-ipv6-other-address | 0 | 545 | 9,090 | 17,626 | 5,588 | 5,727 | 199,879 | 99,629 |
| udp-dns-ipv6-link-local | 62,500 | 54,500 | 7,950 | 14,800 | 13,697 | 6,078 | 98,228 | 86,616 |
| loopback-tcp | 0 | 0 | 3,560 | 7,642 | 2,063 | 844 | 7,038 | 13,690 |
| icmp-ping | 0 | 0 | 162,960 | 166,812 | 222 | 112 | 21,128 | 19,698 |
| short-lived-processes | 20,351,872 | 174,156 | 4,060 | 8,510 | 7,784 | 3,942 | 88,533 | 305,603 |
| setting-public-only | 5,065,878 | 57,302 | 3,780 | 7,812 | 3,822 | 2,134 | 137,992 | 58,606 |
| setting-private-only | 5,073,272 | 66,218 | 3,900 | 7,988 | 1,627 | 1,062 | 36,745 | 33,249 |
| idle-end | 0 | 0 | 3,890 | 8,117 | 144 | 112 | 9,113 | 16,559 |

## Kernel trace by category, whole run

How the app's filter sorts every TCP/UDP event: "counted" is kept with the setting on Both (the suffix is the half the Private or Public setting keeps), "skipped" is dropped, with the reason.

| Category | Protocol | IP | Received | Sent | Receive events | Send events |
|---|---:|---:|---:|---:|---:|---:|
| counted:multicast-as-public | UDP | IPv4 | 32,320 | 28,488 | 808 | 374 |
| counted:private | TCP | IPv4 | 168,200 | 10,500 | 101 | 100 |
| counted:private | UDP | IPv4 | 196,511 | 263,710 | 3,234 | 3,237 |
| counted:private | UDP | IPv6 | 0 | 145 | 0 | 5 |
| counted:public | TCP | IPv4 | 157,206,419 | 101,826,198 | 11,850 | 5,105 |
| counted:public | UDP | IPv4 | 51,216,670 | 367,721 | 44,067 | 7,164 |
| skipped:loopback | TCP | IPv4 | 50,000,000 | 50,000,000 | 797 | 763 |
| skipped:multicast-or-broadcast-received | UDP | IPv4 | 1,152,700 | 0 | 4,500 | 0 |
| skipped:multicast-or-broadcast-received | UDP | IPv6 | 1,145,172 | 0 | 4,480 | 0 |
| skipped:other-local-address | UDP | IPv6 | 54,820 | 29,933 | 1,308 | 857 |

## Benchmark traffic by category, per window

| Window | Category | Protocol | IP | Received | Sent | Receive events | Send events |
|---|---:|---:|---:|---:|---:|---:|---:|
| tcp-http-download-1 | counted:public | TCP | IPv4 | 25,001,509 | 135 | 534 | 1 |
| tcp-https-download-1 | counted:public | TCP | IPv4 | 25,040,523 | 684 | 1,924 | 3 |
| tcp-http-upload-1 | counted:public | TCP | IPv4 | 1,091 | 25,000,185 | 1 | 383 |
| tcp-https-upload-1 | counted:public | TCP | IPv4 | 4,543 | 25,034,306 | 3 | 1,529 |
| udp-http3-download-1 | counted:public | UDP | IPv4 | 25,537,297 | 147,944 | 21,022 | 2,610 |
| tcp-http-download-2 | counted:public | TCP | IPv4 | 25,001,507 | 135 | 479 | 1 |
| tcp-https-download-2 | counted:public | TCP | IPv4 | 25,040,221 | 684 | 2,755 | 3 |
| tcp-http-upload-2 | counted:public | TCP | IPv4 | 1,093 | 25,000,185 | 1 | 383 |
| tcp-https-upload-2 | counted:public | TCP | IPv4 | 4,537 | 25,034,306 | 2 | 1,529 |
| udp-http3-download-2 | counted:public | UDP | IPv4 | 25,536,824 | 144,110 | 21,006 | 2,516 |
| tcp-dual-mode-socket-download | counted:public | TCP | IPv4 | 25,001,506 | 135 | 506 | 1 |
| tcp-many-short-connections | counted:public | TCP | IPv4 | 292,647 | 138,795 | 325 | 450 |
| udp-dns-public-connected | counted:public | UDP | IPv4 | 61,000 | 29,000 | 1,000 | 1,000 |
| udp-dns-public-unconnected | counted:public | UDP | IPv4 | 61,000 | 29,000 | 1,000 | 1,000 |
| udp-dns-private | counted:private | UDP | IPv4 | 45,016 | 29,000 | 1,000 | 1,000 |
| tcp-http-private | counted:private | TCP | IPv4 | 168,200 | 10,500 | 101 | 100 |
| udp-dns-ipv6-tracked-address | counted:private | UDP | IPv6 | 0 | 145 | 0 | 5 |
| udp-dns-ipv6-other-address | skipped:other-local-address | UDP | IPv6 | 0 | 145 | 0 | 5 |
| udp-dns-ipv6-link-local | skipped:other-local-address | UDP | IPv6 | 22,500 | 14,500 | 500 | 500 |
| loopback-tcp | skipped:loopback | TCP | IPv4 | 50,000,000 | 50,000,000 | 797 | 763 |
| short-lived-processes | counted:public | TCP | IPv4 | 20,151,784 | 14,160 | 2,097 | 80 |
| setting-public-only | counted:private | UDP | IPv4 | 13,516 | 8,700 | 300 | 300 |
| setting-public-only | counted:public | TCP | IPv4 | 5,001,296 | 134 | 114 | 1 |
| setting-private-only | counted:private | UDP | IPv4 | 13,500 | 8,700 | 300 | 300 |
| setting-private-only | counted:public | TCP | IPv4 | 5,001,292 | 134 | 115 | 1 |

## Process names

The name the kernel trace resolved for the benchmark's process ids (an empty name becomes "System" in the app), next to the app's own "System" row for the window.

| Window | Name resolved | Received | Sent | ONM "System" row received | ONM "System" row sent |
|---|---:|---:|---:|---:|---:|
| tcp-http-download-1 | OpenNetMeter.AccuracyBenchmark | 25,001,509 | 135 | 2,150 | 6,751 |
| tcp-https-download-1 | OpenNetMeter.AccuracyBenchmark | 25,040,523 | 684 | 1,700 | 5,338 |
| tcp-http-upload-1 | OpenNetMeter.AccuracyBenchmark | 1,091 | 25,000,185 | 1,900 | 5,966 |
| tcp-https-upload-1 | OpenNetMeter.AccuracyBenchmark | 4,543 | 25,034,306 | 1,800 | 5,652 |
| udp-http3-download-1 | OpenNetMeter.AccuracyBenchmark | 25,537,297 | 147,944 | 5,200 | 16,328 |
| tcp-http-download-2 | OpenNetMeter.AccuracyBenchmark | 25,001,507 | 135 | 4,000 | 12,560 |
| tcp-https-download-2 | OpenNetMeter.AccuracyBenchmark | 25,040,221 | 684 | 3,250 | 10,205 |
| tcp-http-upload-2 | OpenNetMeter.AccuracyBenchmark | 1,093 | 25,000,185 | 1,800 | 5,652 |
| tcp-https-upload-2 | OpenNetMeter.AccuracyBenchmark | 4,537 | 25,034,306 | 1,850 | 5,809 |
| udp-http3-download-2 | OpenNetMeter.AccuracyBenchmark | 25,536,824 | 144,110 | 1,750 | 5,495 |
| tcp-dual-mode-socket-download | OpenNetMeter.AccuracyBenchmark | 25,001,506 | 135 | 1,900 | 5,966 |
| tcp-many-short-connections | OpenNetMeter.AccuracyBenchmark | 292,647 | 138,795 | 1,800 | 5,652 |
| udp-dns-public-connected | OpenNetMeter.AccuracyBenchmark | 61,000 | 29,000 | 1,850 | 5,809 |
| udp-dns-public-unconnected | OpenNetMeter.AccuracyBenchmark | 61,000 | 29,000 | 2,100 | 6,594 |
| udp-dns-private | OpenNetMeter.AccuracyBenchmark | 45,016 | 29,000 | 2,050 | 6,437 |
| tcp-http-private | OpenNetMeter.AccuracyBenchmark | 168,200 | 10,500 | 1,900 | 5,966 |
| udp-dns-ipv6-tracked-address | OpenNetMeter.AccuracyBenchmark | 0 | 145 | 5,650 | 17,741 |
| udp-dns-ipv6-other-address | OpenNetMeter.AccuracyBenchmark | 0 | 145 | 4,600 | 14,444 |
| udp-dns-ipv6-link-local | OpenNetMeter.AccuracyBenchmark | 22,500 | 14,500 | 3,750 | 11,775 |
| loopback-tcp | OpenNetMeter.AccuracyBenchmark | 0 | 0 | 1,800 | 5,652 |
| short-lived-processes | (not resolved) | 0 | 480 | 1,800 | 6,132 |
| short-lived-processes | curl | 20,151,784 | 13,680 | 1,800 | 6,132 |
| setting-public-only | OpenNetMeter.AccuracyBenchmark | 5,014,812 | 8,834 | 0 | 0 |
| setting-private-only | OpenNetMeter.AccuracyBenchmark | 5,014,792 | 8,834 | 1,800 | 5,652 |

## Loads

| Window | Load | OK | Seconds | Body down | Body up | TCP received | TCP sent | UDP received | UDP sent | ICMP received | ICMP sent | Notes |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| tcp-http-download-1 | http-down | yes | 0.7 | 25,000,000 | 0 | 25,001,509 | 135 | 0 | 0 | 0 | 0 | http GET x1, IPv4 socket, last status 200 |
| tcp-https-download-1 | https-down | yes | 0.9 | 25,000,000 | 0 | 25,040,523 | 684 | 0 | 0 | 0 | 0 | https GET x1, IPv4 socket, last status 200 |
| tcp-http-upload-1 | http-up | yes | 0.7 | 0 | 25,000,000 | 1,091 | 25,000,185 | 0 | 0 | 0 | 0 | http POST x1, IPv4 socket, last status 200 |
| tcp-https-upload-1 | https-up | yes | 0.7 | 0 | 25,000,000 | 4,543 | 25,034,306 | 0 | 0 | 0 | 0 | https POST x1, IPv4 socket, last status 200 |
| udp-http3-download-1 | h3-down | yes | 1.1 | 25,000,000 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | HTTP/3.0 status 206 |
| tcp-http-download-2 | http-down | yes | 0.5 | 25,000,000 | 0 | 25,001,507 | 135 | 0 | 0 | 0 | 0 | http GET x1, IPv4 socket, last status 200 |
| tcp-https-download-2 | https-down | yes | 2.5 | 25,000,000 | 0 | 25,040,221 | 684 | 0 | 0 | 0 | 0 | https GET x1, IPv4 socket, last status 200 |
| tcp-http-upload-2 | http-up | yes | 1.0 | 0 | 25,000,000 | 1,093 | 25,000,185 | 0 | 0 | 0 | 0 | http POST x1, IPv4 socket, last status 200 |
| tcp-https-upload-2 | https-up | yes | 0.7 | 0 | 25,000,000 | 4,537 | 25,034,306 | 0 | 0 | 0 | 0 | https POST x1, IPv4 socket, last status 200 |
| udp-http3-download-2 | h3-down | yes | 1.0 | 25,000,000 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | HTTP/3.0 status 206 |
| tcp-dual-mode-socket-download | http-down-dual | yes | 0.5 | 25,000,000 | 0 | 25,001,506 | 135 | 0 | 0 | 0 | 0 | http GET x1, dual-mode IPv6 socket to an IPv4 address, last status 200 |
| tcp-many-short-connections | https-many | yes | 13.5 | 34,195 | 0 | 292,647 | 138,795 | 0 | 0 | 0 | 0 | https GET x150, IPv4 socket, last status 200 |
| udp-dns-public-connected | dns-public | yes | 11.7 | 0 | 0 | 0 | 0 | 61,000 | 29,000 | 0 | 0 | 1000 DNS A queries for example.com to a public IPv4 server, connected socket, 0 unanswered |
| udp-dns-public-unconnected | dns-public-unconnected | yes | 8.8 | 0 | 0 | 0 | 0 | 61,000 | 29,000 | 0 | 0 | 1000 DNS A queries for example.com to a public IPv4 server, unconnected (wildcard-bound) socket, 0 unanswered |
| udp-dns-private | dns-private | yes | 3.4 | 0 | 0 | 0 | 0 | 45,016 | 29,000 | 0 | 0 | 1000 DNS A queries for example.com to a private IPv4 server, connected socket, 0 unanswered |
| tcp-http-private | http-private | yes | 0.6 | 131,000 | 0 | 168,200 | 10,500 | 0 | 0 | 0 | 0 | http GET x100, IPv4 socket, last status 200 |
| udp-dns-ipv6-tracked-address | dns-v6-tracked | NO | 6.6 | 0 | 0 | 0 | 0 | 0 | 145 | 0 | 0 | 500 DNS A queries for example.com to a private IPv6 server, unconnected, bound to one of the adapter's addresses socket, 5 unanswered IOException: no DNS query was answered |
| udp-dns-ipv6-other-address | dns-v6-other | NO | 6.6 | 0 | 0 | 0 | 0 | 0 | 145 | 0 | 0 | 500 DNS A queries for example.com to a private IPv6 server, unconnected, bound to one of the adapter's addresses socket, 5 unanswered IOException: no DNS query was answered |
| udp-dns-ipv6-link-local | dns-v6-link-local | yes | 2.2 | 0 | 0 | 0 | 0 | 22,500 | 14,500 | 0 | 0 | 500 DNS A queries for example.com to a private IPv6 server, connected socket, 0 unanswered |
| loopback-tcp | loopback | yes | 0.1 | 0 | 0 | 50,000,000 | 50,000,000 | 0 | 0 | 0 | 0 | one TCP connection to 127.0.0.1, both ends in this process |
| icmp-ping | icmp | yes | 9.3 | 0 | 0 | 0 | 0 | 0 | 0 | 150,000 | 150,000 | 150 echo requests with 1000 payload bytes each, 0 without a reply |
| short-lived-processes | curl | yes | 4.7 | 20,000,000 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 20 curl.exe processes, 0.23 s each on average, 0 failed |
| setting-public-only | http-down-public | yes | 0.3 | 5,000,000 | 0 | 5,001,296 | 134 | 0 | 0 | 0 | 0 | http GET x1, IPv4 socket, last status 200 |
| setting-public-only | dns-private | yes | 2.2 | 0 | 0 | 0 | 0 | 13,516 | 8,700 | 0 | 0 | 300 DNS A queries for example.com to a private IPv4 server, connected socket, 0 unanswered |
| setting-private-only | http-down-public | yes | 0.2 | 5,000,000 | 0 | 5,001,292 | 134 | 0 | 0 | 0 | 0 | http GET x1, IPv4 socket, last status 200 |
| setting-private-only | dns-private | yes | 2.1 | 0 | 0 | 0 | 0 | 13,500 | 8,700 | 0 | 0 | 300 DNS A queries for example.com to a private IPv4 server, connected socket, 0 unanswered |

## Checks

- After capture stopped, handed to the UI: 203,785,890 received, 102,524,739 sent; in the database: 203,785,890 received, 102,524,739 sent (identical).
- One-second batches raised: 1,587. ETW events lost: 0 in the app's session, 0 in the trace's.
- TCP segments the network stack sent during the run: 99,278, of which sent again: 4,545.
- Adapter packets: 103,521 in, 43,441 out.

## Windows' connection usage per minute

As Windows returns it, next to what the adapter counted during the same minute. Windows' entries run one minute late.

| Minute starting | Windows: received | Windows: sent | Adapter: received | Adapter: sent | Window |
|---|---:|---:|---:|---:|---:|
| 03:19:00 | 137,832 | 140,034 | 184,191 | 99,884 | idle-start |
| 03:20:00 | 210,597 | 116,534 | 25,304,970 | 248,803 | tcp-http-download-1 |
| 03:21:00 | 25,383,995 | 316,915 | 25,344,290 | 220,266 | tcp-https-download-1 |
| 03:22:00 | 25,411,453 | 275,022 | 398,367 | 26,438,635 | tcp-http-upload-1 |
| 03:23:00 | 464,417 | 26,773,381 | 287,725 | 26,575,851 | tcp-https-upload-1 |
| 03:24:00 | 359,965 | 26,909,463 | 26,468,443 | 395,707 | udp-http3-download-1 |
| 03:25:00 | 26,985,724 | 457,125 | 25,367,059 | 302,109 | tcp-http-download-2 |
| 03:26:00 | 25,453,981 | 380,037 | 25,410,589 | 276,988 | tcp-https-download-2 |
| 03:27:00 | 25,490,743 | 348,929 | 370,906 | 31,229,044 | tcp-http-upload-2 |
| 03:28:00 | 441,556 | 31,620,437 | 252,536 | 26,258,007 | tcp-https-upload-2 |
| 03:29:00 | 316,718 | 26,586,777 | 26,361,558 | 297,061 | udp-http3-download-2 |
| 03:30:00 | 26,962,808 | 346,939 | 25,234,926 | 213,419 | tcp-dual-mode-socket-download |
| 03:31:00 | 25,305,752 | 276,743 | 453,527 | 230,027 | tcp-many-short-connections |
| 03:32:00 | 493,203 | 253,445 | 451,922 | 545,487 | udp-dns-public-connected |
| 03:33:00 | 491,132 | 578,949 | 200,254 | 106,667 | udp-dns-public-unconnected |
| 03:34:00 | 233,212 | 130,012 | 142,050 | 100,520 | udp-dns-private |
| 03:35:00 | 172,410 | 123,129 | 303,651 | 77,772 | tcp-http-private |
| 03:36:00 | 329,139 | 91,434 | 261,101 | 155,496 | udp-dns-ipv6-tracked-address |
| 03:37:00 | 287,195 | 172,557 | 347,411 | 134,759 | udp-dns-ipv6-other-address |
| 03:38:00 | 375,215 | 150,066 | 261,419 | 163,919 | udp-dns-ipv6-link-local |
| 03:39:00 | 294,167 | 184,863 | 87,847 | 24,756 | loopback-tcp |
| 03:40:00 | 99,403 | 27,744 | 237,740 | 185,464 | icmp-ping |
| 03:41:00 | 251,258 | 190,738 | 20,435,029 | 449,797 | short-lived-processes |
| 03:42:00 | 20,496,535 | 497,551 | 5,240,524 | 111,876 | setting-public-only |
| 03:43:00 | 5,267,920 | 130,470 | 5,133,144 | 92,125 | setting-private-only |
| 03:44:00 | 5,160,360 | 111,817 | 59,481 | 25,408 | idle-end |
| 03:45:00 | 70,623 | 28,648 |  |  |  |

