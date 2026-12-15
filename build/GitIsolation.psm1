# Copyright © NCode Group
# SPDX-License-Identifier: Apache-2.0

#requires -version 7
<#
.SYNOPSIS
    Keeps the git commands of an offline test's fixture repositories away from the repository that runs the test.
.DESCRIPTION
    A git hook or git rebase --exec sets GIT_DIR, which points every git command at one repository whatever folder it
    runs in, and a temp folder inside a checkout lets git find that checkout from a fixture folder that holds no
    repository: either way a fixture's git init, git add and git commit act on the repository that runs the gate.
    Enter-GitIsolation clears GIT_DIR and the other variables that point Git at one repository, sets
    GIT_CEILING_DIRECTORIES to the temp folder, so Git's search for a repository stops there, and returns the values it
    changed; Exit-GitIsolation puts them back. build/Test-AssertMarkdown.ps1, build/Test-AssertSampleKeys.ps1 and
    build/Test-UpdateAnalyzerReleases.ps1 import it.
#>
$ErrorActionPreference = 'Stop'

# The variables that point Git at one repository whatever folder it runs in, as a hook sets them, and the one that stops
# its search for a repository at a folder.
$gitVariables = @('GIT_DIR', 'GIT_WORK_TREE', 'GIT_INDEX_FILE', 'GIT_COMMON_DIR', 'GIT_OBJECT_DIRECTORY', 'GIT_ALTERNATE_OBJECT_DIRECTORIES', 'GIT_NAMESPACE', 'GIT_PREFIX', 'GIT_CEILING_DIRECTORIES')

# Sets each of those variables to its value in the table, and clears the others.
function Set-GitEnvironment([hashtable]$Values) {
    foreach ($name in $gitVariables) {
        if ($null -eq $Values[$name]) { Remove-Item -LiteralPath "Env:$name" -ErrorAction SilentlyContinue }
        else { Set-Item -LiteralPath "Env:$name" -Value $Values[$name] }
    }
}

# Clears the variables, stops Git's search for a repository at the temp folder, and returns the values to put back.
function Enter-GitIsolation {
    $saved = @{}
    foreach ($name in $gitVariables) { $saved[$name] = [Environment]::GetEnvironmentVariable($name) }
    $separators = [IO.Path]::DirectorySeparatorChar, [IO.Path]::AltDirectorySeparatorChar
    $tempFolder = [IO.Path]::GetTempPath().TrimEnd($separators)
    Set-GitEnvironment @{ GIT_CEILING_DIRECTORIES = $tempFolder }
    $saved
}

# Puts back the values Enter-GitIsolation returned.
function Exit-GitIsolation([hashtable]$Saved) { Set-GitEnvironment $Saved }

Export-ModuleMember -Function Enter-GitIsolation, Exit-GitIsolation
