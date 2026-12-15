# Copyright © NCode Group
# SPDX-License-Identifier: Apache-2.0

#requires -version 7
<#
.SYNOPSIS
    Moves the analyzer rules a release ships into AnalyzerReleases.Shipped.md, and checks that each rule is listed
    under the release that shipped it (ADR-1030).
.DESCRIPTION
    src/NCode.Registration.Analyzers/AnalyzerReleases.Unshipped.md lists the rules the next release adds, removes or
    changes, and AnalyzerReleases.Shipped.md lists each release's rules under its '## Release <version>' heading, as
    Microsoft's release tracking guide says. An entry is a row of a '### New Rules', '### Removed Rules' or
    '### Changed Rules' table; two rows are the same entry when their tables' names and every cell but the last, Notes,
    match.

    With -Release <version>, moves entries into a '## Release <version>' section at the end of
    AnalyzerReleases.Shipped.md: every entry AnalyzerReleases.Unshipped.md lists, or, when the tag v<version> exists,
    only the entries that tag's AnalyzerReleases.Unshipped.md lists, so a release already tagged is caught up without
    taking a later change's entries. The change that releases a version runs it.

    With -Check, the default, prints nothing when each '## Release <version>' heading names a version, follows an older
    one, and either has a tag v<version> whose AnalyzerReleases.Unshipped.md, or whose AnalyzerReleases.Shipped.md
    under the same heading, lists each of its entries, or has no tag and is the version version.json gives; and when
    no entry of AnalyzerReleases.Unshipped.md is one that a version tag merged into HEAD listed as unshipped. Otherwise
    prints 'Analyzer releases: FAILED.' and each problem, and exits 1. build/gate.ps1 runs it.

    Reads the two files and version.json from the working tree, and the tags and the files at each tag with git. A
    failed read, or a table of another name, prints 'Analyzer releases: FAILED.' and the error, and exits 1.
.PARAMETER Release
    The version whose '## Release <version>' section the entries move into, such as 1.2.3.
.PARAMETER Check
    Selects the check of the two files against version.json and the tags, which the script runs whenever -Release isn't
    given, so the switch only names that mode, as build/gate.ps1's call does; the script never reads it.
.PARAMETER Root
    The repository root; build/Test-UpdateAnalyzerReleases.ps1 points it at a fixture repository.
.EXAMPLE
    ./build/Update-AnalyzerReleases.ps1 -Release 1.5.0
.EXAMPLE
    ./build/Update-AnalyzerReleases.ps1 -Check
#>
[CmdletBinding(DefaultParameterSetName = 'Check')]
param(
    [Parameter(Mandatory, ParameterSetName = 'Release')][string]$Release,
    [Parameter(ParameterSetName = 'Check')][switch]$Check,
    [string]$Root = (Split-Path -Parent $PSScriptRoot)
)
$ErrorActionPreference = 'Stop'
$shippedPath = 'src/NCode.Registration.Analyzers/AnalyzerReleases.Shipped.md'
$unshippedPath = 'src/NCode.Registration.Analyzers/AnalyzerReleases.Unshipped.md'
$sections = @('New Rules', 'Removed Rules', 'Changed Rules')
# The start of a '## Release <version>' heading.
$releasePrefix = '## Release '
# A version's major.minor.patch in ASCII digits: .NET's \d also matches other scripts' digits, such as U+0662, which
# [version] doesn't read.
$versionPattern = '[0-9]+\.[0-9]+\.[0-9]+'
$utf8 = [Text.UTF8Encoding]::new($false)

# Each table row of a release file: the '## Release' heading above it ('' when there is none), its table's name, header
# and separator lines, the row, its rule's ID and its key, the table's name and every cell but Notes.
function Read-Entry([string[]]$Lines, [string]$Name) {
    $release = ''
    $section = $null
    $header = $null
    $separator = $null
    foreach ($line in $Lines) {
        $text = $line.Trim()
        if ($text.StartsWith($releasePrefix, [StringComparison]::Ordinal)) { $release = $text.Substring($releasePrefix.Length).Trim(); $section = $null; continue }
        if ($text.StartsWith('### ', [StringComparison]::Ordinal)) {
            $section = $text.Substring(4).Trim()
            if ($section -cnotin $sections) { throw "$Name has the table ### $section, which isn't New Rules, Removed Rules or Changed Rules." }
            $header = $null
            $separator = $null
            continue
        }
        if (-not $section -or -not $text.Contains('|')) { continue }
        if (-not $header) { $header = $text; continue }
        if (-not $separator) { $separator = $text; continue }
        $cells = @($text.Split('|') | ForEach-Object { $_.Trim() })
        $key = (@($section) + @($cells | Select-Object -First ($cells.Count - 1))) -join '|'
        [pscustomobject]@{ Release = $release; Section = $section; Header = $header; Separator = $separator; Row = $text; Id = $cells[0]; Key = $key }
    }
}

function Read-WorkingFile([string]$Path) {
    $full = Join-Path $Root $Path
    if (-not (Test-Path -LiteralPath $full -PathType Leaf)) { throw "$Path is missing." }
    @(Get-Content -LiteralPath $full)
}

# The file's lines at the tag, or none when the tag has no such file.
function Read-TagFile([string]$Tag, [string]$Path) {
    $listed = @(git -C $Root ls-tree --name-only "refs/tags/$Tag" -- $Path)
    if ($LASTEXITCODE) { throw "git ls-tree $Tag failed with exit code $LASTEXITCODE." }
    if (-not $listed.Count) { return @() }
    $lines = @(git -C $Root show "refs/tags/${Tag}:$Path")
    if ($LASTEXITCODE) { throw "git show ${Tag}:$Path failed with exit code $LASTEXITCODE." }
    $lines
}

function Test-Tag([string]$Tag) {
    $found = @(git -C $Root tag --list $Tag)
    if ($LASTEXITCODE) { throw "git tag --list $Tag failed with exit code $LASTEXITCODE." }
    $found -ccontains $Tag
}

# The lines of each table that holds one of the entries, in the order New, Removed, Changed, each after a blank line.
function Format-ReleaseTable([object[]]$Entries) {
    foreach ($section in $sections) {
        $rows = @($Entries | Where-Object Section -CEQ $section)
        if (-not $rows.Count) { continue }
        ''
        "### $section"
        ''
        $rows[0].Header
        $rows[0].Separator
        $rows | ForEach-Object Row
    }
}

function Get-Heading([string[]]$Lines) {
    @($Lines | ForEach-Object { $_.Trim() } | Where-Object { $_.StartsWith($releasePrefix, [StringComparison]::Ordinal) } | ForEach-Object { $_.Substring($releasePrefix.Length).Trim() })
}

try {
    $Root = (Resolve-Path -LiteralPath $Root).Path
    if ($PSCmdlet.ParameterSetName -eq 'Release') {
        if ($Release -cnotmatch "^$versionPattern\z") { throw "'$Release' isn't a version such as 1.2.3." }
        $shippedLines = Read-WorkingFile $shippedPath
        foreach ($heading in Get-Heading $shippedLines) {
            if ($heading -cnotmatch "^$versionPattern\z" -or [version]$heading -ge [version]$Release) {
                throw "$shippedPath already lists $releasePrefix$heading, which isn't older than $Release."
            }
        }
        $unshippedLines = Read-WorkingFile $unshippedPath
        $entries = @(Read-Entry $unshippedLines $unshippedPath)
        $tag = "v$Release"
        $moving = $entries
        if (Test-Tag $tag) {
            $tagged = @(Read-Entry (Read-TagFile $tag $unshippedPath) "${tag}:$unshippedPath" | ForEach-Object Key)
            $moving = @($entries | Where-Object { $_.Key -cin $tagged })
        }
        if (-not $moving.Count) { "No entry to move into $releasePrefix$Release."; exit 0 }
        $moved = @($moving | ForEach-Object Key)
        $kept = @($entries | Where-Object { $_.Key -cnotin $moved })
        $shipped = ($shippedLines -join "`n").TrimEnd() + "`n`n$releasePrefix$Release`n" + (@(Format-ReleaseTable $moving) -join "`n") + "`n"
        $comments = @($unshippedLines | Where-Object { $_.StartsWith(';', [StringComparison]::Ordinal) })
        $unshipped = ((@($comments) + @(Format-ReleaseTable $kept)) -join "`n") + "`n"
        [IO.File]::WriteAllText((Join-Path $Root $shippedPath), $shipped, $utf8)
        [IO.File]::WriteAllText((Join-Path $Root $unshippedPath), $unshipped, $utf8)
        $noun = if ($moving.Count -eq 1) { 'entry' } else { 'entries' }
        "Moved $($moving.Count) $noun into $releasePrefix$Release of $shippedPath."
        exit 0
    }

    $versionText = Get-Content -Raw -LiteralPath (Join-Path $Root 'version.json')
    try { $version = ($versionText | ConvertFrom-Json).version } catch { throw "version.json isn't valid JSON." }
    $shippedLines = Read-WorkingFile $shippedPath
    $shipped = @(Read-Entry $shippedLines $shippedPath)
    $problems = [Collections.Generic.List[string]]::new()
    $previous = $null
    foreach ($heading in Get-Heading $shippedLines) {
        if ($heading -cnotmatch "^$versionPattern\z") { $problems.Add("$shippedPath has $releasePrefix$heading, which isn't a version such as 1.2.3."); continue }
        if ($previous -and [version]$heading -le [version]$previous) {
            $problems.Add("$shippedPath lists $releasePrefix$heading after $releasePrefix${previous}: list each release once, after the older ones.")
        }
        $previous = $heading
        $tag = "v$heading"
        if (Test-Tag $tag) {
            $tagged = @(@(Read-Entry (Read-TagFile $tag $unshippedPath) "${tag}:$unshippedPath") + @(Read-Entry (Read-TagFile $tag $shippedPath) "${tag}:$shippedPath" | Where-Object Release -CEQ $heading) | ForEach-Object Key)
            foreach ($entry in @($shipped | Where-Object Release -CEQ $heading)) {
                if ($entry.Key -cnotin $tagged) { $problems.Add("$shippedPath lists $($entry.Id) under $releasePrefix$heading, which tag $tag didn't ship: list it under $releasePrefix$version, the version version.json gives.") }
            }
        }
        elseif ($heading -cne $version) {
            $problems.Add("$shippedPath has $releasePrefix$heading, which has no tag $tag and isn't the version version.json gives, ${version}: name the release this change makes, or fetch the tags with git fetch --tags.")
        }
    }
    $unshipped = @(Read-Entry (Read-WorkingFile $unshippedPath) $unshippedPath)
    if ($unshipped.Count) {
        $tags = @(git -C $Root tag --list --merged HEAD 'v*')
        if ($LASTEXITCODE) { throw "git tag --list --merged HEAD failed with exit code $LASTEXITCODE." }
        $tags = @($tags | Where-Object { $_ -cmatch "^v$versionPattern\z" } | Sort-Object { [version]$_.Substring(1) })
        $released = @{}
        foreach ($tag in $tags) { $released[$tag] = @(Read-Entry (Read-TagFile $tag $unshippedPath) "${tag}:$unshippedPath" | ForEach-Object Key) }
        foreach ($entry in $unshipped) {
            $tag = $tags | Where-Object { $entry.Key -cin $released[$_] } | Select-Object -First 1
            if ($tag) { $problems.Add("$unshippedPath lists $($entry.Id), which $tag shipped: run ./build/Update-AnalyzerReleases.ps1 -Release $($tag.Substring(1)).") }
        }
    }
    if ($problems.Count) { 'Analyzer releases: FAILED.'; $problems; exit 1 }
    exit 0
}
catch {
    "Analyzer releases: FAILED. $($_.Exception.Message)"
    exit 1
}
