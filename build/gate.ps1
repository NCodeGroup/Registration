# Copyright © NCode Group
# SPDX-License-Identifier: Apache-2.0

#requires -version 7
<#
.SYNOPSIS
    The project's gate: the sample key check (build/Assert-SampleKeys.ps1, tested offline by
    build/Test-AssertSampleKeys.ps1), the README samples check (build/Assert-Markdown.ps1, tested offline by
    build/Test-AssertMarkdown.ps1), the API map check (build/Assert-ApiMap.ps1, tested offline by
    build/Test-AssertApiMap.ps1), the analyzer release check (build/Update-AnalyzerReleases.ps1 -Check, tested
    offline by build/Test-UpdateAnalyzerReleases.ps1) and the trimming proof (build/Invoke-TrimmingProof.ps1, tested
    offline by build/Test-InvokeTrimmingProof.ps1; the proof itself runs only without -Fast), then the Definition of
    Done, build/dod.ps1, whose Format stage runs the CSharpier check, then the package dependency check
    (build/Assert-PackageDependencies.ps1, tested offline by build/Test-AssertPackageDependencies.ps1; the check itself
    runs only without -Fast) (project-template ADR-0148, ADR-1007, ADR-1014, ADR-1028, ADR-1030).
.DESCRIPTION
    build/dod.ps1 is template-owned and has no stage for the samples, the trimming proof or the package dependencies,
    so this script runs those checks around it, as project-template ADR-0117 says. -Fast and -Filter are passed on to
    build/dod.ps1.
#>
[CmdletBinding()]
param([switch]$Fast, [string]$Filter)
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    dotnet tool restore
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
    # The READMEs and the site's pages take their samples by key from every C# file, so every marker has the one form
    # both tools read alike, a key is PascalCase and defined once, and only a site sample's key, in
    # tests/NCode.Registration.Site.Tests, starts with Site (ADR-1007). The check's rules are tested offline first, so a
    # rule broken in the check fails here instead of passing every key.
    ./build/Test-AssertSampleKeys.ps1
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
    ./build/Assert-SampleKeys.ps1
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
    # The READMEs' C# samples are copied from the tests (ADR-1007), and MarkdownSnippets must leave the site's pages
    # alone (ADR-1007): build/Assert-Markdown.ps1 fails on a README or page dotnet mdsnippets changes. Its rules are
    # tested offline first, so a rule broken in the check fails here instead of passing every README.
    ./build/Test-AssertMarkdown.ps1
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
    ./build/Assert-Markdown.ps1
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
    # The API map check's rules are tested offline first, so a rule broken in build/Assert-ApiMap.ps1 fails here
    # instead of passing every map.
    ./build/Test-AssertApiMap.ps1
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
    # The API map on /reference/api-map/ lists every line of the PublicAPI.Shipped.txt and PublicAPI.Unshipped.txt of
    # src/NCode.Registration and src/NCode.Registration.Testing once.
    ./build/Assert-ApiMap.ps1
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
    # The trimming proof's exits are tested offline first, with a fake publish and app, in the -Fast gate too, so an
    # exit broken in build/Invoke-TrimmingProof.ps1 fails here instead of passing every app.
    ./build/Test-InvokeTrimmingProof.ps1
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
    # The package dependency check's rules are tested offline first, in the -Fast gate too, so a rule broken in
    # build/Assert-PackageDependencies.ps1 fails here instead of passing every package (ADR-1028).
    ./build/Test-AssertPackageDependencies.ps1
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
    # Each analyzer rule a release tag shipped is listed under that release in AnalyzerReleases.Shipped.md, and
    # AnalyzerReleases.Unshipped.md lists no rule a tag shipped (ADR-1030). The check's rules are tested offline
    # first, in the -Fast gate too, so a rule broken in build/Update-AnalyzerReleases.ps1 fails here instead of
    # passing every release file.
    ./build/Test-UpdateAnalyzerReleases.ps1
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
    ./build/Update-AnalyzerReleases.ps1 -Check
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
    # The trimming proof publishes tests/NCode.Registration.TrimmedApp, which runs the README quick start's
    # registration, trimmed and self-contained, and runs it (ADR-1014). The full gate, which CI runs, runs it; -Fast
    # skips it, as build/dod.ps1 skips its pack there.
    if (-not $Fast) {
        ./build/Invoke-TrimmingProof.ps1
        if ($LASTEXITCODE) { exit $LASTEXITCODE }
    }
    # The package dependency check reads every package in artifacts/packages, so the folder starts empty and holds
    # only the packages this run's pack writes.
    if (-not $Fast -and (Test-Path -LiteralPath artifacts/packages)) {
        Remove-Item -LiteralPath artifacts/packages -Recurse -Force
    }
    $dod = @{}
    if ($Fast) { $dod.Fast = $true }
    if ($Filter) { $dod.Filter = $Filter }
    & (Join-Path $PSScriptRoot 'dod.ps1') @dod
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
    # Each package the pack wrote lists exactly the dependencies build/PackageDependencies.json gives it (ADR-1028).
    # -Fast packs nothing, so only the full gate, which CI runs, checks them.
    if (-not $Fast) {
        ./build/Assert-PackageDependencies.ps1
        if ($LASTEXITCODE) { exit $LASTEXITCODE }
    }
    exit 0
}
finally { Pop-Location }
