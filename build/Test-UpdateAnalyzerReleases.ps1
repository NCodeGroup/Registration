# Copyright © NCode Group
# SPDX-License-Identifier: Apache-2.0

#requires -version 7
<#
.SYNOPSIS
    Tests build/Update-AnalyzerReleases.ps1 against fixture repositories, offline.
.DESCRIPTION
    Each case commits one or more states of version.json and the analyzer's two release files to a fixture repository,
    tagging a state where the case says, runs the script in a child pwsh and checks its exit code, every line it
    prints and, where the case gives them, both files as it leaves them. Covers -Release moving every entry, only a
    tag's entries, the New and Changed tables together, and nothing, and refusing a version that isn't newer or isn't a
    version, one that holds a digit that isn't ASCII included, and a shipped list with a heading that isn't a version;
    and -Check passing on entries a tag lists as unshipped or as shipped under its heading, on the heading of an
    untagged release and past a tag that isn't a version, and failing on an unshipped entry a tag shipped, an entry
    under a release whose tag didn't ship it, an untagged heading that isn't version.json's version, headings out of
    order, a heading that isn't a version and a table of another name. Exits 1 on the first failed check.
    build/gate.ps1 runs it before the check.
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

# A file's text: its lines, each ended by a line feed.
function Join-Line([string[]]$Lines) { ($Lines -join "`n") + "`n" }

# A '## Release' section of AnalyzerReleases.Shipped.md that holds the rows as new rules.
function Release([string]$Version, [string[]]$Rows) { @('', "## Release $Version") + $newRules + $Rows }

# One committed state of the fixture: the version version.json gives, the two files' text, and the tag it gets, if any.
function State([string]$Version, [string[]]$Shipped, [string[]]$Unshipped, [string]$Tag) {
    [pscustomobject]@{ Version = $Version; Shipped = (Join-Line $Shipped); Unshipped = (Join-Line $Unshipped); Tag = $Tag }
}

function Invoke-Case {
    param(
        [string]$Name,
        [object[]]$States,
        [string[]]$Arguments = @('-Check'),
        [int]$Code = 0,
        [string[]]$Printed = @(),
        [string]$Shipped,
        [string]$Unshipped
    )
    $root = Join-Path ([IO.Path]::GetTempPath()) "analyzer-releases-test-$([guid]::NewGuid().ToString('N'))"
    New-Item -ItemType Directory -Path (Join-Path $root 'src/NCode.Registration.Analyzers') -Force | Out-Null
    try {
        git init -q $root
        if ($LASTEXITCODE) { throw 'git init failed' }
        # The fixture's files keep their line feeds, whatever the machine's Git settings.
        git -C $root config core.autocrlf false
        if ($LASTEXITCODE) { throw 'git config failed' }
        foreach ($state in $States) {
            [IO.File]::WriteAllText((Join-Path $root 'version.json'), "{ `"version`": `"$($state.Version)`" }`n", $utf8)
            [IO.File]::WriteAllText((Join-Path $root $shippedPath), $state.Shipped, $utf8)
            [IO.File]::WriteAllText((Join-Path $root $unshippedPath), $state.Unshipped, $utf8)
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
            $text = [IO.File]::ReadAllText((Join-Path $root $shippedPath))
            if ($text -cne $Shipped) { throw "left $shippedPath as:`n$text" }
        }
        if ($PSBoundParameters.ContainsKey('Unshipped')) {
            $text = [IO.File]::ReadAllText((Join-Path $root $unshippedPath))
            if ($text -cne $Unshipped) { throw "left $unshippedPath as:`n$text" }
        }
    }
    catch { Write-Host "FAILED: $Name`n$_"; exit 1 }
    finally { Remove-Item -LiteralPath $root -Recurse -Force }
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

# The tag v1.0.0 lists NCR0001 as unshipped, and the release change of 1.1.0, not tagged yet, moved NCR0002.
Invoke-Case 'check passes on entries an unshipped list tagged' `
    -States (State '1.0.0' $shippedTop ($unshippedTop + $newRules + $one) 'v1.0.0'), (State '1.1.0' ($shippedTop + (Release '1.0.0' $one) + (Release '1.1.0' $two)) $unshippedTop)
Invoke-Case 'check passes on entries a shipped list tagged' `
    -States (State '1.0.0' ($shippedTop + (Release '1.0.0' $one)) $unshippedTop 'v1.0.0'), (State '1.0.0' ($shippedTop + (Release '1.0.0' $one)) ($unshippedTop + $newRules + $two))
# A tag that isn't major.minor.patch, such as a pre-release's, is no release the check compares.
Invoke-Case 'check ignores a tag that is not a version' `
    -States (State '1.0.0' $shippedTop ($unshippedTop + $newRules + $one) 'v1.0.0-beta')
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
# Every case passed. The last one left the script's exit code, 1, in $LASTEXITCODE, which build/gate.ps1 reads.
exit 0
