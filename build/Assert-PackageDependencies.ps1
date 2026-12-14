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

    Reports, in this order: build/PackageDependencies.json is missing, or artifacts/packages holds no .nupkg, each of
    which stops the check; then, for each package, a package that holds no .nuspec, a nuspec with no id, a package
    the file has no entry for, each dependency the nuspec lists that the entry doesn't give, in the nuspec's order,
    and each dependency the entry gives that the nuspec doesn't list, in the entry's order. Prints nothing when none
    holds; otherwise prints 'Package dependencies: FAILED.' and each problem, and exits 1. build/gate.ps1 runs it
    after build/dod.ps1's pack, and after build/Test-AssertPackageDependencies.ps1, which tests it.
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
    $json = Get-Content -LiteralPath $allowedPath -Raw | ConvertFrom-Json -AsHashtable
    $entries = [Collections.Generic.Dictionary[string, string[]]]::new([StringComparer]::OrdinalIgnoreCase)
    foreach ($key in $json.Keys) { $entries[$key] = [string[]]@($json[$key]) }
    $problems = foreach ($package in $packages) {
        $zip = [IO.Compression.ZipFile]::OpenRead($package.FullName)
        try {
            # The package's own nuspec is the one at its root.
            $entry = $zip.Entries | Where-Object { -not $_.FullName.Contains('/') -and $_.FullName.EndsWith('.nuspec', [StringComparison]::OrdinalIgnoreCase) } | Select-Object -First 1
            if (-not $entry) { "Package dependencies: $($package.Name) holds no .nuspec"; continue }
            $reader = [IO.StreamReader]::new($entry.Open())
            try { $nuspec = [xml]$reader.ReadToEnd() }
            finally { $reader.Dispose() }
        }
        finally { $zip.Dispose() }
        $metadata = "/*[local-name()='package']/*[local-name()='metadata']"
        $idNode = $nuspec.SelectSingleNode("$metadata/*[local-name()='id']")
        if (-not $idNode -or -not $idNode.InnerText.Trim()) { "Package dependencies: the nuspec of $($package.Name) has no id"; continue }
        $id = $idNode.InnerText.Trim()
        if (-not $entries.ContainsKey($id)) { "Package dependencies: $allowedPath has no entry for $id"; continue }
        # Each dependency once, in the nuspec's order, from every target framework's group.
        $listedSet = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
        $listed = [Collections.Generic.List[string]]::new()
        foreach ($node in $nuspec.SelectNodes("$metadata/*[local-name()='dependencies']//*[local-name()='dependency']")) {
            $dependency = $node.GetAttribute('id')
            if ($listedSet.Add($dependency)) { $listed.Add($dependency) }
        }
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
