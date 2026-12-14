# Copyright © NCode Group
# SPDX-License-Identifier: Apache-2.0

#requires -version 7
<#
.SYNOPSIS
    Tests build/Invoke-TrimmingProof.ps1 with a fake publish and a fake app, offline.
.DESCRIPTION
    Each case runs the proof against an empty fixture folder, with a fake publish command that writes a stub app into
    the folder the proof gives it, or fails, and a fake run command that prints the stub app's file at the path the
    proof gives it, so a wrong name, such as one without .exe on Windows, fails, and exits with the case's code. An app
    that exits 0 passes; an app that exits 3 fails with exit code 1 and says so; and a publish that fails exits with
    its code and runs no app. Each case checks the exit code and every line the proof prints. Exits 1 on the first
    failed check. build/gate.ps1 runs it before the proof.
#>
$ErrorActionPreference = 'Stop'
$script = Join-Path $PSScriptRoot 'Invoke-TrimmingProof.ps1'
# The file dotnet publish writes for this machine's runtime identifier: the app's name, with .exe on Windows.
$appName = if ($IsWindows) { 'NCode.Registration.TrimmedApp.exe' } else { 'NCode.Registration.TrimmedApp' }
# A publish that writes the stub app into the folder the proof gives it as $Output, and succeeds.
$publishApp = "New-Item -ItemType Directory -Path `$Output -Force | Out-Null; `$app = Join-Path `$Output '$appName'; " +
    "Set-Content -LiteralPath `$app -Value 'the stub app'; `$global:LASTEXITCODE = 0"

# $Publish is the body of the publish command, given the output folder as $Output and run in the fixture's root;
# $AppExit is the stub app's exit code; $ExitCode is the proof's exit code and $Lines every line it prints.
function Invoke-Case {
    param([string]$Case, [string]$Publish, [int]$AppExit, [int]$ExitCode, [string[]]$Lines = @())
    $temp = [IO.Path]::GetTempPath()
    $id = [guid]::NewGuid().ToString('N')
    $root = Join-Path $temp "trimming-proof-test-$id"
    New-Item -ItemType Directory -Path $root | Out-Null
    try {
        $run = "Get-Content -LiteralPath `$App; `$global:LASTEXITCODE = $AppExit"
        $command = "& '$script' -Root '$root' -Publish { param(`$Output) $Publish } -Run { param(`$App) $run }; " +
            "exit `$LASTEXITCODE"
        # A child pwsh, as build/Test-AssertMarkdown.ps1 runs its check: the proof's exit, a throw and its preferences
        # stay out of this session. pwsh -Command exits 1 for a script that exits with any code but 0, so the command
        # exits with the proof's code itself.
        $printed = @(pwsh -NoProfile -NonInteractive -Command $command 2>&1 | ForEach-Object { "$_" })

        $code = $LASTEXITCODE
        if ($code -ne $ExitCode) { throw "exited $code instead of $ExitCode. Printed:`n$($printed -join "`n")" }
        if (($printed -join "`n") -cne ($Lines -join "`n")) { throw "printed:`n$($printed -join "`n")" }
    }
    catch { Write-Host "FAILED: $Case`n$_"; exit 1 }
    finally { Remove-Item -LiteralPath $root -Recurse -Force }
    Write-Host "ok: $Case"
}

Invoke-Case 'an app that exits 0' -Publish $publishApp -AppExit 0 -ExitCode 0 `
    -Lines 'the stub app', 'Trimming proof: PASSED'
Invoke-Case 'an app that exits 3' -Publish $publishApp -AppExit 3 -ExitCode 1 `
    -Lines 'the stub app', 'The trimmed app exited with 3.'
Invoke-Case 'a failed publish' -Publish "'error: the publish failed'; `$global:LASTEXITCODE = 4" `
    -AppExit 0 -ExitCode 4 -Lines 'error: the publish failed'
# Every case passed. The last one left the proof's exit code, 4, in $LASTEXITCODE, which a caller may read.
exit 0
