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
    analyzer checks the package's code at every build instead. The published app goes to artifacts/trimmed-app.
#>
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    $output = Join-Path (Get-Location) 'artifacts/trimmed-app'
    dotnet publish tests/NCode.Registration.TrimmedApp/NCode.Registration.TrimmedApp.csproj --configuration Release --use-current-runtime --self-contained --output $output --nologo
    if ($LASTEXITCODE) { exit $LASTEXITCODE }
    $app = Join-Path $output 'NCode.Registration.TrimmedApp'
    if ($IsWindows) { $app += '.exe' }
    & $app
    if ($LASTEXITCODE) {
        "The trimmed app exited with $LASTEXITCODE."
        exit 1
    }
    'Trimming proof: PASSED'
    exit 0
}
finally { Pop-Location }
