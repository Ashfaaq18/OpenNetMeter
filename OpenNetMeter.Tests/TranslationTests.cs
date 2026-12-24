using System.Collections;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using OpenNetMeter.Localization;

namespace OpenNetMeter.Tests;

/// <summary>
/// Keeps the translations complete and the UI free of hard-coded text. When one of these fails after adding a text,
/// see OpenNetMeter/Localization/README.md.
/// </summary>
public partial class TranslationTests
{
    private static readonly Dictionary<string, string> English = Read(CultureInfo.InvariantCulture);

    // Names and symbols that are the same in every language.
    private static readonly HashSet<string> UntranslatedXaml = ["OpenNetMeter", "GitHub"];

    public static TheoryData<string> TranslatedLanguages =>
        new(Localizer.Languages.Select(l => l.Code).Where(code => code != "en"));

    [Theory]
    [MemberData(nameof(TranslatedLanguages))]
    public void EveryTextIsTranslated(string code)
    {
        var translated = Read(CultureInfo.GetCultureInfo(code));

        Assert.Empty(English.Keys.Except(translated.Keys));
        Assert.Empty(translated.Keys.Except(English.Keys));
        Assert.Empty(translated.Where(t => string.IsNullOrWhiteSpace(t.Value)).Select(t => t.Key));
    }

    [Theory]
    [MemberData(nameof(TranslatedLanguages))]
    public void TranslationsKeepThePlaceholders(string code)
    {
        foreach (var (name, text) in Read(CultureInfo.GetCultureInfo(code)))
        {
            Assert.True(
                Placeholders(English[name]).SequenceEqual(Placeholders(text)),
                $"{name} ({code}) must use the same placeholders as the English text: \"{text}\"");

            // Throws on a stray brace, which would otherwise crash the app where the text is shown.
            if (Placeholders(text).Any())
                _ = string.Format(text, "a", "b", "c");
        }
    }

    [Fact]
    public void XamlOnlyUsesTextsThatExist()
    {
        var unknown = XamlFiles()
            .SelectMany(file => XamlTextKey().Matches(File.ReadAllText(file)).Select(m => m.Groups[1].Value))
            .Where(name => !English.ContainsKey(name));

        Assert.Empty(unknown);
    }

    [Fact]
    public void XamlHasNoHardCodedText()
    {
        var hardCoded = XamlFiles().SelectMany(file => XamlLiteral().Matches(File.ReadAllText(file))
            .Where(m => !UntranslatedXaml.Contains(m.Groups[1].Value.Trim()))
            .Select(m => $"{Path.GetFileName(file)}: {m.Value}"));

        Assert.Empty(hardCoded);
    }

    [Fact]
    public void EveryTextIsUsed()
    {
        var used = SourceFiles("*.cs").Concat(XamlFiles())
            .SelectMany(file => UsedText().Matches(File.ReadAllText(file)).Select(m => m.Groups[1].Value))
            .ToHashSet();

        Assert.Empty(English.Keys.Except(used));
    }

    [Fact]
    public void TheStorePackageDeclaresEveryLanguage()
    {
        var manifest = XDocument.Load(Path.Combine(AppFolder(), "..", "Installer", "Msix", "AppxManifest.template.xml"));
        var declared = manifest.Descendants().Where(e => e.Name.LocalName == "Resource").Select(e => e.Attribute("Language")!.Value).ToList();

        // The first one is the package's default.
        Assert.Equal("en-us", declared[0]);
        Assert.Equal(Localizer.Languages.Select(l => l.Code).Where(code => code != "en").Order(), declared.Skip(1).Order());
    }

    private static Dictionary<string, string> Read(CultureInfo culture)
    {
        // tryParents: false, so a missing text isn't covered up by the English one.
        var set = Strings.ResourceManager.GetResourceSet(culture, createIfNotExists: true, tryParents: false);
        Assert.NotNull(set);
        return set.Cast<DictionaryEntry>().ToDictionary(e => (string)e.Key, e => (string)e.Value!);
    }

    private static IEnumerable<string> Placeholders(string text) =>
        Placeholder().Matches(text).Select(m => m.Value).Distinct().Order();

    private static IEnumerable<string> XamlFiles() => SourceFiles("*.axaml");

    private static string AppFolder([CallerFilePath] string thisFile = "") =>
        Path.Combine(Path.GetDirectoryName(thisFile)!, "..", "OpenNetMeter");

    private static IEnumerable<string> SourceFiles(string pattern)
    {
        var app = AppFolder();
        return Directory.EnumerateFiles(app, pattern, SearchOption.AllDirectories)
            .Where(f => !Path.GetRelativePath(app, f).StartsWith("obj") && !Path.GetRelativePath(app, f).StartsWith("bin"));
    }

    [GeneratedRegex(@"\{\d+\}")]
    private static partial Regex Placeholder();

    [GeneratedRegex(@"\{DynamicResource Str\.(\w+)\}")]
    private static partial Regex XamlTextKey();

    [GeneratedRegex(@"(?:Strings\.|DynamicResource Str\.)(\w+)")]
    private static partial Regex UsedText();

    // A text attribute whose value isn't a binding or resource and contains a letter (character references like &#x2193; aside).
    [GeneratedRegex(@"\b(?:Text|Content|Header|ToolTip\.Tip|AxisName|Watermark|PlaceholderText|OnContent|OffContent)=""((?!\{)(?:&\#x?[0-9A-Fa-f]+;|[^""\p{L}&])*[\p{L}][^""]*)""")]
    private static partial Regex XamlLiteral();
}
