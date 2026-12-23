using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Resources;

namespace OpenNetMeter.Localization;

/// <summary>
/// The app's display language. The texts live in Strings.resx (English) and Strings.&lt;code&gt;.resx (translations):
/// C# reads them through the generated <see cref="Strings"/> class, XAML through <c>{DynamicResource Str.&lt;name&gt;}</c>
/// (see <see cref="GetTexts"/>). Changing the language takes effect immediately: <see cref="LanguageChanged"/> makes
/// the app swap those resources and the view models refresh the texts they build. See README.md in this folder.
/// </summary>
internal static class Localizer
{
    /// <summary>The stored value for "use the Windows display language".</summary>
    public const string FollowSystem = "";

    /// <summary>Prefix of the texts' keys in XAML, so they can't be confused with the theme's resources.</summary>
    public const string ResourceKeyPrefix = "Str.";

    private const string DefaultCode = "en";

    /// <summary>The available languages, in the order Settings lists them. Each one but English has its own resx file.</summary>
    public static readonly IReadOnlyList<AppLanguage> Languages =
    [
        new(DefaultCode, "English"),
        new("zh-Hans", "简体中文", "Microsoft YaHei UI"),
        new("hi", "हिन्दी", "Nirmala UI"),
        new("de", "Deutsch")
    ];

    // What Windows is set to, read before Apply changes the default culture.
    private static readonly CultureInfo systemUiCulture = CultureInfo.CurrentUICulture;
    private static readonly CultureInfo systemRegion = CultureInfo.CurrentCulture;

    /// <summary>
    /// Raised on the thread that called <see cref="Apply"/> (the UI thread) after the language changed. The app's own
    /// handler is registered first, so later ones already see the new XAML resources.
    /// </summary>
    public static event Action? LanguageChanged;

    /// <summary>The language the app is showing (never "follow the system": that is resolved to one of the languages).</summary>
    public static AppLanguage Current { get; private set; } = Languages[0];

    /// <summary>
    /// Switches the app to the stored language setting: a language's code, or <see cref="FollowSystem"/>. Unknown codes
    /// (e.g. from a newer version) follow the system too.
    /// </summary>
    public static void Apply(string? setting)
    {
        var language = Resolve(setting, systemUiCulture);
        var culture = CultureInfo.GetCultureInfo(language.Code);

        // Only the default is set, never CurrentCulture: the default applies to every thread at once, while
        // CurrentCulture flows with the execution context and could be brought back by work queued earlier.
        CultureInfo.DefaultThreadCurrentCulture = CreateFormatCulture(systemRegion, culture);

        bool changed = Strings.Culture == null || language != Current;
        Strings.Culture = culture;
        Current = language;
        if (changed)
            LanguageChanged?.Invoke();
    }

    /// <summary>The language for a stored setting; when following the system, the closest match for its display language.</summary>
    internal static AppLanguage Resolve(string? setting, CultureInfo systemUiCulture)
    {
        if (!string.IsNullOrWhiteSpace(setting) && Find(setting) is { } chosen)
            return chosen;

        // de-AT -> de, zh-CN -> zh-Hans. Traditional Chinese (zh-TW -> zh-Hant) matches nothing and gets English.
        for (var culture = systemUiCulture; culture.Name.Length > 0; culture = culture.Parent)
        {
            if (Find(culture.Name) is { } match)
                return match;
        }

        return Languages[0];
    }

    private static AppLanguage? Find(string code) =>
        Languages.FirstOrDefault(l => string.Equals(l.Code, code, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// The culture used to format dates and numbers: the user's Windows region (24-hour clock, decimal comma...), but
    /// with month and day names in the app's language, so a date never mixes two languages.
    /// </summary>
    internal static CultureInfo CreateFormatCulture(CultureInfo region, CultureInfo language)
    {
        // Other calendars have their own months, which the language's (Gregorian) names wouldn't match.
        if (region.TwoLetterISOLanguageName == language.TwoLetterISOLanguageName ||
            region.DateTimeFormat.Calendar is not GregorianCalendar)
            return region;

        var culture = (CultureInfo)region.Clone();
        var target = culture.DateTimeFormat;
        var names = language.DateTimeFormat;
        target.DayNames = names.DayNames;
        target.AbbreviatedDayNames = names.AbbreviatedDayNames;
        target.ShortestDayNames = names.ShortestDayNames;
        target.MonthNames = names.MonthNames;
        target.MonthGenitiveNames = names.MonthGenitiveNames;
        target.AbbreviatedMonthNames = names.AbbreviatedMonthNames;
        target.AbbreviatedMonthGenitiveNames = names.AbbreviatedMonthGenitiveNames;
        return CultureInfo.ReadOnly(culture);
    }

    /// <summary>
    /// Every text in the current language, by name. A text the translation lacks is in English.
    /// </summary>
    internal static IEnumerable<KeyValuePair<string, string>> GetTexts()
    {
        ResourceSet english = Strings.ResourceManager.GetResourceSet(CultureInfo.InvariantCulture, createIfNotExists: true, tryParents: false)
            ?? throw new MissingManifestResourceException("The English texts are missing.");

        foreach (DictionaryEntry entry in english)
        {
            var name = (string)entry.Key;
            yield return new(name, Strings.ResourceManager.GetString(name, Strings.Culture) ?? name);
        }
    }

    /// <summary>Fills in a text's placeholders ({0}, {1}...) using the user's number and date formats.</summary>
    public static string Format(string text, params object?[] args) =>
        string.Format(CultureInfo.CurrentCulture, text, args);
}
