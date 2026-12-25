# Copyright © NCode Group
# SPDX-License-Identifier: Apache-2.0

#requires -version 7
<#
.SYNOPSIS
    Tests build/Assert-PackageDependencies.ps1 against fixture folders, offline.
.DESCRIPTION
    Covers a package that lists exactly the dependencies its entry gives, also in another case and in two target
    framework groups, and a package whose id is in another case than its entry; a package with no dependency and an
    empty entry; a symbol package beside a package; an extra dependency; a missing dependency; an extra dependency in a
    second group, and in both groups; a dependency with no id, in both groups, or a blank one; a package the file has no
    entry for; two packages that each fail; a package with no nuspec, or whose only nuspec is in a folder; a nuspec with
    no id, or a blank one; a truncated package, then a package that fails; a nuspec that is not XML; a file that is not
    JSON; no package; and no file. Each fixture is a folder under the temp path, not a repository, that holds
    build/PackageDependencies.json and artifacts/packages, each package a zip with a nuspec at its root, as dotnet pack
    writes it. Each case checks the exit code and every line the check prints. Exits 1 on the first failed check.
    build/gate.ps1 runs it before the check.
#>
$ErrorActionPreference = 'Stop'
$script = Join-Path $PSScriptRoot 'Assert-PackageDependencies.ps1'
$utf8 = [Text.UTF8Encoding]::new($false)
$allowedPath = 'build/PackageDependencies.json'
$binder = 'Microsoft.Extensions.Configuration.Binder'
$options = 'Microsoft.Extensions.Options'
$extra = 'Microsoft.Extensions.Configuration'
$allowedJson = "{`n  `"NCode.Registration`": [`"$binder`", `"$options`"],`n  `"NCode.Registration.Analyzers`": []`n}`n"

# A nuspec for the package $Id, or with no id when $Id is empty, with one dependency group per item of $Groups,
# each an array of dependency ids, where an empty id writes a dependency with no id attribute, and no dependencies
# element when $Groups is empty.
function New-Nuspec([string]$Id, [object[]]$Groups) {
    $frameworks = 'net10.0', 'netstandard2.0'
    $lines = [Collections.Generic.List[string]]::new()
    $lines.Add('<?xml version="1.0" encoding="utf-8"?>')
    $lines.Add('<package xmlns="http://schemas.microsoft.com/packaging/2013/05/nuspec.xsd">')
    $lines.Add('  <metadata>')
    if ($Id) { $lines.Add("    <id>$Id</id>") }
    $lines.Add('    <version>1.0.0</version>')
    if ($Groups.Count) {
        $lines.Add('    <dependencies>')
        for ($i = 0; $i -lt $Groups.Count; $i++) {
            $lines.Add("      <group targetFramework=`"$($frameworks[$i])`">")
            foreach ($dependency in $Groups[$i]) {
                $idAttribute = if ($dependency) { "id=`"$dependency`" " } else { '' }
                $lines.Add("        <dependency $($idAttribute)version=`"10.0.16`" exclude=`"Build,Analyzers`" />")
            }
            $lines.Add('      </group>')
        }
        $lines.Add('    </dependencies>')
    }
    $lines.Add('  </metadata>')
    $lines.Add('</package>')
    ($lines -join "`n") + "`n"
}

# A package of the fixture: its file name, and its nuspec's text.
function New-Package([string]$Id, [object[]]$Groups, [string]$Extension = 'nupkg') {
    $nuspec = New-Nuspec $Id $Groups
    @{ File = "$Id.1.0.0.$Extension"; Nuspec = $nuspec }
}

# Writes a package as a zip that holds its nuspec at the path $Entry, or at its root as Package.nuspec when $Entry is
# empty, or only a readme when $Nuspec is empty.
function Write-Package([string]$Path, [string]$Nuspec, [string]$Entry) {
    $zip = [IO.Compression.ZipFile]::Open($Path, [IO.Compression.ZipArchiveMode]::Create)
    try {
        $name = if (-not $Nuspec) { 'readme.md' } elseif ($Entry) { $Entry } else { 'Package.nuspec' }
        $text = if ($Nuspec) { $Nuspec } else { "No nuspec.`n" }
        $stream = $zip.CreateEntry($name).Open()
        $writer = [IO.StreamWriter]::new($stream, $utf8)
        try { $writer.Write($text) }
        finally { $writer.Dispose() }
    }
    finally { $zip.Dispose() }
}

function Invoke-Case {
    param(
        [string]$Name,
        [hashtable[]]$Packages = @(),
        [string[]]$Problems = @(),
        [string]$AllowedText = $allowedJson,
        [switch]$NoAllowedFile
    )
    $root = Join-Path ([IO.Path]::GetTempPath()) "package-dependencies-test-$([guid]::NewGuid().ToString('N'))"
    New-Item -ItemType Directory -Path $root | Out-Null
    try {
        $packageFolder = Join-Path $root 'artifacts/packages'
        New-Item -ItemType Directory -Path $packageFolder -Force | Out-Null
        if (-not $NoAllowedFile) {
            New-Item -ItemType Directory -Path (Join-Path $root 'build') | Out-Null
            [IO.File]::WriteAllText((Join-Path $root $allowedPath), $AllowedText, $utf8)
        }
        foreach ($package in $Packages) {
            $path = Join-Path $packageFolder $package.File
            Write-Package $path $package.Nuspec $package.Entry
            # A truncated package keeps the first half of its bytes, as a pack cut off while it writes leaves it.
            if ($package.Truncated) {
                $bytes = [IO.File]::ReadAllBytes($path)
                [IO.File]::WriteAllBytes($path, [byte[]]($bytes[0..([int][Math]::Floor($bytes.Length / 2) - 1)]))
            }
        }

        # A child pwsh, as build/Test-AssertMarkdown.ps1 runs its check: the check's exit, a throw and its preferences
        # stay out of this session, and its exit code is the process's.
        $printed = @(pwsh -NoProfile -NonInteractive -File $script -Root $root 2>&1 | ForEach-Object { "$_" })

        $code = $LASTEXITCODE
        $expectedCode = if ($Problems) { 1 } else { 0 }
        if ($code -ne $expectedCode) { throw "exited $code instead of $expectedCode" }
        $expected = if ($Problems) { @('Package dependencies: FAILED.') + $Problems } else { @() }
        if (($printed -join "`n") -cne ($expected -join "`n")) { throw "printed:`n$($printed -join "`n")" }
    }
    catch { Write-Host "FAILED: $Name`n$_"; exit 1 }
    finally { Remove-Item -LiteralPath $root -Recurse -Force }
    Write-Host "ok: $Name"
}

$fail = "Package dependencies:"
Invoke-Case 'the allowed dependencies' -Packages (New-Package 'NCode.Registration' (, @($binder, $options)))
Invoke-Case 'the allowed dependencies in another case' `
    -Packages (New-Package 'NCode.Registration' (, @($binder.ToLowerInvariant(), $options.ToUpperInvariant())))
Invoke-Case 'the allowed dependencies in two groups' `
    -Packages (New-Package 'NCode.Registration' @($binder, $options), @($options, $binder))
Invoke-Case 'a package id in another case' -Packages (New-Package 'ncode.registration' (, @($binder, $options)))
Invoke-Case 'no dependency and an empty entry' -Packages (New-Package 'NCode.Registration.Analyzers' @())
Invoke-Case 'a symbol package beside the package' `
    -Packages (New-Package 'NCode.Registration' (, @($binder, $options))), (New-Package 'NCode.Registration' (, @($binder, $options, $extra)) 'snupkg')
Invoke-Case 'an extra dependency' -Packages (New-Package 'NCode.Registration' (, @($binder, $options, $extra))) `
    -Problems "$fail NCode.Registration lists $extra, which $allowedPath does not allow"
Invoke-Case 'a missing dependency' -Packages (New-Package 'NCode.Registration' (, @($binder))) `
    -Problems "$fail NCode.Registration does not list $options, which $allowedPath gives it"
Invoke-Case 'an extra dependency in a second group' `
    -Packages (New-Package 'NCode.Registration' @($binder, $options), @($binder, $options, $extra)) `
    -Problems "$fail NCode.Registration lists $extra, which $allowedPath does not allow"
Invoke-Case 'an extra dependency in both groups' `
    -Packages (New-Package 'NCode.Registration' @($binder, $options, $extra), @($binder, $options, $extra)) `
    -Problems "$fail NCode.Registration lists $extra, which $allowedPath does not allow"
Invoke-Case 'a dependency with no id, in both groups' `
    -Packages (New-Package 'NCode.Registration' @($binder, $options, ''), @($binder, $options, '')) `
    -Problems "$fail NCode.Registration lists a dependency with no id"
Invoke-Case 'a dependency with a blank id' -Packages (New-Package 'NCode.Registration' (, @($binder, $options, ' '))) `
    -Problems "$fail NCode.Registration lists a dependency with no id"
Invoke-Case 'a package with no entry' -Packages (New-Package 'NCode.Other' (, @($binder))) `
    -Problems "$fail $allowedPath has no entry for NCode.Other"
Invoke-Case 'two packages that each fail' `
    -Packages (New-Package 'NCode.Registration.Analyzers' (, @($binder))), (New-Package 'NCode.Registration' (, @($binder, $options, $extra))) `
    -Problems "$fail NCode.Registration lists $extra, which $allowedPath does not allow", "$fail NCode.Registration.Analyzers lists $binder, which $allowedPath does not allow"
Invoke-Case 'a package with no nuspec' -Packages @{ File = 'NCode.Registration.1.0.0.nupkg'; Nuspec = '' } `
    -Problems "$fail NCode.Registration.1.0.0.nupkg holds no .nuspec"
Invoke-Case 'a nuspec with no id' -Packages @{ File = 'NCode.Registration.1.0.0.nupkg'; Nuspec = (New-Nuspec '' (, @($binder))) } `
    -Problems "$fail the nuspec of NCode.Registration.1.0.0.nupkg has no id"
Invoke-Case 'a nuspec with a blank id' -Packages @{ File = 'NCode.Registration.1.0.0.nupkg'; Nuspec = (New-Nuspec ' ' (, @($binder))) } `
    -Problems "$fail the nuspec of NCode.Registration.1.0.0.nupkg has no id"
Invoke-Case 'a nuspec only in a folder' `
    -Packages @{ File = 'NCode.Registration.1.0.0.nupkg'; Nuspec = (New-Nuspec 'NCode.Registration' (, @($binder, $options))); Entry = 'content/Other.nuspec' } `
    -Problems "$fail NCode.Registration.1.0.0.nupkg holds no .nuspec"
Invoke-Case 'a truncated package, then a package that fails' `
    -Packages @{ File = 'NCode.Registration.1.0.0.nupkg'; Nuspec = (New-Nuspec 'NCode.Registration' (, @($binder, $options))); Truncated = $true }, (New-Package 'NCode.Registration.Analyzers' (, @($binder))) `
    -Problems "$fail NCode.Registration.1.0.0.nupkg cannot be read as a package", "$fail NCode.Registration.Analyzers lists $binder, which $allowedPath does not allow"
Invoke-Case 'a nuspec that is not XML' -Packages @{ File = 'NCode.Registration.1.0.0.nupkg'; Nuspec = "<package>`n" } `
    -Problems "$fail the nuspec of NCode.Registration.1.0.0.nupkg is not valid XML"
Invoke-Case 'a file that is not JSON' -AllowedText "{`n  `"NCode.Registration`": [`n" -Packages (New-Package 'NCode.Registration' (, @($binder, $options))) `
    -Problems "$fail $allowedPath is not valid JSON"
Invoke-Case 'no package' -Problems "$fail artifacts/packages holds no .nupkg"
Invoke-Case 'no file' -Packages (New-Package 'NCode.Registration' (, @($binder, $options))) -NoAllowedFile `
    -Problems "$fail $allowedPath does not exist"
# Every case passed. The last one left the check's exit code, 1, in $LASTEXITCODE, which a caller may read.
exit 0
