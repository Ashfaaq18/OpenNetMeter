using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("OpenNetMeter.Tests")]
// tools/OpenNetMeter.Screenshots renders the real views with demo data (see screenshots/README.md).
[assembly: InternalsVisibleTo("OpenNetMeter.Screenshots")]
// tools/OpenNetMeter.AccuracyBenchmark runs the real capture pipeline next to other meters (see benchmarks/accuracy/README.md).
[assembly: InternalsVisibleTo("OpenNetMeter.AccuracyBenchmark")]
