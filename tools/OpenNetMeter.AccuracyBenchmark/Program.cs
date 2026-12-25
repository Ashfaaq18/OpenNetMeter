namespace OpenNetMeter.AccuracyBenchmark;

internal static class Program
{
    private const string Usage = """
        OpenNetMeter accuracy benchmark. Run from an elevated shell.

          run [--out <dir>] [--bulk-bytes <n>] [--reps <n>] [--settle <s>] [--only <name,name>] [--quick]
              Runs every scenario and writes results.json, report.md and run-log.txt to <dir>.
              --settle is how many seconds after a window ends Windows is asked for its figures (default 200).
              --quick is a short smoke run (small transfers, 20-second windows); its Windows figures mean little.
          windows <results.json>
              Asks Windows for its data usage of every window again and rewrites the report.
          report <results.json>
              Rewrites report.md from results.json.
        """;

    public static async Task<int> Main(string[] args)
    {
        if (args.Length > 0)
        {
            switch (args[0])
            {
                case "load":
                    return await LoadGenerator.RunAsync(args[1..]);
                case "windows" when args.Length == 2:
                    return await Runner.RequeryWindowsAsync(Path.GetFullPath(args[1]));
                case "report" when args.Length == 2:
                    return Runner.RebuildReport(Path.GetFullPath(args[1]));
                case "-h" or "--help" or "/?":
                    Console.WriteLine(Usage);
                    return 0;
            }
        }

        Options options;
        try
        {
            options = Options.Parse(args);
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException or IndexOutOfRangeException)
        {
            Console.Error.WriteLine(ex.Message);
            Console.Error.WriteLine(Usage);
            return 2;
        }

        return await Runner.RunAsync(options);
    }
}
