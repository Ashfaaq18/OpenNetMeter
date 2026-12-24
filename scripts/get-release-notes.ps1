# Prints the GitHub release description for a version: its section in CHANGELOGS.md plus the notes every release has.
param(
    # Defaults to ProductVersion in Directory.Build.props.
    [string]$Version,
    # Also write the notes to this file (UTF-8).
    [string]$OutputPath
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$repoUrl = "https://github.com/Ashfaaq18/OpenNetMeter"

if ([string]::IsNullOrWhiteSpace($Version)) {
    [xml]$propsXml = Get-Content (Join-Path $repoRoot "Directory.Build.props") -Raw -Encoding UTF8
    $Version = ([string]$propsXml.Project.PropertyGroup.ProductVersion).Trim()
}

$changelogs = [IO.File]::ReadAllText((Join-Path $repoRoot "CHANGELOGS.md")) -replace "`r`n", "`n"

# A section runs from its "## x.y.z" heading to the next one, or to the "---" before the footer.
$sections = [regex]::Matches($changelogs, '(?ms)^## (?<version>\d+\.\d+\.\d+)[ \t]*\n(?<notes>.*?)(?=^## |^---[ \t]*$|\z)')
$index = -1
for ($i = 0; $i -lt $sections.Count; $i++) {
    if ($sections[$i].Groups['version'].Value -eq $Version) {
        $index = $i
        break
    }
}

if ($index -lt 0) {
    throw "CHANGELOGS.md has no '## $Version' section. Add one for the ProductVersion in Directory.Build.props."
}

$notes = $sections[$index].Groups['notes'].Value.Trim()
if ($notes.Length -eq 0) {
    throw "The '## $Version' section in CHANGELOGS.md is empty."
}

$parts = @()
$previous = $null
if ($index + 1 -lt $sections.Count) {
    $previous = $sections[$index + 1].Groups['version'].Value
    $parts += "## Main changes since v$previous"
}

$parts += $notes
$parts += "OpenNetMeter is free and built by one person. If it's useful to you, you can support it at https://buymeacoffee.com/ashfaaq18"
$parts += "> This installer may trigger a Windows security warning because it is not code-signed. This is not a sign of malware. I do not currently have a code-signing certificate, and those cost money. If you downloaded this from the official OpenNetMeter GitHub release page, it is safe to continue."
if ($previous) {
    $parts += "**Full Changelog**: $repoUrl/compare/v$previous...v$Version"
}

$text = ($parts -join "`n`n") + "`n"
if (-not [string]::IsNullOrWhiteSpace($OutputPath)) {
    if (-not [IO.Path]::IsPathRooted($OutputPath)) {
        $OutputPath = Join-Path (Get-Location).Path $OutputPath
    }

    [IO.File]::WriteAllText($OutputPath, $text, (New-Object System.Text.UTF8Encoding($false)))
}

$text
