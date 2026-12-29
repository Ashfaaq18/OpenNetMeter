<#
.SYNOPSIS
Makes the product screenshots: for the website, the README, the Microsoft Store and social cards.

.DESCRIPTION
Builds and runs the tool in this folder, which draws the app's real views off screen over demo data, as
shots.json here describes. No window opens, no administrator rights are needed, and your own settings and
usage data are not touched. Everything lands in Resources\screenshots; open index.html there to look it over.
The full guide is README.md in this folder.

.PARAMETER Only
Capture just these scenes (ids from shots.json) and the compositions that show them.

.PARAMETER Language
Make the Store screenshots in these languages (codes from "languages" in shots.json, or "all") instead of the
English images: the app in that language with a translated headline, in Resources\screenshots\store\<code>.

.PARAMETER PublishSite
After a successful run, copy the website's images and data into the website repository. Nothing is committed.

.PARAMETER SitePath
The website repository. Default: OpenNetMeter-Site next to this repository.

.PARAMETER Describe
Also print what each captured scene shows that a pin can point at.

.PARAMETER List
Print the scenes and compositions, and stop.

.PARAMETER Open
Open index.html (every image on one page) when done.

.PARAMETER OutputPath
Where the images go. Default: Resources\screenshots.

.EXAMPLE
powershell -ExecutionPolicy Bypass -File tools\OpenNetMeter.Screenshots\capture-screenshots.ps1
Everything.

.EXAMPLE
powershell -ExecutionPolicy Bypass -File tools\OpenNetMeter.Screenshots\capture-screenshots.ps1 -Only summary,history -Open

.EXAMPLE
powershell -ExecutionPolicy Bypass -File tools\OpenNetMeter.Screenshots\capture-screenshots.ps1 -PublishSite

.EXAMPLE
powershell -ExecutionPolicy Bypass -File tools\OpenNetMeter.Screenshots\capture-screenshots.ps1 -Language all
The Store screenshots in every other language.
#>
param(
    [string[]]$Only,
    [string[]]$Language,
    [switch]$PublishSite,
    [string]$SitePath,
    [switch]$Describe,
    [switch]$List,
    [switch]$Open,
    [string]$OutputPath,
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Release"
)

# Compatible with Windows PowerShell 5.1.
$ErrorActionPreference = "Stop"

# This script sits beside the tool, in tools\OpenNetMeter.Screenshots.
$repoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$project = Join-Path $PSScriptRoot "OpenNetMeter.Screenshots.csproj"
if (-not $OutputPath) { $OutputPath = Join-Path $repoRoot "Resources\screenshots" }
if (-not $SitePath) { $SitePath = Join-Path (Split-Path -Parent $repoRoot) "OpenNetMeter-Site" }

# Where the website keeps what this script publishes (see app\features\page.tsx there).
$siteImages = Join-Path $SitePath "public\screenshots\features"
$siteData = Join-Path $SitePath "app\features\screenshots.json"

if ($PublishSite) {
    if ($Only) { throw "-PublishSite publishes a full run; leave -Only out." }
    if ($Language) { throw "-PublishSite publishes the English run; leave -Language out." }
    if (-not (Test-Path (Join-Path $SitePath "package.json"))) {
        throw "The website repository was not found at $SitePath. Pass -SitePath."
    }
}

Write-Host "Building the screenshot tool ($Configuration)..."
dotnet build $project --configuration $Configuration --nologo --verbosity quiet
if ($LASTEXITCODE -ne 0) { throw "The screenshot tool did not build." }

$toolArgs = @("--out", $OutputPath)
if ($Only) { $toolArgs += @("--only", ($Only -join ",")) }
if ($Describe) { $toolArgs += "--describe" }
if ($List) { $toolArgs += "--list" }

if ($Language) {
    # One run per language: the app reads its language and region once, when it starts.
    # With -File, PowerShell passes "de,es" as one value, so the commas are split here.
    $codes = @($Language | ForEach-Object { $_ -split "," } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
    if ($codes -contains "all") {
        $codes = @(dotnet run --project $project --configuration $Configuration --no-build -- --list-languages)
        if ($LASTEXITCODE -ne 0) { throw "The languages could not be read from shots.json." }
    }
    foreach ($code in $codes) {
        Write-Host ""
        Write-Host "Store screenshots in $code"
        dotnet run --project $project --configuration $Configuration --no-build -- @toolArgs --language $code
        if ($LASTEXITCODE -ne 0) { throw "The screenshot run for $code failed (exit code $LASTEXITCODE)." }
    }
    if (-not $List) { Write-Host "Look them over: $(Join-Path $OutputPath 'store')\<language>" }
    return
}

dotnet run --project $project --configuration $Configuration --no-build -- @toolArgs
if ($LASTEXITCODE -ne 0) { throw "The screenshot run failed (exit code $LASTEXITCODE); nothing was published." }
if ($List) { return }

if ($PublishSite) {
    # Copies a file only when its content differs, so an unchanged run leaves the website's git status clean.
    function Copy-IfDifferent([string]$Source, [string]$Destination) {
        if ((Test-Path $Destination) -and ((Get-FileHash $Source).Hash -eq (Get-FileHash $Destination).Hash)) {
            return $false
        }
        New-Item -ItemType Directory -Force (Split-Path -Parent $Destination) | Out-Null
        Copy-Item $Source $Destination -Force
        return $true
    }

    $siteOutput = Join-Path $OutputPath "site"
    $changed = 0
    foreach ($image in Get-ChildItem $siteOutput -Filter *.png) {
        if (Copy-IfDifferent $image.FullName (Join-Path $siteImages $image.Name)) {
            Write-Host "site       public\screenshots\features\$($image.Name)"
            $changed++
        }
    }
    if (Copy-IfDifferent (Join-Path $siteOutput "screenshots.json") $siteData) {
        Write-Host "site       app\features\screenshots.json"
        $changed++
    }

    # Images the website has that no scene makes: reported, never deleted, in case a page still uses one.
    $made = @(Get-ChildItem $siteOutput -Filter *.png | ForEach-Object { $_.Name })
    foreach ($extra in Get-ChildItem $siteImages -Filter *.png | Where-Object { $made -notcontains $_.Name }) {
        Write-Host "site       public\screenshots\features\$($extra.Name) is not made by any scene (left alone)"
    }

    Write-Host "$changed website files changed in $SitePath. Nothing was committed: review with 'git status' there."
}

$sheet = Join-Path $OutputPath "index.html"
Write-Host "Look them over: $sheet"
if ($Open -and (Test-Path $sheet)) { Invoke-Item $sheet }
