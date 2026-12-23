using System.Runtime.CompilerServices;
using OpenNetMeter.Localization;

namespace OpenNetMeter.Tests;

internal static class EnglishByDefault
{
    /// <summary>Tests compare English texts, so they mustn't follow the display language of the PC running them.</summary>
    [ModuleInitializer]
    internal static void Initialize() => Localizer.Apply("en");
}

/// <summary>
/// For tests that switch the app's language. It is process-wide, so they run on their own, after the parallel tests.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class LanguageCollection
{
    public const string Name = "Language";
}
