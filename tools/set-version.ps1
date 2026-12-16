<#
.SYNOPSIS
  Sets the version of SpinYaff in every file that holds it, before a release.

.DESCRIPTION
  The release workflow (.github/workflows/release-master.yml) releases the version of yafsrc/SpinYaff/package.json
  when it reaches master and has no GitHub release yet; it checks that every nuspec has the same version. This script
  writes the new version into:

    - yafsrc/SpinYaff/package.json, package-lock.json (the root entries) and yafsrc/SpinYaff.ThemeKit/package.json
    - yafsrc/Directory.Build.props, yafsrc/ServiceStack/Directory.Build.props, yafsrc/Tests/Directory.Build.props
    - every yafsrc/**/*.nuspec: <version> and the exact version of the SpinYaff.* dependencies ([x.y.z])
    - SpinYaff.RazorPages.csproj and SpinYaff.UI.Chat.csproj
    - CHANGES.md: a new section "# SpinYaff vX.Y.Z" at the top (if there is none), to fill in before the release
    - on a new major version: the major version check of release-master.yml and the build workflow's name

    - SpinYaff.Core/Services/BoardInfo.cs: the AppVersionDate (now), which the admin dashboard compares with the date
      of the latest GitHub release to show the update link

  The version may have a pre-release suffix (5.0.3-beta): the packages, package.json and <Version> get it, the
  <AssemblyVersion> and <FileVersion> only take the numbers (5.0.3). A nuspec whose version has a suffix of its own
  (the MySQL package is 5.0.2-preview while its EF Core provider is a preview) keeps it after the new version
  (5.0.3-preview, 5.0.3-beta-preview).

  The current version is the one of yafsrc/Directory.Build.props. The new version must be higher (5.0.3-beta is
  lower than 5.0.3). A file that does not have the current version is reported and the script stops before it
  changes anything.

.EXAMPLE
  .\tools\set-version.ps1 5.0.1

.EXAMPLE
  .\tools\set-version.ps1 5.0.3-beta

.EXAMPLE
  .\tools\set-version.ps1 5.1.0 -WhatIf
#>
[CmdletBinding(SupportsShouldProcess = $true)]
param(
    # the new version, major.minor.patch with an optional pre-release suffix (-beta, -rc.1)
    [Parameter(Mandatory = $true, Position = 0)][ValidatePattern('^\d+\.\d+\.\d+(-[0-9A-Za-z][0-9A-Za-z.-]*)?$')][string]$Version
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$src = Join-Path $root "yafsrc"

function Read-Text([string]$path) {
    $bytes = [IO.File]::ReadAllBytes($path)
    $bom = $bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF
    $text = [Text.Encoding]::UTF8.GetString($bytes, $(if ($bom) { 3 } else { 0 }), $bytes.Length - $(if ($bom) { 3 } else { 0 }))
    return @{ Text = $text; Bom = $bom }
}

function Write-Text([string]$path, [string]$text, [bool]$bom) {
    [IO.File]::WriteAllText($path, $text, (New-Object Text.UTF8Encoding($bom)))
}

function Get-Relative([string]$path) { return $path.Substring($root.Length + 1) }

# the current version
$props = Join-Path $src "Directory.Build.props"
$match = [regex]::Match((Read-Text $props).Text, '<Version>(\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?)</Version>')
if (-not $match.Success) { throw "No <Version> in $props" }
$current = $match.Groups[1].Value

# the numbers of a version (5.0.3 of 5.0.3-beta) and its pre-release suffix (beta, or empty)
function Get-Numbers([string]$v) { return [version]($v -replace '-.*$', '') }
function Get-Suffix([string]$v) { if ($v -match '^[^-]+-(.+)$') { return $Matches[1] } return '' }

# semantic version order: the numbers, then a pre-release before its release, then the suffixes
function Compare-Version([string]$a, [string]$b) {
    $numbers = (Get-Numbers $a).CompareTo((Get-Numbers $b))
    if ($numbers -ne 0) { return $numbers }
    $sa = Get-Suffix $a; $sb = Get-Suffix $b
    if ($sa -eq $sb) { return 0 }
    if ($sa -eq '') { return 1 }
    if ($sb -eq '') { return -1 }
    return [string]::CompareOrdinal($sa, $sb)
}

if ((Compare-Version $Version $current) -le 0) {
    throw "The new version $Version must be higher than the current version $current"
}

$old = [regex]::Escape($current)
$currentNumbers = (Get-Numbers $current).ToString(3)
$newNumbers = (Get-Numbers $Version).ToString(3)
$oldNumbers = [regex]::Escape($currentNumbers)
$oldMajor = (Get-Numbers $current).Major
$newMajor = (Get-Numbers $Version).Major

# the changes: file -> list of (pattern, replacement); every pattern must match
$changes = [ordered]@{}

function Add-Change([string]$path, [string]$pattern, [string]$replacement) {
    if (-not $changes.Contains($path)) { $changes[$path] = New-Object System.Collections.ArrayList }
    [void]$changes[$path].Add(@($pattern, $replacement))
}

foreach ($file in @("Directory.Build.props", "ServiceStack\Directory.Build.props", "Tests\Directory.Build.props")) {
    $path = Join-Path $src $file
    Add-Change $path "<Version>$old</Version>" "<Version>$Version</Version>"

    # only numbers: an assembly version can't have a pre-release suffix
    foreach ($element in @("AssemblyVersion", "FileVersion")) {
        Add-Change $path "<$element>$oldNumbers</$element>" "<$element>$newNumbers</$element>"
    }
}

# the release date of the version (the admin dashboard shows the update link for a newer GitHub release)
$now = [DateTime]::UtcNow
Add-Change (Join-Path $src "SpinYaff.Core\Services\BoardInfo.cs") `
    'AppVersionDate \{ get; set; \} = new \(\d+, \d+, \d+, \d+, \d+, \d+, DateTimeKind\.Utc\);' `
    ('AppVersionDate {{ get; set; }} = new ({0}, {1}, {2}, {3:00}, {4:00}, {5:00}, DateTimeKind.Utc);' -f $now.Year, $now.Month, $now.Day, $now.Hour, $now.Minute, $now.Second)

foreach ($file in @("SpinYaff.UI\SpinYaff.RazorPages\SpinYaff.RazorPages.csproj", "SpinYaff.UI\SpinYaff.UI.Chat\SpinYaff.UI.Chat.csproj")) {
    Add-Change (Join-Path $src $file) "<Version>$old</Version>" "<Version>$Version</Version>"
}

foreach ($file in @("SpinYaff\package.json", "SpinYaff.ThemeKit\package.json")) {
    # the package's own version: the first "version" of the file (handled below)
    Add-Change (Join-Path $src $file) "first version" ""
}

$nuspecs = Get-ChildItem $src -Recurse -Filter *.nuspec | Where-Object { $_.FullName -notmatch '\\(bin|obj|node_modules)\\' }
foreach ($nuspec in $nuspecs) {
    # a suffix of the package's own (-preview) stays after the new version
    Add-Change $nuspec.FullName "<version>$old(-[0-9A-Za-z.-]+)?</version>" "<version>$Version`${1}</version>"
}

# apply the changes to the text, without writing: the problems are reported before any file changes
$results = [ordered]@{}
$problems = New-Object System.Collections.ArrayList

foreach ($path in $changes.Keys) {
    if (-not (Test-Path $path)) { [void]$problems.Add("missing file: $(Get-Relative $path)"); continue }

    $file = Read-Text $path
    $text = $file.Text

    foreach ($change in $changes[$path]) {
        $pattern, $replacement = $change

        if ($pattern -eq "first version") {
            # package.json: the first "version": "x.y.z" (the package, not a dependency)
            $first = [regex]::Match($text, """version"":\s*""([^""]*)""")
            if (-not $first.Success -or $first.Groups[1].Value -ne $current) {
                [void]$problems.Add("$(Get-Relative $path): the version is not $current")
                continue
            }
            $text = $text.Substring(0, $first.Groups[1].Index) + $Version + $text.Substring($first.Groups[1].Index + $first.Groups[1].Length)
            continue
        }

        if (-not [regex]::IsMatch($text, $pattern)) {
            [void]$problems.Add("$(Get-Relative $path): no $($pattern -replace '\\', '')")
            continue
        }

        $text = [regex]::Replace($text, $pattern, $replacement)
    }

    $results[$path] = @{ Text = $text; Bom = $file.Bom }
}

# nuspec dependencies on the other SpinYaff packages: [x.y.z]
foreach ($nuspec in $nuspecs) {
    $path = $nuspec.FullName
    $text = $results[$path].Text
    $results[$path].Text = [regex]::Replace($text, "(<dependency id=""SpinYaff\.[^""]+"" version=""\[)$old(\]"")", "`${1}$Version`${2}")

    $stale = [regex]::Matches($results[$path].Text, "<dependency id=""SpinYaff\.[^""]+"" version=""\[(?!$([regex]::Escape($Version))\])[^""]*""")
    foreach ($dependency in $stale) { [void]$problems.Add("$(Get-Relative $path): $($dependency.Value) is not $current") }
}

# package-lock.json: the root entries (the file's own version and the one of packages[""])
$lockPath = Join-Path $src "SpinYaff\package-lock.json"
$lock = Read-Text $lockPath
$lockText = $lock.Text
$rootVersion = [regex]::Match($lockText, "\A\{\s*""name"":\s*""[^""]*"",\s*""version"":\s*""([^""]*)""")
$packageVersion = [regex]::Match($lockText, """packages"":\s*\{\s*"""":\s*\{\s*""name"":\s*""[^""]*"",\s*""version"":\s*""([^""]*)""")
if (-not $rootVersion.Success -or $rootVersion.Groups[1].Value -ne $current -or -not $packageVersion.Success -or $packageVersion.Groups[1].Value -ne $current) {
    [void]$problems.Add("$(Get-Relative $lockPath): the root version is not $current")
}
else {
    foreach ($group in @($packageVersion.Groups[1], $rootVersion.Groups[1])) {
        $lockText = $lockText.Substring(0, $group.Index) + $Version + $lockText.Substring($group.Index + $group.Length)
    }
    $results[$lockPath] = @{ Text = $lockText; Bom = $lock.Bom }
}

# CHANGES.md: a section for the new version at the top
$changesPath = Join-Path $root "CHANGES.md"
$changelog = Read-Text $changesPath
$changelogText = $changelog.Text
$escapedVersion = [regex]::Escape($Version)
if ([regex]::IsMatch($changelogText, "(?m)^# (SpinYaff|YetAnotherForum\.NET) v$escapedVersion\r?$")) {
    Write-Host "CHANGES.md already has a section for v$Version"
}
else {
    $first = [regex]::Match($changelogText, "(?m)^# (SpinYaff|YetAnotherForum\.NET) v")
    if (-not $first.Success) { [void]$problems.Add("CHANGES.md: no release section") }
    else {
        # the line ending of the section below; the emojis of the headings as code points (Windows PowerShell reads
        # the script as ANSI)
        $newline = if ($changelogText.IndexOf("`r`n", $first.Index) -eq $changelogText.IndexOf("`n", $first.Index) - 1) { "`r`n" } else { "`n" }
        $tools = [char]::ConvertFromUtf32(0x1F6E0) + [char]0xFE0F
        $bug = [char]::ConvertFromUtf32(0x1F41E)
        $section = "# SpinYaff v$Version$newline## $tools Improvements$newline* $newline$newline## $bug Bug fixes$newline* $newline$newline"
        $changelogText = $changelogText.Insert($first.Index, $section)
        $results[$changesPath] = @{ Text = $changelogText; Bom = $changelog.Bom }
    }
}

# a new major version: the release workflow only releases its own major version
if ($newMajor -ne $oldMajor) {
    $build = Join-Path $root ".github\workflows\build.yml"
    $release = Join-Path $root ".github\workflows\release-master.yml"

    $buildFile = Read-Text $build
    $buildName = "SpinYaff v$oldMajor (.NET"
    if (-not $buildFile.Text.Contains($buildName)) { [void]$problems.Add(".github/workflows/build.yml: no name '$buildName'") }
    $results[$build] = @{ Text = $buildFile.Text.Replace($buildName, "SpinYaff v$newMajor (.NET"); Bom = $buildFile.Bom }

    $releaseFile = Read-Text $release
    $releaseText = $releaseFile.Text
    foreach ($pair in @(
            @("SpinYaff v$oldMajor (.NET", "SpinYaff v$newMajor (.NET"),
            @("Release SpinYaff v$oldMajor.x.x", "Release SpinYaff v$newMajor.x.x"),
            @("Check version is v$oldMajor.x", "Check version is v$newMajor.x"),
            @("!= $oldMajor.* ]]", "!= $newMajor.* ]]"),
            @("is not a $oldMajor.x.x release", "is not a $newMajor.x.x release"))) {
        if (-not $releaseText.Contains($pair[0])) { [void]$problems.Add(".github/workflows/release-master.yml: no '$($pair[0])'") }
        $releaseText = $releaseText.Replace($pair[0], $pair[1])
    }
    $results[$release] = @{ Text = $releaseText; Bom = $releaseFile.Bom }
}

if ($problems.Count -gt 0) {
    $problems | ForEach-Object { Write-Host "  $_" -ForegroundColor Red }
    throw "Not changed: $($problems.Count) file(s) don't have the version $current (see above)"
}

$written = 0
foreach ($path in $results.Keys) {
    $original = (Read-Text $path).Text
    if ($original -eq $results[$path].Text) { continue }

    if ($PSCmdlet.ShouldProcess((Get-Relative $path), "set version $Version")) {
        Write-Text $path $results[$path].Text $results[$path].Bom
        Write-Host "  $(Get-Relative $path)"
    }
    $written++
}

Write-Host ""
Write-Host "$current -> $Version in $written files."
if ($results.Contains($changesPath)) {
    Write-Host "Fill in the section of v$Version in CHANGES.md (the release notes) and remove the empty headings."
}
if ($newMajor -ne $oldMajor) {
    Write-Host "New major version: release-master.yml now releases $newMajor.x versions; docs/api/public-api.txt lists the supported API to check for breaking changes."
}
