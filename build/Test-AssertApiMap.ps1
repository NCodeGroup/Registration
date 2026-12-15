# Copyright © NCode Group
# SPDX-License-Identifier: Apache-2.0

#requires -version 7
<#
.SYNOPSIS
    Tests build/Assert-ApiMap.ps1 against fixture folders, offline.
.DESCRIPTION
    Covers a map that lists every public line of both packages once, whatever the files' comment and empty lines; a
    shipped line no entry lists; a line an entry lists that is not public; a line two entries list; an unshipped line
    an entry lists; an unshipped line no entry lists; a shipped line a *REMOVED* line takes out; a line of the testing
    package no entry lists; a line an entry lists that the testing package's files don't hold; an unshipped line of
    the testing package an entry lists; an unshipped line of the testing package no entry lists; a shipped line of the
    testing package a *REMOVED* line of its own unshipped file takes out; no map file; no unshipped file of either
    package; and a shipped file of either package that holds no line. Each fixture is a folder under the temp path,
    not a repository, that holds the PublicAPI.Shipped.txt and PublicAPI.Unshipped.txt of src/NCode.Registration and
    src/NCode.Registration.Testing, and the map. Each case checks the exit code and every line the check prints.
    Exits 1 on the first failed check. build/gate.ps1 runs it before the check.
#>
$ErrorActionPreference = 'Stop'
$script = Join-Path $PSScriptRoot 'Assert-ApiMap.ps1'
$utf8 = [Text.UTF8Encoding]::new($false)
$shippedPath = 'src/NCode.Registration/PublicAPI.Shipped.txt'
$unshippedPath = 'src/NCode.Registration/PublicAPI.Unshipped.txt'
$testingShippedPath = 'src/NCode.Registration.Testing/PublicAPI.Shipped.txt'
$testingUnshippedPath = 'src/NCode.Registration.Testing/PublicAPI.Unshipped.txt'
$mapPath = 'docs/site/_components/data/api-map.json'
$type = 'NCode.Registration.MarkerFlag'
$member = 'NCode.Registration.MarkerFlag.IsDisposed.get -> bool'
$added = 'NCode.Registration.MarkerFlag.Reset() -> void'
$testingType = 'NCode.Registration.Testing.RejectedKey'
$testingMember = 'NCode.Registration.Testing.RejectedKey.Path.get -> string!'
$testingAdded = 'NCode.Registration.Testing.RejectedKey.Reason.get -> string?'

# An entry of the map, which lists the lines it covers.
function Entry([string]$Id, [string[]]$Api) { @{ id = $Id; api = @($Api) } }

# The entries of the testing package's two shipped lines, which a case lists after its own entries unless it gives
# -TestingEntries.
$defaultTestingEntries = @((Entry 'rejected-key' @($testingType)), (Entry 'rejected-key-path' @($testingMember)))

# $Entries is the map's entries before $TestingEntries, or $null for no map file. Each package's shipped file holds a
# comment, an empty line and two lines, the second with trailing white space. Each package's unshipped file holds a
# comment and that package's $Unshipped or $TestingUnshipped lines.
function Invoke-Case {
    param(
        [string]$Name,
        [hashtable[]]$Entries,
        [string[]]$Problems = @(),
        [string[]]$Unshipped = @(),
        [hashtable[]]$TestingEntries = $defaultTestingEntries,
        [string[]]$TestingUnshipped = @(),
        [switch]$NoShippedLines,
        [switch]$NoUnshippedFile,
        [switch]$NoTestingShippedLines,
        [switch]$NoTestingUnshippedFile
    )
    $root = Join-Path ([IO.Path]::GetTempPath()) "api-map-test-$([guid]::NewGuid().ToString('N'))"
    New-Item -ItemType Directory -Path $root | Out-Null
    try {
        $shipped = Join-Path $root $shippedPath
        New-Item -ItemType Directory -Path (Split-Path -Parent $shipped) -Force | Out-Null
        [IO.File]::WriteAllText($shipped, $(if ($NoShippedLines) { "#nullable enable`n" } else { "#nullable enable`n`n$type`n$member  `n" }), $utf8)
        if (-not $NoUnshippedFile) {
            [IO.File]::WriteAllText((Join-Path $root $unshippedPath), ((@('#nullable enable') + $Unshipped) -join "`n") + "`n", $utf8)
        }
        $testingShipped = Join-Path $root $testingShippedPath
        New-Item -ItemType Directory -Path (Split-Path -Parent $testingShipped) -Force | Out-Null
        [IO.File]::WriteAllText($testingShipped, $(if ($NoTestingShippedLines) { "#nullable enable`n" } else { "#nullable enable`n`n$testingType`n$testingMember  `n" }), $utf8)
        if (-not $NoTestingUnshippedFile) {
            [IO.File]::WriteAllText((Join-Path $root $testingUnshippedPath), ((@('#nullable enable') + $TestingUnshipped) -join "`n") + "`n", $utf8)
        }
        if ($null -ne $Entries) {
            $map = Join-Path $root $mapPath
            New-Item -ItemType Directory -Path (Split-Path -Parent $map) -Force | Out-Null
            $json = @{ groups = @(); entries = @($Entries) + @($TestingEntries) } | ConvertTo-Json -Depth 5
            [IO.File]::WriteAllText($map, "$json`n", $utf8)
        }

        # A child pwsh, as build/Test-AssertMarkdown.ps1 runs its check: the check's exit, a throw and its preferences
        # stay out of this session, and its exit code is the process's.
        $printed = @(pwsh -NoProfile -NonInteractive -File $script -Root $root 2>&1 | ForEach-Object { "$_" })

        $code = $LASTEXITCODE
        $expectedCode = if ($Problems) { 1 } else { 0 }
        if ($code -ne $expectedCode) { throw "exited $code instead of $expectedCode" }
        $expected = if ($Problems) { @('API map: FAILED.') + $Problems } else { @() }
        if (($printed -join "`n") -cne ($expected -join "`n")) { throw "printed:`n$($printed -join "`n")" }
    }
    catch { Write-Host "FAILED: $Name`n$_"; exit 1 }
    finally { Remove-Item -LiteralPath $root -Recurse -Force }
    Write-Host "ok: $Name"
}

Invoke-Case 'clean map' -Entries (Entry 'marker-flag' @($type)), (Entry 'marker-flag-isdisposed' @($member))
Invoke-Case 'a shipped line no entry lists' -Entries (Entry 'marker-flag' @($type)) `
    -Problems "API map: no entry for '$member'"
Invoke-Case 'a line that is not public' -Entries (Entry 'marker-flag' @($type)), (Entry 'marker-flag-isdisposed' @($member, 'NCode.Registration.MarkerFlag.Gone() -> void')) `
    -Problems "API map: 'NCode.Registration.MarkerFlag.Gone() -> void' (entry marker-flag-isdisposed) is not in PublicAPI.Shipped.txt or PublicAPI.Unshipped.txt"
Invoke-Case 'a line two entries list' -Entries (Entry 'marker-flag' @($type, $member)), (Entry 'marker-flag-isdisposed' @($member)) `
    -Problems "API map: '$member' is listed 2 times: marker-flag, marker-flag-isdisposed"
Invoke-Case 'an unshipped line an entry lists' -Unshipped $added `
    -Entries (Entry 'marker-flag' @($type)), (Entry 'marker-flag-isdisposed' @($member)), (Entry 'marker-flag-reset' @($added))
Invoke-Case 'an unshipped line no entry lists' -Unshipped $added `
    -Entries (Entry 'marker-flag' @($type)), (Entry 'marker-flag-isdisposed' @($member)) `
    -Problems "API map: no entry for '$added'"
Invoke-Case 'a shipped line a REMOVED line takes out' -Unshipped "*REMOVED*$member" `
    -Entries (Entry 'marker-flag' @($type)), (Entry 'marker-flag-isdisposed' @($member)) `
    -Problems "API map: '$member' (entry marker-flag-isdisposed) is not in PublicAPI.Shipped.txt or PublicAPI.Unshipped.txt"
Invoke-Case 'a testing package line no entry lists' -Entries (Entry 'marker-flag' @($type)), (Entry 'marker-flag-isdisposed' @($member)) `
    -TestingEntries (Entry 'rejected-key' @($testingType)) `
    -Problems "API map: no entry for '$testingMember'"
Invoke-Case 'a line the testing package does not hold' -Entries (Entry 'marker-flag' @($type)), (Entry 'marker-flag-isdisposed' @($member)) `
    -TestingEntries (Entry 'rejected-key' @($testingType)), (Entry 'rejected-key-path' @($testingMember, 'NCode.Registration.Testing.RejectedKey.Gone() -> void')) `
    -Problems "API map: 'NCode.Registration.Testing.RejectedKey.Gone() -> void' (entry rejected-key-path) is not in PublicAPI.Shipped.txt or PublicAPI.Unshipped.txt"
Invoke-Case 'a testing package unshipped line an entry lists' -TestingUnshipped $testingAdded `
    -Entries (Entry 'marker-flag' @($type)), (Entry 'marker-flag-isdisposed' @($member)) `
    -TestingEntries (Entry 'rejected-key' @($testingType)), (Entry 'rejected-key-path' @($testingMember)), (Entry 'rejected-key-reason' @($testingAdded))
Invoke-Case 'a testing package unshipped line no entry lists' -TestingUnshipped $testingAdded `
    -Entries (Entry 'marker-flag' @($type)), (Entry 'marker-flag-isdisposed' @($member)) `
    -Problems "API map: no entry for '$testingAdded'"
Invoke-Case 'a testing package shipped line a REMOVED line takes out' -TestingUnshipped "*REMOVED*$testingMember" `
    -Entries (Entry 'marker-flag' @($type)), (Entry 'marker-flag-isdisposed' @($member)) `
    -Problems "API map: '$testingMember' (entry rejected-key-path) is not in PublicAPI.Shipped.txt or PublicAPI.Unshipped.txt"
Invoke-Case 'no map file' -Entries $null -Problems "API map: $mapPath does not exist"
Invoke-Case 'no unshipped file' -Entries (Entry 'marker-flag' @($type)), (Entry 'marker-flag-isdisposed' @($member)) -NoUnshippedFile `
    -Problems "API map: $unshippedPath does not exist"
Invoke-Case 'no testing package unshipped file' -Entries (Entry 'marker-flag' @($type)), (Entry 'marker-flag-isdisposed' @($member)) -NoTestingUnshippedFile `
    -Problems "API map: $testingUnshippedPath does not exist"
Invoke-Case 'no shipped line' -Entries @() -NoShippedLines -Problems "API map: $shippedPath holds no shipped line"
Invoke-Case 'no testing package shipped line' -Entries @() -NoTestingShippedLines -Problems "API map: $testingShippedPath holds no shipped line"
# Every case passed. The last one left the check's exit code, 1, in $LASTEXITCODE, which a caller may read.
exit 0
