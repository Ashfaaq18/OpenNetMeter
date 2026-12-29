# Translations

| File | Language |
| --- | --- |
| `Strings.resx` | English (the source, and the fallback for anything missing) |
| `Strings.zh-Hans.resx` | Simplified Chinese |
| `Strings.es.resx` | Spanish (neutral wording, for Spain and Latin America) |
| `Strings.de.resx` | German |

## Improve a translation

Edit the `<value>` in that language's file. Keep placeholders such as `{0}`; they can move within the sentence. The
`<comment>` in `Strings.resx` says where a text is used, or how little room it has.

## Add a language

1. Copy `Strings.resx` to `Strings.<code>.resx` and translate the values. `<code>` is a .NET culture name, e.g. `fr` or `pt-BR`.
2. Add it to `Languages` in `Localizer.cs`, with its name in its own language. If Segoe UI doesn't cover the script, also
   name a font that ships with Windows and does.
3. Add it to `<Resources>` in `Installer/Msix/AppxManifest.template.xml`, which tells the Microsoft Store and Windows about it.
4. Run the tests, then look through every page at the smallest window size, and the mini widget, which has the least room.
5. Optional: translate the repository's `README.md` as `README.<code>.md` beside it, and add the language's button to the
   row under the title in every README. The English one is the reference, so a change to it should reach the others.
6. Optional: give the Store screenshots their words in the language; see "Other languages" in
   `tools/OpenNetMeter.Screenshots/README.md`.

Only singular and plural forms are supported (the `...One` texts), so languages with more forms need neutral wording.

## Add a text

Add it to `Strings.resx` and every translation, then use it:

- XAML: `{DynamicResource Str.Name}`
- C#: `Strings.Name`, or `Localizer.Format(Strings.Name, value)` when it has placeholders

XAML texts follow a language change by themselves. A text built in C# is refreshed by its view model's `RefreshLanguage`,
which `MainWindowViewModel` calls. Context menus need a binding instead of `DynamicResource`, which a closed menu misses.

`TranslationTests` fails when a translation is missing or unused, a placeholder doesn't match, or XAML has hard-coded text.

## What stays in English

CSV and JSON exports (other programs read them), units such as MB and Mbps, and the Windows Event Log (for bug reports).
