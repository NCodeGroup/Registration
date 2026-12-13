# Copyright © NCode Group
# SPDX-License-Identifier: Apache-2.0

#requires -version 7
<#
.SYNOPSIS
    Checks the API map against the public API files: every public API line is in exactly one entry of the map, and
    every line the map lists is public.
.DESCRIPTION
    The API map on /reference/api-map/ is the data in docs/site/_components/data/api-map.json, which the toolchain's
    ApiMap component renders. Each of its entries lists in `api` the lines of
    src/NCode.Registration/PublicAPI.Shipped.txt and src/NCode.Registration/PublicAPI.Unshipped.txt it covers, so a
    member has its entry from the change that adds it, before a release moves its line into PublicAPI.Shipped.txt.
    The public API lines are the lines of PublicAPI.Shipped.txt, leaving out each one a *REMOVED* line of
    PublicAPI.Unshipped.txt names, then the other lines of PublicAPI.Unshipped.txt. Each file's lines are read
    without their trailing white space, leaving out empty lines and lines that start with #. Lines are compared as
    ordinal strings.

    Reports, in this order: the map file or PublicAPI.Unshipped.txt is missing, or PublicAPI.Shipped.txt holds no
    line, each of which stops the check; each public API line no entry lists, in that order; each line an entry lists
    that is not public, in entry order; each line listed more than once, in the order it is first listed, with the id
    of each entry that lists it. Prints nothing when none holds; otherwise prints 'API map: FAILED.' and each problem,
    and exits 1. build/gate.ps1 runs it, after build/Test-AssertApiMap.ps1, which tests it.
.PARAMETER Root
    The repository root; build/Test-AssertApiMap.ps1 points it at a fixture folder.
#>
[CmdletBinding()]
param([string]$Root = (Split-Path -Parent $PSScriptRoot))
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $Root
try {
    $shippedPath = 'src/NCode.Registration/PublicAPI.Shipped.txt'
    $unshippedPath = 'src/NCode.Registration/PublicAPI.Unshipped.txt'
    $mapPath = 'docs/site/_components/data/api-map.json'
    $removedPrefix = '*REMOVED*'
    foreach ($path in $mapPath, $unshippedPath) {
        if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
            'API map: FAILED.'
            "API map: $path does not exist"
            exit 1
        }
    }
    # A file's lines without their trailing white space, leaving out empty lines and lines that start with #.
    function Read-ApiLine([string]$Path) {
        foreach ($line in [IO.File]::ReadLines([IO.Path]::Combine($PWD.Path, $Path))) {
            $text = $line.TrimEnd()
            if ($text.Length -and -not $text.StartsWith('#', [StringComparison]::Ordinal)) { $text }
        }
    }
    $shipped = @(Read-ApiLine $shippedPath)
    # A misread file yields no lines, and a map checked against nothing would pass.
    if ($shipped.Count -eq 0) {
        'API map: FAILED.'
        "API map: $shippedPath holds no shipped line"
        exit 1
    }
    $unshipped = @(Read-ApiLine $unshippedPath)
    # A *REMOVED* line of PublicAPI.Unshipped.txt takes its shipped line out of the public API; every other line adds one.
    $removed = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $public = [Collections.Generic.List[string]]::new()
    foreach ($text in $unshipped) {
        if ($text.StartsWith($removedPrefix, [StringComparison]::Ordinal)) { [void]$removed.Add($text.Substring($removedPrefix.Length)) }
    }
    foreach ($text in $shipped) {
        if (-not $removed.Contains($text)) { $public.Add($text) }
    }
    foreach ($text in $unshipped) {
        if (-not $text.StartsWith($removedPrefix, [StringComparison]::Ordinal)) { $public.Add($text) }
    }
    $map = Get-Content -LiteralPath $mapPath -Raw | ConvertFrom-Json -AsHashtable
    # The map's lines in entry order, and the ids of the entries that list each one, in the order it is first listed.
    $listings = [Collections.Generic.List[object]]::new()
    $ids = [Collections.Generic.Dictionary[string, [Collections.Generic.List[string]]]]::new([StringComparer]::Ordinal)
    $first = [Collections.Generic.List[string]]::new()
    foreach ($entry in $map['entries']) {
        if (-not $entry.ContainsKey('api')) { continue }
        foreach ($line in $entry['api']) {
            $listings.Add([pscustomobject]@{ Line = $line; Id = $entry['id'] })
            if (-not $ids.ContainsKey($line)) {
                $ids[$line] = [Collections.Generic.List[string]]::new()
                $first.Add($line)
            }
            $ids[$line].Add($entry['id'])
        }
    }
    $publicSet = [Collections.Generic.HashSet[string]]::new($public, [StringComparer]::Ordinal)
    $problems = @(
        $public | Where-Object { -not $ids.ContainsKey($_) } | ForEach-Object { "API map: no entry for '$_'" }
        $listings | Where-Object { -not $publicSet.Contains($_.Line) } | ForEach-Object { "API map: '$($_.Line)' (entry $($_.Id)) is not in PublicAPI.Shipped.txt or PublicAPI.Unshipped.txt" }
        $first | Where-Object { $ids[$_].Count -gt 1 } | ForEach-Object { "API map: '$_' is listed $($ids[$_].Count) times: $($ids[$_] -join ', ')" }
    )
    if ($problems) { 'API map: FAILED.'; $problems; exit 1 }
}
finally { Pop-Location }
