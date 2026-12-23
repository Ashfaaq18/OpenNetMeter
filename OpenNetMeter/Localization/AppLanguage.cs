namespace OpenNetMeter.Localization;

/// <summary>
/// A language the app is translated into. <paramref name="Code"/> is the culture name used for its resx file and in
/// settings.json; <paramref name="NativeName"/> is what the language calls itself, so it can be found in the list
/// whatever language the app is showing. <paramref name="Font"/> is only needed for scripts the default font (Segoe UI)
/// lacks: Avalonia's fallback can mix fonts, e.g. Japanese and Traditional Chinese letterforms in Simplified Chinese text.
/// It has to be one installed family that covers the script; Avalonia doesn't look further down a list.
/// </summary>
internal sealed record AppLanguage(string Code, string NativeName, string? Font = null);
