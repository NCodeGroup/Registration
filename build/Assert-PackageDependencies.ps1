# Copyright © NCode Group
# SPDX-License-Identifier: Apache-2.0

#requires -version 7
<#
.SYNOPSIS
    Checks that each package the pack writes lists exactly the dependencies build/PackageDependencies.json gives it
    (ADR-1028).
.DESCRIPTION
    build/PackageDependencies.json maps each package id to the ids of the packages it depends on, as the decision
    records decide them. Reads every .nupkg in artifacts/packages, which the full gate's pack writes, in name order:
    the .nuspec at the package's root, its id, and the id of each dependency in every dependency group. Ids are
    compared ignoring case, as NuGet compares them.

    Reports, in this order: build/PackageDependencies.json is missing, artifacts/packages holds no .nupkg, or the file
    is not valid JSON, each of which stops the check; then, for each package, a package that is not a readable zip or
    holds no .nuspec, a nuspec that is not valid XML or has no id, a package the file has no entry for, a dependency
    with no id or a blank one, each dependency the nuspec lists that the entry doesn't give, in the nuspec's order, and
    each dependency the entry gives that the nuspec doesn't list, in the entry's order. Prints nothing when none holds;
    otherwise prints 'Package dependencies: FAILED.' and each problem, and exits 1. build/gate.ps1 runs it after
    build/dod.ps1's pack, and after build/Test-AssertPackageDependencies.ps1, which tests it.
.PARAMETER Root
    The repository root; build/Test-AssertPackageDependencies.ps1 points it at a fixture folder.
#>
[CmdletBinding()]
param([string]$Root = (Split-Path -Parent $PSScriptRoot))
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $Root
try {
    $allowedPath = 'build/PackageDependencies.json'
    $packagesPath = 'artifacts/packages'
    if (-not (Test-Path -LiteralPath $allowedPath -PathType Leaf)) {
        'Package dependencies: FAILED.'
        "Package dependencies: $allowedPath does not exist"
        exit 1
    }
    # A missing folder holds no package, and a check of no package would pass.
    $packages = @(Get-ChildItem -LiteralPath $packagesPath -File -ErrorAction Ignore | Where-Object Extension -EQ '.nupkg' | Sort-Object Name)
    if ($packages.Count -eq 0) {
        'Package dependencies: FAILED.'
        "Package dependencies: $packagesPath holds no .nupkg"
        exit 1
    }
    # A file that isn't JSON fails with its path, not with an error that names no file.
    try { $json = Get-Content -LiteralPath $allowedPath -Raw | ConvertFrom-Json -AsHashtable }
    catch {
        'Package dependencies: FAILED.'
        "Package dependencies: $allowedPath is not valid JSON"
        exit 1
    }
    $entries = [Collections.Generic.Dictionary[string, string[]]]::new([StringComparer]::OrdinalIgnoreCase)
    foreach ($key in $json.Keys) { $entries[$key] = [string[]]@($json[$key]) }
    $problems = foreach ($package in $packages) {
        # A package that isn't a whole zip, or a nuspec that isn't XML, is a problem of its package, named without the
        # reader's message, whose wording differs across runtimes; the check goes on to the next package.
        try {
            $zip = [IO.Compression.ZipFile]::OpenRead($package.FullName)
            try {
                # The package's own nuspec is the one at its root.
                $entry = $zip.Entries | Where-Object { -not $_.FullName.Contains('/') -and $_.FullName.EndsWith('.nuspec', [StringComparison]::OrdinalIgnoreCase) } | Select-Object -First 1
                if (-not $entry) { "Package dependencies: $($package.Name) holds no .nuspec"; continue }
                $reader = [IO.StreamReader]::new($entry.Open())
                try { $text = $reader.ReadToEnd() }
                finally { $reader.Dispose() }
            }
            finally { $zip.Dispose() }
        }
        catch { "Package dependencies: $($package.Name) cannot be read as a package"; continue }
        try { $nuspec = [xml]$text }
        catch { "Package dependencies: the nuspec of $($package.Name) is not valid XML"; continue }
        $metadata = "/*[local-name()='package']/*[local-name()='metadata']"
        $idNode = $nuspec.SelectSingleNode("$metadata/*[local-name()='id']")
        if (-not $idNode -or -not $idNode.InnerText.Trim()) { "Package dependencies: the nuspec of $($package.Name) has no id"; continue }
        $id = $idNode.InnerText.Trim()
        if (-not $entries.ContainsKey($id)) { "Package dependencies: $allowedPath has no entry for $id"; continue }
        # Each dependency once, in the nuspec's order, from every target framework's group.
        $listedSet = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
        $listed = [Collections.Generic.List[string]]::new()
        # A dependency with no id, or a blank one, names no package to compare: one problem for the package, however
        # many groups hold it.
        $noId = $false
        foreach ($node in $nuspec.SelectNodes("$metadata/*[local-name()='dependencies']//*[local-name()='dependency']")) {
            $dependency = $node.GetAttribute('id')
            if (-not $dependency.Trim()) { $noId = $true; continue }
            if ($listedSet.Add($dependency)) { $listed.Add($dependency) }
        }
        if ($noId) { "Package dependencies: $id lists a dependency with no id" }
        $allowed = $entries[$id]
        $allowedSet = [Collections.Generic.HashSet[string]]::new($allowed, [StringComparer]::OrdinalIgnoreCase)
        foreach ($dependency in $listed) {
            if (-not $allowedSet.Contains($dependency)) { "Package dependencies: $id lists $dependency, which $allowedPath does not allow" }
        }
        foreach ($dependency in $allowed) {
            if (-not $listedSet.Contains($dependency)) { "Package dependencies: $id does not list $dependency, which $allowedPath gives it" }
        }
    }
    if ($problems) { 'Package dependencies: FAILED.'; $problems; exit 1 }
    exit 0
}
finally { Pop-Location }
