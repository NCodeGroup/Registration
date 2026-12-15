# Copyright © NCode Group
# SPDX-License-Identifier: Apache-2.0

#requires -version 7
<#
.SYNOPSIS
    Tests build/Update-AnalyzerReleases.ps1 against fixture repositories, offline.
.DESCRIPTION
    Each case commits one or more states of version.json and the analyzer's two release files to a fixture repository,
    tagging a state or starting a branch for it where the case says, runs the script in a child pwsh and checks its
    exit code, every line it prints and, where the case gives them, both files as it leaves them. Covers -Release
    moving every entry, only a tag's entries, the New and Changed tables together, and nothing, and refusing a version
    that isn't newer or isn't a version, one that holds a digit that isn't ASCII included, a version a run already
    moved entries into, and a shipped list with a heading that isn't a version; and -Check passing on entries a tag
    lists as unshipped or as shipped under its heading, Notes that differ included, on the heading of an untagged
    release, past a tag that isn't a version and past a tag HEAD doesn't contain, and failing on an unshipped entry a
    tag shipped, an entry under a release whose tag didn't ship it, an untagged heading that isn't version.json's
    version, headings out of order, a heading that isn't a version, a table of another name, a missing shipped list, a
    version.json that isn't JSON and a root that isn't a git repository. A case runs with GIT_DIR and the other variables
    that point Git at one repository cleared, and its search for a repository stopped at the temp folder, so a fixture
    never reaches the repository that runs the gate. Exits 1 on the first failed check. build/gate.ps1 runs it before the
    check.
#>
$ErrorActionPreference = 'Stop'
$script = Join-Path $PSScriptRoot 'Update-AnalyzerReleases.ps1'
$utf8 = [Text.UTF8Encoding]::new($false)
$shippedPath = 'src/NCode.Registration.Analyzers/AnalyzerReleases.Shipped.md'
$unshippedPath = 'src/NCode.Registration.Analyzers/AnalyzerReleases.Unshipped.md'
$shippedTop = @('; Shipped analyzer releases', '; https://example.com/help')
$unshippedTop = @('; Unshipped analyzer release', '; https://example.com/help')
$newRules = @('', '### New Rules', '', 'Rule ID | Category | Severity | Notes', '--------|----------|----------|------')
$changedRules = @('', '### Changed Rules', '', 'Rule ID | New Category | New Severity | Old Category | Old Severity | Notes', '--------|--------------|--------------|--------------|--------------|------')
$one = 'NCR0001 | Usage | Warning | OneAnalyzer'
$two = 'NCR0002 | Usage | Warning | TwoAnalyzer'
$three = 'NCR0003 | Usage | Warning | ThreeAnalyzer'
$oneChanged = 'NCR0001 | Usage | Error | Usage | Warning | OneAnalyzer'
$oneRenamed = 'NCR0001 | Usage | Warning | FirstAnalyzer'
$tempFolder = [IO.Path]::GetTempPath().TrimEnd([IO.Path]::DirectorySeparatorChar, [IO.Path]::AltDirectorySeparatorChar)

# The variables that point Git at one repository whatever folder it runs in, as a hook sets them, and the one that stops
# its search for a repository at a folder: set for a case, they take its commands to the repository that runs the gate,
# or, where the temp folder lies inside a repository, find that one from a fixture folder that holds none.
$gitVariables = @('GIT_DIR', 'GIT_WORK_TREE', 'GIT_INDEX_FILE', 'GIT_COMMON_DIR', 'GIT_OBJECT_DIRECTORY', 'GIT_ALTERNATE_OBJECT_DIRECTORIES', 'GIT_NAMESPACE', 'GIT_PREFIX', 'GIT_CEILING_DIRECTORIES')

# The values of those variables, to put back.
function Get-GitEnvironment {
    $values = @{}
    foreach ($name in $gitVariables) { $values[$name] = [Environment]::GetEnvironmentVariable($name) }
    $values
}

# Sets each of those variables to its value in the table, and clears the others.
function Set-GitEnvironment([hashtable]$Values) {
    foreach ($name in $gitVariables) {
        if ($null -eq $Values[$name]) { Remove-Item -LiteralPath "Env:$name" -ErrorAction SilentlyContinue }
        else { Set-Item -LiteralPath "Env:$name" -Value $Values[$name] }
    }
}

# A file's text: its lines, each ended by a line feed.
function Join-Line([string[]]$Lines) { ($Lines -join "`n") + "`n" }

# A '## Release' section of AnalyzerReleases.Shipped.md that holds the rows as new rules.
function Release([string]$Version, [string[]]$Rows) { @('', "## Release $Version") + $newRules + $Rows }

# One committed state of the fixture: version.json's text, which gives the version, the two files' text, the tag it
# gets, if any, and the branch it starts, if any. A case sets Json to write another version.json, sets a text to $null
# to leave its file out, or sets Branch to commit the state on a new branch with no parent, which holds no earlier
# commit or tag.
function State([string]$Version, [string[]]$Shipped, [string[]]$Unshipped, [string]$Tag) {
    $json = "{ `"version`": `"$Version`" }`n"
    $shippedText = Join-Line $Shipped
    $unshippedText = Join-Line $Unshipped
    [pscustomobject]@{ Json = $json; Shipped = $shippedText; Unshipped = $unshippedText; Tag = $Tag; Branch = '' }
}

# Writes the states to a fixture repository, or with -NoRepository to a folder with no repository, runs the script
# there and checks its exit code, what it prints and, where the case gives them, the two files as it leaves them.
function Invoke-Case {
    param(
        [string]$Name,
        [object[]]$States,
        [string[]]$Arguments = @('-Check'),
        [int]$Code = 0,
        [string[]]$Printed = @(),
        [string]$Shipped,
        [string]$Unshipped,
        [switch]$NoRepository
    )
    $root = Join-Path $tempFolder "analyzer-releases-test-$([guid]::NewGuid().ToString('N'))"
    $versionFile = Join-Path $root 'version.json'
    $shippedFile = Join-Path $root $shippedPath
    $unshippedFile = Join-Path $root $unshippedPath
    New-Item -ItemType Directory -Path (Join-Path $root 'src/NCode.Registration.Analyzers') -Force | Out-Null
    $savedGit = Get-GitEnvironment
    Set-GitEnvironment @{ GIT_CEILING_DIRECTORIES = $tempFolder }
    try {
        if (-not $NoRepository) {
            git init -q $root
            if ($LASTEXITCODE) { throw 'git init failed' }
            # The fixture's files keep their line feeds, whatever the machine's Git settings.
            git -C $root config core.autocrlf false
            if ($LASTEXITCODE) { throw 'git config failed' }
        }
        foreach ($state in $States) {
            if ($state.Branch) {
                git -C $root checkout -q --orphan $state.Branch
                if ($LASTEXITCODE) { throw "git checkout --orphan $($state.Branch) failed" }
            }
            if ($null -ne $state.Json) { [IO.File]::WriteAllText($versionFile, $state.Json, $utf8) }
            if ($null -ne $state.Shipped) { [IO.File]::WriteAllText($shippedFile, $state.Shipped, $utf8) }
            if ($null -ne $state.Unshipped) { [IO.File]::WriteAllText($unshippedFile, $state.Unshipped, $utf8) }
            if ($NoRepository) { continue }
            git -C $root add --all
            if ($LASTEXITCODE) { throw 'git add failed' }
            git -C $root -c user.name=Fixture -c user.email=fixture@example.com -c commit.gpgsign=false commit -q -m Fixture
            if ($LASTEXITCODE) { throw 'git commit failed' }
            if ($state.Tag) {
                git -C $root -c tag.gpgsign=false tag $state.Tag
                if ($LASTEXITCODE) { throw "git tag $($state.Tag) failed" }
            }
        }

        # A child pwsh, as build/Test-AssertSampleKeys.ps1 runs its check: the script's exit stays out of this session.
        $output = @(pwsh -NoProfile -NonInteractive -File $script -Root $root @Arguments 2>&1 | ForEach-Object { "$_" })

        if ($LASTEXITCODE -ne $Code) { throw "exited $LASTEXITCODE instead of $Code, printing:`n$($output -join "`n")" }
        if (($output -join "`n") -cne ($Printed -join "`n")) { throw "printed:`n$($output -join "`n")" }
        if ($PSBoundParameters.ContainsKey('Shipped')) {
            $text = [IO.File]::ReadAllText($shippedFile)
            if ($text -cne $Shipped) { throw "left $shippedPath as:`n$text" }
        }
        if ($PSBoundParameters.ContainsKey('Unshipped')) {
            $text = [IO.File]::ReadAllText($unshippedFile)
            if ($text -cne $Unshipped) { throw "left $unshippedPath as:`n$text" }
        }
    }
    catch { Write-Host "FAILED: $Name`n$_"; exit 1 }
    finally { Set-GitEnvironment $savedGit; Remove-Item -LiteralPath $root -Recurse -Force }
    Write-Host "ok: $Name"
}

$failed = 'Analyzer releases: FAILED.'

Invoke-Case 'release moves every unshipped entry' `
    -States (State '1.0.0' $shippedTop ($unshippedTop + $newRules + $one + $two)) `
    -Arguments '-Release', '1.0.0' -Printed "Moved 2 entries into ## Release 1.0.0 of $shippedPath." `
    -Shipped (Join-Line ($shippedTop + (Release '1.0.0' $one, $two))) -Unshipped (Join-Line $unshippedTop)
# The tag v1.0.0 listed only NCR0001, and NCR0002 came after it.
Invoke-Case 'release of a tag moves only its entries' `
    -States (State '1.0.0' $shippedTop ($unshippedTop + $newRules + $one) 'v1.0.0'), (State '1.1.0' $shippedTop ($unshippedTop + $newRules + $one + $two)) `
    -Arguments '-Release', '1.0.0' -Printed "Moved 1 entry into ## Release 1.0.0 of $shippedPath." `
    -Shipped (Join-Line ($shippedTop + (Release '1.0.0' $one))) -Unshipped (Join-Line ($unshippedTop + $newRules + $two))
Invoke-Case 'release moves each table' `
    -States (State '1.1.0' ($shippedTop + (Release '1.0.0' $one)) ($unshippedTop + $changedRules + $oneChanged + $newRules + $two)) `
    -Arguments '-Release', '1.1.0' -Printed "Moved 2 entries into ## Release 1.1.0 of $shippedPath." `
    -Shipped (Join-Line ($shippedTop + (Release '1.0.0' $one) + (Release '1.1.0' $two) + $changedRules + $oneChanged)) -Unshipped (Join-Line $unshippedTop)
Invoke-Case 'release with no entry to move' `
    -States (State '1.0.0' $shippedTop $unshippedTop) `
    -Arguments '-Release', '1.0.0' -Printed 'No entry to move into ## Release 1.0.0.' `
    -Shipped (Join-Line $shippedTop) -Unshipped (Join-Line $unshippedTop)
Invoke-Case 'release not newer than a listed one' `
    -States (State '1.1.0' ($shippedTop + (Release '1.1.0' $one)) ($unshippedTop + $newRules + $two)) `
    -Arguments '-Release', '1.0.0' -Code 1 -Printed "$failed $shippedPath already lists ## Release 1.1.0, which isn't older than 1.0.0." `
    -Shipped (Join-Line ($shippedTop + (Release '1.1.0' $one))) -Unshipped (Join-Line ($unshippedTop + $newRules + $two))
Invoke-Case 'release that is not a version' `
    -States (State '1.0.0' $shippedTop ($unshippedTop + $newRules + $one)) `
    -Arguments '-Release', 'v1.0.0' -Code 1 -Printed "$failed 'v1.0.0' isn't a version such as 1.2.3." `
    -Unshipped (Join-Line ($unshippedTop + $newRules + $one))
Invoke-Case 'release with a heading that is not a version' `
    -States (State '1.0.0' ($shippedTop + (Release 'next' $one)) ($unshippedTop + $newRules + $two)) `
    -Arguments '-Release', '1.0.0' -Code 1 -Printed "$failed $shippedPath already lists ## Release next, which isn't older than 1.0.0." `
    -Shipped (Join-Line ($shippedTop + (Release 'next' $one))) -Unshipped (Join-Line ($unshippedTop + $newRules + $two))
# U+0662, ARABIC-INDIC DIGIT TWO, which .NET's \d matches and [0-9] doesn't, and the digit as a child pwsh prints it.
$arabicTwo = [char]0x0662
$printedTwo = @(pwsh -NoProfile -NonInteractive -Command '[char]0x0662') -join ''
Invoke-Case 'release with a digit that is not ASCII' `
    -States (State '1.0.0' $shippedTop ($unshippedTop + $newRules + $one)) `
    -Arguments '-Release', "1.$arabicTwo.0" -Code 1 -Printed "$failed '1.$printedTwo.0' isn't a version such as 1.2.3." `
    -Shipped (Join-Line $shippedTop) -Unshipped (Join-Line ($unshippedTop + $newRules + $one))
# The two files as the first case's run leaves them: a second run for 1.0.0 finds the section it wrote.
$firstRunList = Release '1.0.0' $one, $two
$firstRun = State '1.0.0' ($shippedTop + $firstRunList) $unshippedTop
Invoke-Case 'release run again for a version it listed' `
    -States $firstRun -Arguments '-Release', '1.0.0' -Code 1 `
    -Printed "$failed $shippedPath already lists ## Release 1.0.0, which isn't older than 1.0.0." `
    -Shipped $firstRun.Shipped -Unshipped $firstRun.Unshipped

# The tag v1.0.0 lists NCR0001 as unshipped, and the release change of 1.1.0, not tagged yet, moved NCR0002.
Invoke-Case 'check passes on entries an unshipped list tagged' `
    -States (State '1.0.0' $shippedTop ($unshippedTop + $newRules + $one) 'v1.0.0'), (State '1.1.0' ($shippedTop + (Release '1.0.0' $one) + (Release '1.1.0' $two)) $unshippedTop)
Invoke-Case 'check passes on entries a shipped list tagged' `
    -States (State '1.0.0' ($shippedTop + (Release '1.0.0' $one)) $unshippedTop 'v1.0.0'), (State '1.0.0' ($shippedTop + (Release '1.0.0' $one)) ($unshippedTop + $newRules + $two))
# A tag that isn't major.minor.patch, such as a pre-release's, is no release the check compares.
Invoke-Case 'check ignores a tag that is not a version' `
    -States (State '1.0.0' $shippedTop ($unshippedTop + $newRules + $one) 'v1.0.0-beta')
# The tag v1.0.0 lists NCR0001 as unshipped, and the change that moved it under ## Release 1.0.0 gave it other Notes:
# two entries are the same whatever their Notes.
$oneTagged = State '1.0.0' $shippedTop ($unshippedTop + $newRules + $one) 'v1.0.0'
$renamedList = Release '1.0.0' $oneRenamed
$renamed = State '1.1.0' ($shippedTop + $renamedList) $unshippedTop
Invoke-Case 'check passes on an entry whose Notes changed' -States $oneTagged, $renamed
# HEAD's branch starts apart from the tag v1.0.0, so the tag's unshipped list says nothing about HEAD's.
$apart = State '1.1.0' $shippedTop ($unshippedTop + $newRules + $one)
$apart.Branch = 'apart'
Invoke-Case 'check ignores a tag HEAD does not contain' -States $oneTagged, $apart
Invoke-Case 'unshipped entry a tag shipped' `
    -States (State '1.0.0' $shippedTop ($unshippedTop + $newRules + $one + $two) 'v1.0.0'), (State '1.1.0' $shippedTop ($unshippedTop + $newRules + $one + $two + $three)) `
    -Code 1 -Printed $failed, "$unshippedPath lists NCR0001, which v1.0.0 shipped: run ./build/Update-AnalyzerReleases.ps1 -Release 1.0.0.", `
    "$unshippedPath lists NCR0002, which v1.0.0 shipped: run ./build/Update-AnalyzerReleases.ps1 -Release 1.0.0."
# Another plan released 1.1.0 with NCR0002 first, and this one moved NCR0003 under 1.1.0 before it took 1.2.0.
Invoke-Case 'entry under a release whose tag did not ship it' `
    -States (State '1.0.0' ($shippedTop + (Release '1.0.0' $one)) $unshippedTop 'v1.0.0'), `
    (State '1.1.0' ($shippedTop + (Release '1.0.0' $one) + (Release '1.1.0' $two)) $unshippedTop 'v1.1.0'), `
    (State '1.2.0' ($shippedTop + (Release '1.0.0' $one) + (Release '1.1.0' $two, $three)) $unshippedTop) `
    -Code 1 -Printed $failed, "$shippedPath lists NCR0003 under ## Release 1.1.0, which tag v1.1.0 didn't ship: list it under ## Release 1.2.0, the version version.json gives."
Invoke-Case 'untagged release that is not version.json''s' `
    -States (State '1.1.0' ($shippedTop + (Release '1.0.0' $one)) $unshippedTop) `
    -Code 1 -Printed $failed, "$shippedPath has ## Release 1.0.0, which has no tag v1.0.0 and isn't the version version.json gives, 1.1.0: name the release this change makes, or fetch the tags with git fetch --tags."
Invoke-Case 'releases out of order' `
    -States (State '1.1.0' ($shippedTop + (Release '1.1.0' $two) + (Release '1.0.0' $one)) $unshippedTop) `
    -Code 1 -Printed $failed, "$shippedPath lists ## Release 1.0.0 after ## Release 1.1.0: list each release once, after the older ones.", `
    "$shippedPath has ## Release 1.0.0, which has no tag v1.0.0 and isn't the version version.json gives, 1.1.0: name the release this change makes, or fetch the tags with git fetch --tags."
Invoke-Case 'release heading that is not a version' `
    -States (State '1.0.0' ($shippedTop + (Release 'next' $one)) $unshippedTop) `
    -Code 1 -Printed $failed, "$shippedPath has ## Release next, which isn't a version such as 1.2.3."
Invoke-Case 'table of another name' `
    -States (State '1.0.0' $shippedTop ($unshippedTop + '' + '### Other Rules' + '' + 'Rule ID | Notes' + '--------|------' + 'NCR0001 | OneAnalyzer')) `
    -Code 1 -Printed "$failed $unshippedPath has the table ### Other Rules, which isn't New Rules, Removed Rules or Changed Rules."
$noShipped = State '1.0.0' $shippedTop $unshippedTop
$noShipped.Shipped = $null
Invoke-Case 'check with no shipped list' -States $noShipped -Code 1 -Printed "$failed $shippedPath is missing."
$notJson = State '1.0.0' $shippedTop $unshippedTop
$notJson.Json = "not json`n"
Invoke-Case 'check with a version.json that is not JSON' -States $notJson -Code 1 `
    -Printed "$failed version.json isn't valid JSON."
# Git's error outside a repository, as this machine's git words it for a folder in the temp folder, where the case's
# folder is too; the script stops at its first git call, which reads the tags because the unshipped list has an entry.
$nowhereName = 'analyzer-releases-test-' + [guid]::NewGuid().ToString('N')
$nowhere = Join-Path $tempFolder $nowhereName
New-Item -ItemType Directory -Path $nowhere | Out-Null
$savedGit = Get-GitEnvironment
Set-GitEnvironment @{ GIT_CEILING_DIRECTORIES = $tempFolder }
$notRepository = @(git -C $nowhere tag --list --merged HEAD 2>&1 | ForEach-Object { "$_" })
Set-GitEnvironment $savedGit
Remove-Item -LiteralPath $nowhere -Recurse -Force
$outside = State '1.0.0' $shippedTop ($unshippedTop + $newRules + $one)
Invoke-Case 'check outside a git repository' -States $outside -NoRepository -Code 1 `
    -Printed ($notRepository + "$failed git tag --list --merged HEAD failed with exit code 128.")
# Every case passed. A case's child pwsh leaves its exit code, 1 where the case expects a failure, in $LASTEXITCODE,
# which build/gate.ps1 reads after it runs this script in its own session: exit 0 resets $LASTEXITCODE to 0.
exit 0
