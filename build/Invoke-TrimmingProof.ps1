# Copyright © NCode Group
# SPDX-License-Identifier: Apache-2.0

#requires -version 7
<#
.SYNOPSIS
    The trimming proof (ADR-1014 decision 4): publishes tests/NCode.Registration.TrimmedApp, which runs the README
    quick start's registration, trimmed and self-contained for the runtime identifier of this machine, runs it, and
    fails unless it exits 0.
.DESCRIPTION
    The app doesn't publish with native AOT, which needs a platform C/C++ toolchain on every machine: the AOT
    analyzer checks the package's code at every build instead. The published app goes to artifacts/trimmed-app. A
    failed publish exits with the publish's exit code, and an app that exits with any other code than 0 prints that
    code and exits 1. build/gate.ps1 runs it, after build/Test-InvokeTrimmingProof.ps1, which tests it offline.
.PARAMETER Root
    The repository root; build/Test-InvokeTrimmingProof.ps1 points it at an empty fixture folder.
.PARAMETER Publish
    The command that publishes the app into the folder it is given, run in -Root; the default runs dotnet publish. The
    offline test passes a fake.
.PARAMETER Run
    The command that runs the published app at the path it is given; the default runs it. The offline test passes a
    fake, since a stub app can't run as a Windows executable.
#>
[CmdletBinding()]
param(
    [string]$Root = (Split-Path -Parent $PSScriptRoot),
    [scriptblock]$Publish = {
        param([string]$Output)
        dotnet publish tests/NCode.Registration.TrimmedApp/NCode.Registration.TrimmedApp.csproj --configuration Release --use-current-runtime --self-contained --output $Output --nologo
    },
    [scriptblock]$Run = {
        param([string]$App)
        & $App
    }
)
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $Root
try {
    $location = Get-Location
    $output = Join-Path $location 'artifacts/trimmed-app'
    # A fake command may set no exit code, and one left from an earlier command would read as its failure.
    $global:LASTEXITCODE = 0
    & $Publish $output
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
    $app = Join-Path $output 'NCode.Registration.TrimmedApp'
    if ($IsWindows) { $app += '.exe' }
    $global:LASTEXITCODE = 0
    & $Run $app
    if ($LASTEXITCODE) {
        "The trimmed app exited with $LASTEXITCODE."
        exit 1
    }
    'Trimming proof: PASSED'
    exit 0
}
finally { Pop-Location }
