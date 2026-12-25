# OpenNetMeter accuracy benchmark: numbers

- Run: 2026-12-25 02:27 to 02:57 (local time), OpenNetMeter 0.17.0 capture pipeline
- System: Microsoft Windows 10.0.26200; adapter: Realtek 8922AE WiFi 7 PCI-E NIC (Wireless80211)
- Addresses: the app tracks the adapter's private IPv4 address and tracks the temporary (privacy) one of the adapter's 2 non-link-local IPv6 addresses
- Bulk transfer size: 25,000,000 bytes; windows aligned to 60 s
- Private (LAN) DNS server answering: True; router serving HTTP on port 80: True; router answering DNS on its IPv6 link-local address: True; public IPv6 reachable: False
- This network has no working public IPv6, so traffic to the internet over IPv6 could not be measured.
- Windows was asked for its figures once, at 02:57. By then its per-minute series for the connection no longer held anything before 02:33, so the first 5 windows have no connection figure (n/a). Its per-app figures were still complete.

All figures are bytes. "Kernel trace" is an independent ETW session over the same TCP/UDP events the app uses.

## Benchmark traffic only: received (download)

The traffic the benchmark generated, by its own process. "Counted by the sender" is the TCP/UDP payload the load generator moved, exact where marked. "ONM" is the app's row for the benchmark's programs.

| Window | Counted by the sender | Exact | Kernel trace | Kernel, kept by the app's filter | ONM | ONM database | ONM vs sender | ONM vs kernel kept | Windows (per app) | Windows vs sender |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| tcp-http-download-1 | 25,001,497 | yes | 25,001,497 | 25,001,497 | 25,001,497 | 25,001,497 | 0.00% | 0.00% | 25,250,557 | +1.00% |
| tcp-https-download-1 | 25,040,457 | yes | 25,040,457 | 25,040,457 | 25,040,457 | 25,040,457 | 0.00% | 0.00% | 25,271,673 | +0.92% |
| tcp-http-upload-1 | 1,089 | yes | 1,089 | 1,089 | 1,089 | 1,089 | 0.00% | 0.00% | 190,529 | +17395.78% |
| tcp-https-upload-1 | 4,541 | yes | 4,541 | 4,541 | 4,541 | 4,541 | 0.00% | 0.00% | 117,065 | +2477.96% |
| udp-http3-download-1 | n/a |  | 25,537,335 | 25,537,335 | 25,537,335 | 25,537,335 |  | 0.00% | 26,798,235 |  |
| tcp-http-download-2 | 25,001,500 | yes | 25,001,500 | 25,001,500 | 25,001,500 | 25,001,500 | 0.00% | 0.00% | 25,188,352 | +0.75% |
| tcp-https-download-2 | 25,040,635 | yes | 25,040,635 | 25,040,635 | 25,040,635 | 25,040,635 | 0.00% | 0.00% | 25,281,427 | +0.96% |
| tcp-http-upload-2 | 1,083 | yes | 1,083 | 1,083 | 1,083 | 1,083 | 0.00% | 0.00% | 163,005 | +14951.25% |
| tcp-https-upload-2 | 4,542 | yes | 4,542 | 4,542 | 4,542 | 4,542 | 0.00% | 0.00% | 183,366 | +3937.12% |
| udp-http3-download-2 | n/a |  | 25,537,010 | 25,537,010 | 25,537,010 | 25,537,010 |  | 0.00% | 26,798,210 |  |
| tcp-dual-mode-socket-download | 25,001,514 | yes | 25,001,514 | 25,001,514 | 25,001,514 | 25,001,514 | 0.00% | 0.00% | 25,244,166 | +0.97% |
| tcp-many-short-connections | 295,083 | yes | 295,083 | 295,083 | 295,083 | 295,083 | 0.00% | 0.00% | 396,033 | +34.21% |
| udp-dns-public-connected | 61,000 | yes | 61,000 | 61,000 | 61,000 | 61,000 | 0.00% | 0.00% | 121,000 | +98.36% |
| udp-dns-public-unconnected | 61,000 | yes | 61,000 | 61,000 | 61,000 | 61,000 | 0.00% | 0.00% | 121,000 | +98.36% |
| udp-dns-private | 45,016 | yes | 45,016 | 45,016 | 45,016 | 45,016 | 0.00% | 0.00% | 105,016 | +133.29% |
| tcp-http-private | 168,200 | yes | 168,200 | 168,200 | 168,200 | 168,200 | 0.00% | 0.00% | 206,078 | +22.52% |
| udp-dns-ipv6-tracked-address | 0 | no | 0 | 0 | 0 | 0 | = | = | 0 | = |
| udp-dns-ipv6-other-address | 0 | no | 0 | 0 | 0 | 0 | = | = | 0 | = |
| udp-dns-ipv6-link-local | 22,500 | yes | 22,500 | 0 | 0 | 0 | -100.00% | = | 62,500 | +177.78% |
| loopback-tcp | n/a |  | 0 | 0 | 0 | 0 |  | = | 0 |  |
| icmp-ping | n/a |  | 0 | 0 | 0 | 0 |  | = | 0 |  |
| short-lived-processes | n/a |  | 20,151,948 | 20,151,948 | 20,151,948 | 20,151,948 |  | 0.00% | 20,350,359 |  |
| setting-public-only | 5,014,812 | yes | 5,014,812 | 5,001,296 | 5,001,296 | 5,001,296 | -0.27% | 0.00% | 5,080,206 | +1.30% |
| setting-private-only | 5,014,792 | yes | 5,014,792 | 13,500 | 13,500 | 13,500 | -99.73% | 0.00% | 5,081,768 | +1.34% |

## Benchmark traffic only: sent (upload)

The traffic the benchmark generated, by its own process. "Counted by the sender" is the TCP/UDP payload the load generator moved, exact where marked. "ONM" is the app's row for the benchmark's programs.

| Window | Counted by the sender | Exact | Kernel trace | Kernel, kept by the app's filter | ONM | ONM database | ONM vs sender | ONM vs kernel kept | Windows (per app) | Windows vs sender |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| tcp-http-download-1 | 135 | yes | 135 | 135 | 135 | 135 | 0.00% | 0.00% | 245,943 | +182080.00% |
| tcp-https-download-1 | 684 | yes | 684 | 684 | 684 | 684 | 0.00% | 0.00% | 226,980 | +33084.21% |
| tcp-http-upload-1 | 25,000,185 | yes | 25,000,185 | 25,000,185 | 25,000,185 | 25,000,185 | 0.00% | 0.00% | 26,423,213 | +5.69% |
| tcp-https-upload-1 | 25,034,306 | yes | 25,034,306 | 25,034,306 | 25,034,306 | 25,034,306 | 0.00% | 0.00% | 26,325,482 | +5.16% |
| udp-http3-download-1 | n/a |  | 144,275 | 144,275 | 144,275 | 144,275 |  | 0.00% | 290,127 |  |
| tcp-http-download-2 | 135 | yes | 135 | 135 | 135 | 135 | 0.00% | 0.00% | 183,663 | +135946.67% |
| tcp-https-download-2 | 684 | yes | 684 | 684 | 684 | 684 | 0.00% | 0.00% | 269,816 | +39346.78% |
| tcp-http-upload-2 | 25,000,185 | yes | 25,000,185 | 25,000,185 | 25,000,185 | 25,000,185 | 0.00% | 0.00% | 26,452,002 | +5.81% |
| tcp-https-upload-2 | 25,034,306 | yes | 25,034,306 | 25,034,306 | 25,034,306 | 25,034,306 | 0.00% | 0.00% | 26,326,634 | +5.16% |
| udp-http3-download-2 | n/a |  | 146,520 | 146,520 | 146,520 | 146,520 |  | 0.00% | 293,632 |  |
| tcp-dual-mode-socket-download | 135 | yes | 135 | 135 | 135 | 135 | 0.00% | 0.00% | 242,199 | +179306.67% |
| tcp-many-short-connections | 138,795 | yes | 138,795 | 138,795 | 138,795 | 138,795 | 0.00% | 0.00% | 208,215 | +50.02% |
| udp-dns-public-connected | 29,000 | yes | 29,000 | 29,000 | 29,000 | 29,000 | 0.00% | 0.00% | 89,000 | +206.90% |
| udp-dns-public-unconnected | 29,000 | yes | 29,000 | 29,000 | 29,000 | 29,000 | 0.00% | 0.00% | 89,000 | +206.90% |
| udp-dns-private | 29,000 | yes | 29,000 | 29,000 | 29,000 | 29,000 | 0.00% | 0.00% | 89,000 | +206.90% |
| tcp-http-private | 10,500 | yes | 10,500 | 10,500 | 10,500 | 10,500 | 0.00% | 0.00% | 39,588 | +277.03% |
| udp-dns-ipv6-tracked-address | 145 | no | 145 | 145 | 145 | 145 | 0.00% | 0.00% | 545 | +275.86% |
| udp-dns-ipv6-other-address | 145 | no | 145 | 0 | 0 | 0 | -100.00% | = | 545 | +275.86% |
| udp-dns-ipv6-link-local | 14,500 | yes | 14,500 | 0 | 0 | 0 | -100.00% | = | 54,500 | +275.86% |
| loopback-tcp | n/a |  | 0 | 0 | 0 | 0 |  | = | 0 |  |
| icmp-ping | n/a |  | 0 | 0 | 0 | 0 |  | = | 0 |  |
| short-lived-processes | n/a |  | 14,160 | 14,160 | 13,680 | 13,680 |  | -3.39% | 177,900 |  |
| setting-public-only | 8,834 | yes | 8,834 | 134 | 134 | 134 | -98.48% | 0.00% | 72,698 | +722.93% |
| setting-private-only | 8,834 | yes | 8,834 | 8,700 | 8,700 | 8,700 | -1.52% | 0.00% | 74,654 | +745.08% |

## Whole machine: received

Everything on the monitored adapter during each window, benchmark and background together. "Adapter" is the interface byte counter. "Windows (connection)" comes from Windows' per-minute series, moved back by the minute it runs late. The meters do not read at the same instant, so a second or two of background traffic can land in a neighbouring window; the Total row is free of that.

| Window | Setting | ONM (all processes) | Kernel, kept by the app's filter | Kernel, all non-loopback | Adapter counter | Windows (connection) | Windows (sum of apps) | ONM vs adapter | Windows apps vs adapter | ONM vs Windows apps |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| idle-start | Both | 100,535 | 100,535 | 189,327 | 191,096 | n/a | 132,683 | -47.39% | -30.57% | -24.23% |
| tcp-http-download-1 | Both | 25,052,248 | 25,052,248 | 25,065,188 | 25,319,596 | n/a | 25,354,900 | -1.06% | +0.14% | -1.19% |
| tcp-https-download-1 | Both | 25,108,047 | 25,108,047 | 25,160,863 | 25,404,171 | n/a | 25,428,854 | -1.17% | +0.10% | -1.26% |
| tcp-http-upload-1 | Both | 30,220 | 30,220 | 52,924 | 223,604 | n/a | 237,088 | -86.49% | +6.03% | -87.25% |
| tcp-https-upload-1 | Both | 370,851 | 370,851 | 424,739 | 543,833 | n/a | 530,967 | -31.81% | -2.37% | -30.16% |
| udp-http3-download-1 | Both | 25,571,088 | 25,571,088 | 25,628,576 | 26,324,911 | 26,908,900 | 26,852,328 | -2.86% | +2.00% | -4.77% |
| tcp-http-download-2 | Both | 25,023,113 | 25,023,113 | 25,108,085 | 25,239,890 | 25,301,570 | 25,230,369 | -0.86% | -0.04% | -0.82% |
| tcp-https-download-2 | Both | 25,087,762 | 25,087,762 | 25,228,830 | 25,385,163 | 25,470,013 | 25,384,086 | -1.17% | 0.00% | -1.17% |
| tcp-http-upload-2 | Both | 79,353 | 79,353 | 213,437 | 307,809 | 362,669 | 284,282 | -74.22% | -7.64% | -72.09% |
| tcp-https-upload-2 | Both | 124,540 | 124,540 | 310,412 | 369,775 | 428,917 | 331,015 | -66.32% | -10.48% | -62.38% |
| udp-http3-download-2 | Both | 25,670,454 | 25,670,454 | 25,818,516 | 26,513,745 | 27,071,009 | 26,961,512 | -3.18% | +1.69% | -4.79% |
| tcp-dual-mode-socket-download | Both | 31,820,984 | 31,820,984 | 32,000,876 | 32,158,008 | 32,257,230 | 32,140,154 | -1.05% | -0.06% | -0.99% |
| tcp-many-short-connections | Both | 36,835,158 | 36,835,158 | 36,935,938 | 39,191,944 | 39,078,512 | 38,955,956 | -6.01% | -0.60% | -5.44% |
| udp-dns-public-connected | Both | 235,779,731 | 235,779,731 | 235,946,475 | 238,365,974 | 239,615,224 | 239,480,322 | -1.08% | +0.47% | -1.55% |
| udp-dns-public-unconnected | Both | 77,766,840 | 77,766,840 | 77,827,308 | 80,945,009 | 81,520,883 | 81,429,648 | -3.93% | +0.60% | -4.50% |
| udp-dns-private | Both | 27,112,934 | 27,112,934 | 27,147,797 | 26,115,962 | 26,415,254 | 26,347,811 | +3.82% | +0.89% | +2.90% |
| tcp-http-private | Both | 54,416,807 | 54,416,807 | 54,495,727 | 55,553,061 | 55,868,943 | 55,768,814 | -2.05% | +0.39% | -2.42% |
| udp-dns-ipv6-tracked-address | Both | 413,204,579 | 413,204,579 | 413,228,251 | 417,740,125 | 418,686,679 | 418,628,443 | -1.09% | +0.21% | -1.30% |
| udp-dns-ipv6-other-address | Both | 84,252,720 | 84,252,720 | 84,316,016 | 87,492,069 | 88,073,605 | 88,003,171 | -3.70% | +0.58% | -4.26% |
| udp-dns-ipv6-link-local | Both | 83,664,901 | 83,664,901 | 83,766,577 | 84,590,731 | 85,148,691 | 85,065,461 | -1.09% | +0.56% | -1.65% |
| loopback-tcp | Both | 82,681,533 | 82,681,533 | 82,757,745 | 85,722,993 | 86,302,205 | 86,225,363 | -3.55% | +0.59% | -4.11% |
| icmp-ping | Both | 95,363,505 | 95,363,505 | 95,397,025 | 96,639,885 | 97,321,261 | 97,259,375 | -1.32% | +0.64% | -1.95% |
| short-lived-processes | Both | 105,099,858 | 105,099,858 | 105,213,522 | 108,324,201 | 108,917,225 | 108,827,647 | -2.98% | +0.46% | -3.43% |
| setting-public-only | Public | 90,219,139 | 90,219,139 | 90,370,142 | 91,495,496 | 92,117,898 | 92,017,532 | -1.39% | +0.57% | -1.95% |
| setting-private-only | Private | 19,423 | 19,423 | 85,953,208 | 88,513,661 | 89,119,641 | 89,030,975 | -99.98% | +0.58% | -99.98% |
| idle-end | Both | 83,653,289 | 83,653,289 | 83,716,841 | 87,100,359 | 87,672,089 | 87,602,677 | -3.96% | +0.58% | -4.51% |
| **Total** |  | 1,654,109,612 | 1,654,109,612 | 1,742,274,345 | 1,775,773,071 | 1,733,658,418 | 1,783,511,433 | -6.85% | +0.44% | -7.26% |

## Whole machine: sent

Everything on the monitored adapter during each window, benchmark and background together. "Adapter" is the interface byte counter. "Windows (connection)" comes from Windows' per-minute series, moved back by the minute it runs late. The meters do not read at the same instant, so a second or two of background traffic can land in a neighbouring window; the Total row is free of that.

| Window | Setting | ONM (all processes) | Kernel, kept by the app's filter | Kernel, all non-loopback | Adapter counter | Windows (connection) | Windows (sum of apps) | ONM vs adapter | Windows apps vs adapter | ONM vs Windows apps |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| idle-start | Both | 179,006 | 179,006 | 181,198 | 202,151 | n/a | 197,573 | -11.45% | -2.26% | -9.40% |
| tcp-http-download-1 | Both | 3,809,801 | 3,809,801 | 3,809,861 | 4,163,061 | n/a | 4,273,181 | -8.49% | +2.65% | -10.84% |
| tcp-https-download-1 | Both | 24,829 | 24,829 | 24,829 | 262,412 | n/a | 336,678 | -90.54% | +28.30% | -92.63% |
| tcp-http-upload-1 | Both | 25,058,812 | 25,058,812 | 25,058,812 | 26,174,889 | n/a | 26,500,791 | -4.26% | +1.25% | -5.44% |
| tcp-https-upload-1 | Both | 25,182,556 | 25,182,556 | 25,182,556 | 26,188,634 | n/a | 26,517,128 | -3.84% | +1.25% | -5.03% |
| udp-http3-download-1 | Both | 176,625 | 176,625 | 176,625 | 293,808 | 345,071 | 341,855 | -39.88% | +16.35% | -48.33% |
| tcp-http-download-2 | Both | 33,831 | 33,831 | 33,831 | 187,386 | 238,957 | 234,701 | -81.95% | +25.25% | -85.59% |
| tcp-https-download-2 | Both | 468,522 | 468,522 | 468,522 | 734,564 | 811,010 | 807,590 | -36.22% | +9.94% | -41.99% |
| tcp-http-upload-2 | Both | 25,059,139 | 25,059,139 | 25,059,139 | 26,214,166 | 26,546,950 | 26,543,102 | -4.41% | +1.25% | -5.59% |
| tcp-https-upload-2 | Both | 25,060,411 | 25,060,411 | 25,060,411 | 26,053,010 | 26,383,472 | 26,379,636 | -3.81% | +1.25% | -5.00% |
| udp-http3-download-2 | Both | 251,305 | 251,305 | 254,317 | 400,801 | 463,443 | 433,478 | -37.30% | +8.15% | -42.03% |
| tcp-dual-mode-socket-download | Both | 98,813 | 98,813 | 102,784 | 375,943 | 463,037 | 436,678 | -73.72% | +16.16% | -77.37% |
| tcp-many-short-connections | Both | 316,202 | 316,202 | 317,851 | 1,091,732 | 1,309,191 | 1,276,989 | -71.04% | +16.97% | -75.24% |
| udp-dns-public-connected | Both | 107,767 | 107,767 | 107,827 | 2,474,377 | 3,188,636 | 3,178,792 | -95.64% | +28.47% | -96.61% |
| udp-dns-public-unconnected | Both | 106,615 | 106,615 | 107,523 | 1,930,532 | 2,434,486 | 2,421,772 | -94.48% | +25.45% | -95.60% |
| udp-dns-private | Both | 176,276 | 176,276 | 179,432 | 846,934 | 1,040,242 | 1,012,155 | -79.19% | +19.51% | -82.58% |
| tcp-http-private | Both | 155,649 | 155,649 | 160,797 | 1,092,805 | 1,353,955 | 1,310,118 | -85.76% | +19.89% | -88.12% |
| udp-dns-ipv6-tracked-address | Both | 687,109 | 687,109 | 687,169 | 3,498,150 | 4,265,157 | 4,253,961 | -80.36% | +21.61% | -83.85% |
| udp-dns-ipv6-other-address | Both | 87,081 | 87,081 | 87,226 | 2,035,479 | 2,567,689 | 2,562,917 | -95.72% | +25.91% | -96.60% |
| udp-dns-ipv6-link-local | Both | 74,596 | 74,596 | 89,096 | 2,018,474 | 2,545,794 | 2,541,926 | -96.30% | +25.93% | -97.07% |
| loopback-tcp | Both | 80,393 | 80,393 | 81,146 | 1,980,023 | 2,499,095 | 2,491,817 | -95.94% | +25.85% | -96.77% |
| icmp-ping | Both | 65,899 | 65,899 | 68,223 | 2,252,283 | 2,810,554 | 2,800,786 | -97.07% | +24.35% | -97.65% |
| short-lived-processes | Both | 69,224 | 69,224 | 69,224 | 2,046,539 | 2,592,719 | 2,585,611 | -96.62% | +26.34% | -97.32% |
| setting-public-only | Public | 59,848 | 59,848 | 75,919 | 2,060,977 | 2,607,246 | 2,602,938 | -97.10% | +26.30% | -97.70% |
| setting-private-only | Private | 16,315 | 16,315 | 139,865 | 2,055,043 | 2,583,608 | 2,575,814 | -99.21% | +25.34% | -99.37% |
| idle-end | Both | 56,795 | 56,795 | 56,795 | 2,001,030 | 2,530,506 | 2,526,678 | -97.16% | +26.27% | -97.75% |
| **Total** |  | 107,463,419 | 107,463,419 | 107,640,978 | 138,635,203 | 89,580,818 | 147,144,665 | -22.48% | +6.14% | -26.97% |

## Network stack counters

TCP segments and UDP datagrams the Windows network stack handled in each window (whole machine, loopback included), with the benchmark's payload next to them.

| Window | TCP segments received | TCP segments sent | of which sent again | UDP datagrams received | UDP datagrams sent | Adapter packets in | Adapter packets out | Benchmark payload received | Benchmark payload sent |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| idle-start | 466 | 385 | 22 | 588 | 180 | 1,270 | 715 | 0 | 0 |
| tcp-http-download-1 | 4,059 | 6,255 | 33 | 181 | 82 | 4,603 | 3,868 | 25,001,497 | 135 |
| tcp-https-download-1 | 4,405 | 4,233 | 9 | 258 | 42 | 5,014 | 4,390 | 25,040,457 | 684 |
| tcp-http-upload-1 | 2,593 | 17,985 | 96 | 131 | 39 | 3,063 | 705 | 1,089 | 25,000,185 |
| tcp-https-upload-1 | 1,959 | 18,303 | 3 | 328 | 140 | 2,606 | 924 | 4,541 | 25,034,306 |
| udp-http3-download-1 | 235 | 93 | 0 | 21,238 | 2,580 | 21,640 | 2,839 | 25,537,335 | 144,275 |
| tcp-http-download-2 | 2,825 | 2,625 | 1 | 445 | 49 | 3,422 | 2,848 | 25,001,500 | 135 |
| tcp-https-download-2 | 4,041 | 3,962 | 0 | 648 | 48 | 4,721 | 3,938 | 25,040,635 | 684 |
| tcp-http-upload-2 | 2,434 | 18,045 | 114 | 665 | 45 | 3,019 | 925 | 1,083 | 25,000,185 |
| tcp-https-upload-2 | 2,612 | 18,055 | 1 | 853 | 45 | 3,225 | 777 | 4,542 | 25,034,306 |
| udp-http3-download-2 | 404 | 256 | 12 | 22,170 | 2,836 | 22,284 | 3,383 | 25,537,010 | 146,520 |
| tcp-dual-mode-socket-download | 4,531 | 4,335 | 34 | 1,009 | 213 | 5,477 | 4,772 | 25,001,514 | 135 |
| tcp-many-short-connections | 14,511 | 12,032 | 18 | 623 | 204 | 15,585 | 12,398 | 295,083 | 138,795 |
| udp-dns-public-connected | 46,465 | 38,007 | 27 | 1,641 | 1,090 | 48,651 | 39,304 | 61,000 | 29,000 |
| udp-dns-public-unconnected | 33,424 | 26,781 | 7 | 1,430 | 1,126 | 35,358 | 28,061 | 61,000 | 29,000 |
| udp-dns-private | 10,269 | 9,091 | 35 | 1,551 | 1,264 | 12,039 | 10,516 | 45,016 | 29,000 |
| tcp-http-private | 16,533 | 13,940 | 23 | 872 | 297 | 17,496 | 14,428 | 168,200 | 10,500 |
| udp-dns-ipv6-tracked-address | 54,058 | 42,477 | 29 | 188 | 82 | 54,723 | 42,381 | 0 | 145 |
| udp-dns-ipv6-other-address | 32,651 | 29,357 | 0 | 323 | 60 | 33,368 | 29,561 | 0 | 145 |
| udp-dns-ipv6-link-local | 31,831 | 28,661 | 0 | 899 | 551 | 33,104 | 29,330 | 22,500 | 14,500 |
| loopback-tcp | 34,227 | 30,946 | 0 | 405 | 79 | 32,672 | 28,827 | 0 | 0 |
| icmp-ping | 34,301 | 30,601 | 0 | 267 | 71 | 35,120 | 30,935 | 0 | 0 |
| short-lived-processes | 34,053 | 30,208 | 6 | 526 | 50 | 34,802 | 30,369 | 20,151,948 | 14,160 |
| setting-public-only | 32,870 | 29,871 | 3 | 1,032 | 360 | 34,005 | 30,348 | 5,014,812 | 8,834 |
| setting-private-only | 32,053 | 28,843 | 0 | 941 | 375 | 33,128 | 29,281 | 5,014,792 | 8,834 |
| idle-end | 32,775 | 29,292 | 0 | 282 | 50 | 33,473 | 29,454 | 0 | 0 |

## Windows' own entries

What Windows attributes to its "System" entry and to its entry without a name, next to the benchmark's programs.

| Window | Benchmark programs: received | sent | System: received | sent | No name: received | sent | All other apps: received | sent |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| idle-start | 0 | 0 | 6,760 | 11,786 | 6,205 | 5,044 | 119,718 | 180,743 |
| tcp-http-download-1 | 25,250,557 | 245,943 | 7,090 | 14,193 | 2,124 | 1,174 | 95,129 | 4,011,871 |
| tcp-https-download-1 | 25,271,673 | 226,980 | 3,840 | 7,988 | 274 | 210 | 153,067 | 101,500 |
| tcp-http-upload-1 | 190,529 | 26,423,213 | 3,460 | 7,032 | 1,306 | 780 | 41,793 | 69,766 |
| tcp-https-upload-1 | 117,065 | 26,325,482 | 7,388 | 14,715 | 3,495 | 1,619 | 403,019 | 175,312 |
| udp-http3-download-1 | 26,798,235 | 290,127 | 4,000 | 8,246 | 1,813 | 878 | 48,280 | 42,604 |
| tcp-http-download-2 | 25,188,352 | 183,663 | 4,138 | 8,422 | 1,245 | 688 | 36,634 | 41,928 |
| tcp-https-download-2 | 25,281,427 | 269,816 | 4,000 | 8,334 | 1,832 | 1,046 | 96,827 | 528,394 |
| tcp-http-upload-2 | 163,005 | 26,452,002 | 4,010 | 8,117 | 592 | 473 | 116,675 | 82,510 |
| tcp-https-upload-2 | 183,366 | 26,326,634 | 4,120 | 8,334 | 144 | 112 | 143,385 | 44,556 |
| udp-http3-download-2 | 26,798,210 | 293,632 | 9,820 | 16,186 | 9,310 | 7,205 | 144,172 | 116,455 |
| tcp-dual-mode-socket-download | 25,244,166 | 242,199 | 7,140 | 13,297 | 6,785,321 | 108,036 | 103,527 | 73,146 |
| tcp-many-short-connections | 396,033 | 208,215 | 7,190 | 13,805 | 25,478,541 | 777,637 | 13,074,192 | 277,332 |
| udp-dns-public-connected | 121,000 | 89,000 | 6,320 | 12,674 | 66,654,926 | 1,862,795 | 172,698,076 | 1,214,323 |
| udp-dns-public-unconnected | 121,000 | 89,000 | 7,140 | 13,636 | 81,167,513 | 2,272,092 | 133,995 | 47,044 |
| udp-dns-private | 105,016 | 89,000 | 8,990 | 17,096 | 26,146,149 | 806,588 | 87,656 | 99,471 |
| tcp-http-private | 206,078 | 39,588 | 9,940 | 18,037 | 55,462,342 | 1,163,854 | 90,454 | 88,639 |
| udp-dns-ipv6-tracked-address | 0 | 545 | 4,230 | 8,551 | 418,587,385 | 3,757,800 | 36,828 | 487,065 |
| udp-dns-ipv6-other-address | 0 | 545 | 4,620 | 9,114 | 87,974,063 | 2,501,614 | 24,488 | 51,644 |
| udp-dns-ipv6-link-local | 62,500 | 54,500 | 4,560 | 9,378 | 84,874,419 | 2,442,515 | 123,982 | 35,533 |
| loopback-tcp | 0 | 0 | 4,620 | 9,114 | 86,072,413 | 2,453,111 | 148,330 | 29,592 |
| icmp-ping | 0 | 0 | 163,620 | 168,378 | 97,084,230 | 2,615,752 | 11,525 | 16,656 |
| short-lived-processes | 20,350,359 | 177,900 | 4,560 | 9,114 | 88,456,891 | 2,380,079 | 15,837 | 18,518 |
| setting-public-only | 5,080,206 | 72,698 | 4,730 | 9,595 | 86,913,157 | 2,497,022 | 19,439 | 23,623 |
| setting-private-only | 5,081,768 | 74,654 | 4,620 | 9,114 | 83,823,390 | 2,467,248 | 121,197 | 24,798 |
| idle-end | 0 | 0 | 4,730 | 9,507 | 87,575,733 | 2,495,564 | 22,214 | 21,607 |

## Kernel trace by category, whole run

How the app's filter sorts every TCP/UDP event: "counted" is kept with the setting on Both (the suffix is the half the Private or Public setting keeps), "skipped" is dropped, with the reason.

| Category | Protocol | IP | Received | Sent | Receive events | Send events |
|---|---:|---:|---:|---:|---:|---:|
| counted:multicast-as-public | UDP | IPv4 | 67,060 | 35,990 | 924 | 395 |
| counted:private | TCP | IPv4 | 171,530 | 10,732 | 103 | 101 |
| counted:private | UDP | IPv4 | 242,391 | 291,547 | 3,554 | 3,556 |
| counted:private | UDP | IPv6 | 0 | 145 | 0 | 5 |
| counted:public | TCP | IPv4 | 1,688,243,984 | 106,903,096 | 353,628 | 7,054 |
| counted:public | UDP | IPv4 | 51,208,135 | 360,623 | 44,065 | 7,117 |
| skipped:loopback | TCP | IPv4 | 50,000,000 | 50,000,000 | 787 | 763 |
| skipped:loopback | UDP | IPv4 | 3,173 | 3,173 | 5 | 5 |
| skipped:loopback | UDP | IPv6 | 3,173 | 3,173 | 5 | 5 |
| skipped:multicast-or-broadcast-received | UDP | IPv4 | 1,125,557 | 0 | 4,691 | 0 |
| skipped:multicast-or-broadcast-received | UDP | IPv6 | 1,125,717 | 0 | 4,691 | 0 |
| skipped:other-local-address | UDP | IPv4 | 411 | 411 | 3 | 3 |
| skipped:other-local-address | UDP | IPv6 | 89,560 | 38,434 | 1,424 | 882 |

## Benchmark traffic by category, per window

| Window | Category | Protocol | IP | Received | Sent | Receive events | Send events |
|---|---:|---:|---:|---:|---:|---:|---:|
| tcp-http-download-1 | counted:public | TCP | IPv4 | 25,001,497 | 135 | 530 | 1 |
| tcp-https-download-1 | counted:public | TCP | IPv4 | 25,040,457 | 684 | 2,306 | 3 |
| tcp-http-upload-1 | counted:public | TCP | IPv4 | 1,089 | 25,000,185 | 1 | 383 |
| tcp-https-upload-1 | counted:public | TCP | IPv4 | 4,541 | 25,034,306 | 2 | 1,529 |
| udp-http3-download-1 | counted:public | UDP | IPv4 | 25,537,335 | 144,275 | 21,015 | 2,533 |
| tcp-http-download-2 | counted:public | TCP | IPv4 | 25,001,500 | 135 | 501 | 1 |
| tcp-https-download-2 | counted:public | TCP | IPv4 | 25,040,635 | 684 | 1,359 | 3 |
| tcp-http-upload-2 | counted:public | TCP | IPv4 | 1,083 | 25,000,185 | 1 | 383 |
| tcp-https-upload-2 | counted:public | TCP | IPv4 | 4,542 | 25,034,306 | 2 | 1,529 |
| udp-http3-download-2 | counted:public | UDP | IPv4 | 25,537,010 | 146,520 | 21,020 | 2,554 |
| tcp-dual-mode-socket-download | counted:public | TCP | IPv4 | 25,001,514 | 135 | 503 | 1 |
| tcp-many-short-connections | counted:public | TCP | IPv4 | 295,083 | 138,795 | 367 | 450 |
| udp-dns-public-connected | counted:public | UDP | IPv4 | 61,000 | 29,000 | 1,000 | 1,000 |
| udp-dns-public-unconnected | counted:public | UDP | IPv4 | 61,000 | 29,000 | 1,000 | 1,000 |
| udp-dns-private | counted:private | UDP | IPv4 | 45,016 | 29,000 | 1,000 | 1,000 |
| tcp-http-private | counted:private | TCP | IPv4 | 168,200 | 10,500 | 102 | 100 |
| udp-dns-ipv6-tracked-address | counted:private | UDP | IPv6 | 0 | 145 | 0 | 5 |
| udp-dns-ipv6-other-address | skipped:other-local-address | UDP | IPv6 | 0 | 145 | 0 | 5 |
| udp-dns-ipv6-link-local | skipped:other-local-address | UDP | IPv6 | 22,500 | 14,500 | 500 | 500 |
| loopback-tcp | skipped:loopback | TCP | IPv4 | 50,000,000 | 50,000,000 | 787 | 763 |
| short-lived-processes | counted:public | TCP | IPv4 | 20,151,948 | 14,160 | 2,190 | 80 |
| setting-public-only | counted:private | UDP | IPv4 | 13,516 | 8,700 | 300 | 300 |
| setting-public-only | counted:public | TCP | IPv4 | 5,001,296 | 134 | 123 | 1 |
| setting-private-only | counted:private | UDP | IPv4 | 13,500 | 8,700 | 300 | 300 |
| setting-private-only | counted:public | TCP | IPv4 | 5,001,292 | 134 | 122 | 1 |

## Process names

The name the kernel trace resolved for the benchmark's process ids (an empty name becomes "System" in the app), next to the app's own "System" row for the window.

| Window | Name resolved | Received | Sent | ONM "System" row received | ONM "System" row sent |
|---|---:|---:|---:|---:|---:|
| tcp-http-download-1 | OpenNetMeter.AccuracyBenchmark | 25,001,497 | 135 | 3,250 | 10,205 |
| tcp-https-download-1 | OpenNetMeter.AccuracyBenchmark | 25,040,457 | 684 | 1,700 | 5,338 |
| tcp-http-upload-1 | OpenNetMeter.AccuracyBenchmark | 1,089 | 25,000,185 | 1,600 | 5,024 |
| tcp-https-upload-1 | OpenNetMeter.AccuracyBenchmark | 4,541 | 25,034,306 | 3,450 | 10,833 |
| udp-http3-download-1 | OpenNetMeter.AccuracyBenchmark | 25,537,335 | 144,275 | 1,800 | 5,652 |
| tcp-http-download-2 | OpenNetMeter.AccuracyBenchmark | 25,001,500 | 135 | 2,000 | 6,280 |
| tcp-https-download-2 | OpenNetMeter.AccuracyBenchmark | 25,040,635 | 684 | 1,900 | 5,966 |
| tcp-http-upload-2 | OpenNetMeter.AccuracyBenchmark | 1,083 | 25,000,185 | 1,850 | 5,809 |
| tcp-https-upload-2 | OpenNetMeter.AccuracyBenchmark | 4,542 | 25,034,306 | 1,800 | 5,652 |
| udp-http3-download-2 | OpenNetMeter.AccuracyBenchmark | 25,537,010 | 146,520 | 5,000 | 15,700 |
| tcp-dual-mode-socket-download | OpenNetMeter.AccuracyBenchmark | 25,001,514 | 135 | 3,500 | 10,990 |
| tcp-many-short-connections | OpenNetMeter.AccuracyBenchmark | 295,083 | 138,795 | 3,500 | 10,990 |
| udp-dns-public-connected | OpenNetMeter.AccuracyBenchmark | 61,000 | 29,000 | 2,900 | 9,106 |
| udp-dns-public-unconnected | OpenNetMeter.AccuracyBenchmark | 61,000 | 29,000 | 3,400 | 10,676 |
| udp-dns-private | OpenNetMeter.AccuracyBenchmark | 45,016 | 29,000 | 4,650 | 14,601 |
| tcp-http-private | OpenNetMeter.AccuracyBenchmark | 168,200 | 10,500 | 4,850 | 15,229 |
| udp-dns-ipv6-tracked-address | OpenNetMeter.AccuracyBenchmark | 0 | 145 | 1,950 | 6,123 |
| udp-dns-ipv6-other-address | OpenNetMeter.AccuracyBenchmark | 0 | 145 | 2,100 | 6,594 |
| udp-dns-ipv6-link-local | OpenNetMeter.AccuracyBenchmark | 22,500 | 14,500 | 2,100 | 6,594 |
| loopback-tcp | OpenNetMeter.AccuracyBenchmark | 0 | 0 | 2,100 | 6,594 |
| short-lived-processes | (not resolved) | 0 | 480 | 2,100 | 7,074 |
| short-lived-processes | curl | 20,151,948 | 13,680 | 2,100 | 7,074 |
| setting-public-only | OpenNetMeter.AccuracyBenchmark | 5,014,812 | 8,834 | 0 | 0 |
| setting-private-only | OpenNetMeter.AccuracyBenchmark | 5,014,792 | 8,834 | 2,100 | 6,594 |

## Loads

| Window | Load | OK | Seconds | Body down | Body up | TCP received | TCP sent | UDP received | UDP sent | ICMP received | ICMP sent | Notes |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| tcp-http-download-1 | http-down | yes | 0.5 | 25,000,000 | 0 | 25,001,497 | 135 | 0 | 0 | 0 | 0 | http GET x1, IPv4 socket, last status 200 |
| tcp-https-download-1 | https-down | yes | 0.6 | 25,000,000 | 0 | 25,040,457 | 684 | 0 | 0 | 0 | 0 | https GET x1, IPv4 socket, last status 200 |
| tcp-http-upload-1 | http-up | yes | 0.7 | 0 | 25,000,000 | 1,089 | 25,000,185 | 0 | 0 | 0 | 0 | http POST x1, IPv4 socket, last status 200 |
| tcp-https-upload-1 | https-up | yes | 0.8 | 0 | 25,000,000 | 4,541 | 25,034,306 | 0 | 0 | 0 | 0 | https POST x1, IPv4 socket, last status 200 |
| udp-http3-download-1 | h3-down | yes | 1.1 | 25,000,000 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | HTTP/3.0 status 206 |
| tcp-http-download-2 | http-down | yes | 0.6 | 25,000,000 | 0 | 25,001,500 | 135 | 0 | 0 | 0 | 0 | http GET x1, IPv4 socket, last status 200 |
| tcp-https-download-2 | https-down | yes | 0.7 | 25,000,000 | 0 | 25,040,635 | 684 | 0 | 0 | 0 | 0 | https GET x1, IPv4 socket, last status 200 |
| tcp-http-upload-2 | http-up | yes | 0.7 | 0 | 25,000,000 | 1,083 | 25,000,185 | 0 | 0 | 0 | 0 | http POST x1, IPv4 socket, last status 200 |
| tcp-https-upload-2 | https-up | yes | 0.9 | 0 | 25,000,000 | 4,542 | 25,034,306 | 0 | 0 | 0 | 0 | https POST x1, IPv4 socket, last status 200 |
| udp-http3-download-2 | h3-down | yes | 1.2 | 25,000,000 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | HTTP/3.0 status 206 |
| tcp-dual-mode-socket-download | http-down-dual | yes | 0.5 | 25,000,000 | 0 | 25,001,514 | 135 | 0 | 0 | 0 | 0 | http GET x1, dual-mode IPv6 socket to an IPv4 address, last status 200 |
| tcp-many-short-connections | https-many | yes | 13.2 | 34,175 | 0 | 295,083 | 138,795 | 0 | 0 | 0 | 0 | https GET x150, IPv4 socket, last status 200 |
| udp-dns-public-connected | dns-public | yes | 19.9 | 0 | 0 | 0 | 0 | 61,000 | 29,000 | 0 | 0 | 1000 DNS A queries for example.com to a public IPv4 server, connected socket, 0 unanswered |
| udp-dns-public-unconnected | dns-public-unconnected | yes | 14.5 | 0 | 0 | 0 | 0 | 61,000 | 29,000 | 0 | 0 | 1000 DNS A queries for example.com to a public IPv4 server, unconnected (wildcard-bound) socket, 0 unanswered |
| udp-dns-private | dns-private | yes | 3.5 | 0 | 0 | 0 | 0 | 45,016 | 29,000 | 0 | 0 | 1000 DNS A queries for example.com to a private IPv4 server, connected socket, 0 unanswered |
| tcp-http-private | http-private | yes | 0.8 | 131,000 | 0 | 168,200 | 10,500 | 0 | 0 | 0 | 0 | http GET x100, IPv4 socket, last status 200 |
| udp-dns-ipv6-tracked-address | dns-v6-tracked | NO | 6.6 | 0 | 0 | 0 | 0 | 0 | 145 | 0 | 0 | 500 DNS A queries for example.com to a private IPv6 server, unconnected, bound to one of the adapter's addresses socket, 5 unanswered IOException: no DNS query was answered |
| udp-dns-ipv6-other-address | dns-v6-other | NO | 6.6 | 0 | 0 | 0 | 0 | 0 | 145 | 0 | 0 | 500 DNS A queries for example.com to a private IPv6 server, unconnected, bound to one of the adapter's addresses socket, 5 unanswered IOException: no DNS query was answered |
| udp-dns-ipv6-link-local | dns-v6-link-local | yes | 2.5 | 0 | 0 | 0 | 0 | 22,500 | 14,500 | 0 | 0 | 500 DNS A queries for example.com to a private IPv6 server, connected socket, 0 unanswered |
| loopback-tcp | loopback | yes | 0.1 | 0 | 0 | 50,000,000 | 50,000,000 | 0 | 0 | 0 | 0 | one TCP connection to 127.0.0.1, both ends in this process |
| icmp-ping | icmp | yes | 9.0 | 0 | 0 | 0 | 0 | 0 | 0 | 150,000 | 150,000 | 150 echo requests with 1000 payload bytes each, 0 without a reply |
| short-lived-processes | curl | yes | 3.7 | 20,000,000 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 20 curl.exe processes, 0.18 s each on average, 0 failed |
| setting-public-only | http-down-public | yes | 0.2 | 5,000,000 | 0 | 5,001,296 | 134 | 0 | 0 | 0 | 0 | http GET x1, IPv4 socket, last status 200 |
| setting-public-only | dns-private | yes | 2.1 | 0 | 0 | 0 | 0 | 13,516 | 8,700 | 0 | 0 | 300 DNS A queries for example.com to a private IPv4 server, connected socket, 0 unanswered |
| setting-private-only | http-down-public | yes | 0.2 | 5,000,000 | 0 | 5,001,292 | 134 | 0 | 0 | 0 | 0 | http GET x1, IPv4 socket, last status 200 |
| setting-private-only | dns-private | yes | 2.1 | 0 | 0 | 0 | 0 | 13,500 | 8,700 | 0 | 0 | 300 DNS A queries for example.com to a private IPv4 server, connected socket, 0 unanswered |

## Checks

- After capture stopped, handed to the UI: 1,658,132,705 received, 107,553,932 sent; in the database: 1,658,132,705 received, 107,553,932 sent (identical).
- One-second batches raised: 1,589. ETW events lost: 0 in the app's session, 0 in the trace's.
- TCP segments the network stack sent during the run: 474,639, of which sent again: 473.
- Adapter packets: 533,868 in, 415,277 out.

## Windows' connection usage per minute

As Windows returns it, next to what the adapter counted during the same minute. Windows' entries run one minute late.

| Minute starting | Windows: received | Windows: sent | Adapter: received | Adapter: sent | Window |
|---|---:|---:|---:|---:|---:|
| 02:28:00 | 0 | 0 | 191,096 | 202,151 | idle-start |
| 02:29:00 | 0 | 0 | 25,319,596 | 4,163,061 | tcp-http-download-1 |
| 02:30:00 | 0 | 0 | 25,404,171 | 262,412 | tcp-https-download-1 |
| 02:31:00 | 0 | 0 | 223,604 | 26,174,889 | tcp-http-upload-1 |
| 02:32:00 | 0 | 0 | 543,833 | 26,188,634 | tcp-https-upload-1 |
| 02:33:00 | 412,720 | 162,333 | 26,324,911 | 293,808 | udp-http3-download-1 |
| 02:34:00 | 26,908,900 | 345,071 | 25,239,890 | 187,386 | tcp-http-download-2 |
| 02:35:00 | 25,301,570 | 238,957 | 25,385,163 | 734,564 | tcp-https-download-2 |
| 02:36:00 | 25,470,013 | 811,010 | 307,809 | 26,214,166 | tcp-http-upload-2 |
| 02:37:00 | 362,669 | 26,546,950 | 369,775 | 26,053,010 | tcp-https-upload-2 |
| 02:38:00 | 428,917 | 26,383,472 | 26,513,745 | 400,801 | udp-http3-download-2 |
| 02:39:00 | 27,071,009 | 463,443 | 32,158,008 | 375,943 | tcp-dual-mode-socket-download |
| 02:40:00 | 32,257,230 | 463,037 | 39,191,944 | 1,091,732 | tcp-many-short-connections |
| 02:41:00 | 39,078,512 | 1,309,191 | 238,365,974 | 2,474,377 | udp-dns-public-connected |
| 02:42:00 | 239,615,224 | 3,188,636 | 80,945,009 | 1,930,532 | udp-dns-public-unconnected |
| 02:43:00 | 81,520,883 | 2,434,486 | 26,115,962 | 846,934 | udp-dns-private |
| 02:44:00 | 26,415,254 | 1,040,242 | 55,553,061 | 1,092,805 | tcp-http-private |
| 02:45:00 | 55,868,943 | 1,353,955 | 417,740,125 | 3,498,150 | udp-dns-ipv6-tracked-address |
| 02:46:00 | 418,686,679 | 4,265,157 | 87,492,069 | 2,035,479 | udp-dns-ipv6-other-address |
| 02:47:00 | 88,073,605 | 2,567,689 | 84,590,731 | 2,018,474 | udp-dns-ipv6-link-local |
| 02:48:00 | 85,148,691 | 2,545,794 | 85,722,993 | 1,980,023 | loopback-tcp |
| 02:49:00 | 86,302,205 | 2,499,095 | 96,639,885 | 2,252,283 | icmp-ping |
| 02:50:00 | 97,321,261 | 2,810,554 | 108,324,201 | 2,046,539 | short-lived-processes |
| 02:51:00 | 108,917,225 | 2,592,719 | 91,495,496 | 2,060,977 | setting-public-only |
| 02:52:00 | 92,117,898 | 2,607,246 | 88,513,661 | 2,055,043 | setting-private-only |
| 02:53:00 | 89,119,641 | 2,583,608 | 87,100,359 | 2,001,030 | idle-end |
| 02:54:00 | 87,672,089 | 2,530,506 |  |  |  |
| 02:55:00 | 200,491,486 | 6,284,491 |  |  |  |

