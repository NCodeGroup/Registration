# Copyright © NCode Group
# SPDX-License-Identifier: Apache-2.0

#requires -version 7
<#
.SYNOPSIS
    Tests build/Assert-Markdown.ps1 against fixture repositories, offline, and the module that isolates them.
.DESCRIPTION
    Each case builds a git repository with a README and a site page, runs the check with a fake samples command in
    place of dotnet mdsnippets, and checks its exit code and output: an unchanged tree passes; a changed README, a
    changed README under a name git quotes, a rewritten site page and a failing samples command fail; and a folder that
    is not a repository, or a tree with no README.md, fails instead of reading as "nothing changed". A case runs with
    GIT_DIR and the other variables that point Git at one repository cleared, and its search for a repository stopped at
    the temp folder, as build/GitIsolation.psm1 sets them, so a fixture never reaches the repository that runs the gate.
    The last case tests that module itself, as a git hook runs the gate: with those variables pointed at a decoy
    repository and the temp folder inside it, Enter-GitIsolation must clear them and stop the search at the temp
    folder, a fixture's git init, git add and git commit must leave the decoy as it was, and Exit-GitIsolation must put
    back each value, an unset one included. Exits 1 on the first failed check. build/gate.ps1 runs it before the check.
#>
$ErrorActionPreference = 'Stop'
$script = Join-Path $PSScriptRoot 'Assert-Markdown.ps1'
$utf8 = [Text.UTF8Encoding]::new($false)
Import-Module (Join-Path $PSScriptRoot 'GitIsolation.psm1') -Force
# A name with a byte above 0x7F, which git quotes unless it is asked not to.
$quoted = 'docs/Straße.md'

# $Fake is the body of the samples command, run in the fixture's root; $Expect is the exit code; $Says is text the
# output must hold. With -NoRepository the fixture is a plain folder.
function Invoke-Case {
    param([string]$Case, [string]$Fake, [int]$Expect, [string]$Says = '', [switch]$NoRepository, [switch]$NoReadme)
    $root = Join-Path ([IO.Path]::GetTempPath()) "markdown-test-$([guid]::NewGuid().ToString('N'))"
    New-Item -ItemType Directory -Path $root | Out-Null
    $savedGit = Enter-GitIsolation
    try {
        if (-not $NoRepository) {
            git init -q $root
            if ($LASTEXITCODE) { throw 'git init failed' }
        }
        $paths = if ($NoReadme) { 'docs/site/index.mdx', $quoted } else { 'README.md', 'docs/site/index.mdx', $quoted }
        foreach ($path in $paths) {
            $file = Join-Path $root $path
            New-Item -ItemType Directory -Path (Split-Path -Parent $file) -Force | Out-Null
            [IO.File]::WriteAllText($file, "# $path`n", $utf8)
        }
        $command = "& '$script' -Root '$root' -Snippets { $Fake }"
        $output = @(pwsh -NoProfile -NonInteractive -Command $command 2>&1 | ForEach-Object { "$_" })
        $code = $LASTEXITCODE
        if ($code -ne $Expect) { "FAILED: $Case exited $code instead of $Expect. Output: $($output -join ' | ')"; exit 1 }
        if ($Says -and -not (($output -join "`n").Contains($Says))) { "FAILED: $Case did not print '$Says'. Output: $($output -join ' | ')"; exit 1 }
        "ok: $Case"
    }
    finally { Exit-GitIsolation $savedGit; Remove-Item -LiteralPath $root -Recurse -Force }
}

Invoke-Case 'an unchanged tree' -Fake '$global:LASTEXITCODE = 0' -Expect 0
Invoke-Case 'a changed README' -Fake "Add-Content -LiteralPath README.md -Value 'sample'; `$global:LASTEXITCODE = 0" -Expect 1 -Says 'README samples: FAILED. dotnet mdsnippets updated README.md'
Invoke-Case 'a changed README under a name git quotes' -Fake "Add-Content -LiteralPath '$quoted' -Value 'sample'; `$global:LASTEXITCODE = 0" -Expect 1 -Says "updated $quoted"
Invoke-Case 'a rewritten site page' -Fake "Add-Content -LiteralPath docs/site/index.mdx -Value '<!-- snippet -->'; `$global:LASTEXITCODE = 0" -Expect 1 -Says 'Site pages: FAILED. dotnet mdsnippets rewrote docs/site/index.mdx'
Invoke-Case 'a failing samples command' -Fake '$global:LASTEXITCODE = 3' -Expect 1 -Says 'could not merge the samples'
Invoke-Case 'a folder that is not a repository' -Fake '$global:LASTEXITCODE = 0' -Expect 1 -Says 'git ls-files failed' -NoRepository
Invoke-Case 'a tree with no README' -Fake '$global:LASTEXITCODE = 0' -Expect 1 -Says 'README samples: FAILED. git lists no README.md' -NoReadme

# build/GitIsolation.psm1 itself, as a git hook or git rebase --exec runs the gate: the variables that point Git at one
# repository point at a decoy repository, and the temp folder lies inside it. Each of them but GIT_CEILING_DIRECTORIES
# holds a value, so a name the module misspells stays set, and GIT_CEILING_DIRECTORIES is unset, so Exit-GitIsolation
# must clear the value Enter-GitIsolation gave it. The case clears, sets and puts back every variable it touches by
# hand, so a broken module fails it without reaching the repository that runs the gate or leaving a variable set.
$isolationCase = 'Git isolation with GIT_DIR set and the temp folder inside a repository'
$gitNames = @('GIT_DIR', 'GIT_WORK_TREE', 'GIT_INDEX_FILE', 'GIT_COMMON_DIR', 'GIT_OBJECT_DIRECTORY', 'GIT_ALTERNATE_OBJECT_DIRECTORIES', 'GIT_NAMESPACE', 'GIT_PREFIX')
$tempNames = @('TMP', 'TEMP', 'TMPDIR')
$caseNames = $gitNames + 'GIT_CEILING_DIRECTORIES' + $tempNames
$prior = @{}
foreach ($name in $caseNames) { $prior[$name] = [Environment]::GetEnvironmentVariable($name) }
$decoy = Join-Path ([IO.Path]::GetTempPath()) "markdown-test-decoy-$([guid]::NewGuid().ToString('N'))"
try {
    foreach ($name in $gitNames + 'GIT_CEILING_DIRECTORIES') { Remove-Item -LiteralPath "Env:$name" -ErrorAction SilentlyContinue }
    git init -q $decoy
    if ($LASTEXITCODE) { throw 'git init of the decoy failed' }
    git -C $decoy -c user.name=Decoy -c user.email=decoy@example.com -c commit.gpgsign=false commit -q --allow-empty -m Decoy
    if ($LASTEXITCODE) { throw 'git commit in the decoy failed' }
    $decoyHead = git -C $decoy rev-parse HEAD
    $decoyGit = Join-Path $decoy '.git'
    $temp = Join-Path $decoy 'tmp'
    $plain = Join-Path $temp 'plain'
    $fixture = Join-Path $temp 'fixture'
    New-Item -ItemType Directory -Path $plain | Out-Null
    Add-Content -LiteralPath (Join-Path $decoyGit 'info/exclude') -Value 'tmp/'
    # The values a hook gives the variables, each pointing at the decoy.
    $hook = @{
        GIT_DIR = $decoyGit
        GIT_WORK_TREE = $decoy
        GIT_INDEX_FILE = Join-Path $decoyGit 'index'
        GIT_COMMON_DIR = $decoyGit
        GIT_OBJECT_DIRECTORY = Join-Path $decoyGit 'objects'
        GIT_ALTERNATE_OBJECT_DIRECTORIES = Join-Path $decoyGit 'objects'
        GIT_NAMESPACE = 'decoy'
        GIT_PREFIX = 'tmp/'
    }
    foreach ($name in $gitNames) { Set-Item -LiteralPath "Env:$name" -Value $hook[$name] }
    foreach ($name in $tempNames) { Set-Item -LiteralPath "Env:$name" -Value $temp }
    $savedGit = Enter-GitIsolation
    try {
        $left = @($gitNames | Where-Object { $null -ne [Environment]::GetEnvironmentVariable($_) })
        if ($left) { throw "Enter-GitIsolation left $($left -join ', ') set" }
        $ceiling = $env:GIT_CEILING_DIRECTORIES
        if ($ceiling -cne $temp) { throw "Enter-GitIsolation set GIT_CEILING_DIRECTORIES to '$ceiling', not '$temp'" }
        # Git's search for a repository from a folder that holds none stops at the temp folder, short of the decoy.
        $found = @(git -C $plain rev-parse --absolute-git-dir 2>&1)
        if (-not $LASTEXITCODE) { throw "git found the repository $found from $plain" }
        git init -q $fixture
        if ($LASTEXITCODE) { throw 'git init of the fixture failed' }
        [IO.File]::WriteAllText((Join-Path $fixture 'README.md'), "# Fixture`n", $utf8)
        git -C $fixture add -- README.md
        if ($LASTEXITCODE) { throw 'git add in the fixture failed' }
        git -C $fixture -c user.name=Fixture -c user.email=fixture@example.com -c commit.gpgsign=false commit -q -m Fixture
        if ($LASTEXITCODE) { throw 'git commit in the fixture failed' }
        $subject = git -C $fixture log -1 --format=%s
        if ($subject -cne 'Fixture') { throw "the fixture's last commit is '$subject', not Fixture" }
        $head = git -C $decoy rev-parse HEAD
        $status = @(git -C $decoy status --porcelain)
        $bare = git -C $decoy config --get core.bare
        if ($head -cne $decoyHead -or $status -or $bare -cne 'false') {
            throw "the decoy changed: HEAD $head, status '$($status -join ' | ')', core.bare $bare"
        }
    }
    finally { Exit-GitIsolation $savedGit }
    $changed = @($gitNames | Where-Object { [Environment]::GetEnvironmentVariable($_) -cne $hook[$_] })
    if ($null -ne $env:GIT_CEILING_DIRECTORIES) { $changed += 'GIT_CEILING_DIRECTORIES' }
    if ($changed) { throw "Exit-GitIsolation did not put back $($changed -join ', ')" }
    "ok: $isolationCase"
}
catch { "FAILED: ${isolationCase}: $_"; exit 1 }
finally {
    foreach ($name in $caseNames) {
        if ($null -eq $prior[$name]) { Remove-Item -LiteralPath "Env:$name" -ErrorAction SilentlyContinue }
        else { Set-Item -LiteralPath "Env:$name" -Value $prior[$name] }
    }
    if (Test-Path -LiteralPath $decoy) { Remove-Item -LiteralPath $decoy -Recurse -Force }
}
# Every case passed.
exit 0
