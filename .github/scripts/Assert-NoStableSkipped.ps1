#Requires -Version 7
<#
.SYNOPSIS
    Fails when a change would bring a stable version's section of CHANGELOG.md to main under another Version, so that
    version would never be released.

.DESCRIPTION
    A push to main releases only the Version at its tip, so merging the top of a stack skips a stable version below it.
    Base is main itself, whatever the pull request's own base is: above a stable pull request, a change looks right
    against its parent, and GitHub retargets a stack to main only moments before it merges. A stable section Head has and
    Base lacks must be Head's own Version. Run it locally with any two refs, for example -Base origin/main -Head HEAD.
    Exit code 0 means no stable version is skipped; 1 means at least one is.

.EXAMPLE
    .github\scripts\Assert-NoStableSkipped.ps1 -Base origin/main -Head HEAD
#>
[Diagnostics.CodeAnalysis.SuppressMessageAttribute('PSAvoidUsingWriteHost', '',
    Justification = 'Workflow commands such as ::error:: go to the console, as in pipeline.yml.')]
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $Base,
    [Parameter(Mandatory)] [string] $Head
)

$ErrorActionPreference = 'Stop'

# The version reader is shared with Assert-VersionBumped.ps1.
. (Join-Path $PSScriptRoot 'ToolPaths.ps1')

# The stable versions with a section in the changelog at a commit.
function Get-StableVersion([string] $commit) {
    $lines = git show "${commit}:CHANGELOG.md"
    if ($LASTEXITCODE -ne 0) {
        throw "git show ${commit}:CHANGELOG.md failed with exit code $LASTEXITCODE."
    }
    foreach ($line in $lines) {
        if ($line -match '^## (\d+\.\d+\.\d+)(\s+-\s+.*)?\s*$') {
            $Matches[1]
        }
    }
}

$released = @(Get-StableVersion $Base)
$version = Read-ToolVersion $Head
$skipped = @(Get-StableVersion $Head | Where-Object { $_ -notin $released -and $_ -ne $version })
if ($skipped.Count -eq 0) {
    Write-Host "No stable version is skipped between $Base and $Head."
    exit 0
}

foreach ($stable in $skipped) {
    Write-Host "::error::Merging this would release $version only, so $stable would never be released. Merge the pull request that raises Version to $stable first, wait for its release, then update this branch from main."
}
exit 1
