#Requires -Version 7
<#
.SYNOPSIS
    Answers for pipeline.yml's check job whether every job it needs did what it should.

.DESCRIPTION
    Branch protection requires check alone, so it passes only when gate succeeded and every other job succeeded, or was
    skipped because gate's skip output is true (a documentation-only change, or a tree that has already passed). Any
    other result fails, cancelled included: GitHub counts a skipped job as a passed required check, so a job skipped
    because another failed must not slip through here. Needs is the needs context as JSON (toJSON(needs)). Exit code 0
    means they all did; 1 means at least one did not, each named in an ::error:: line.

.EXAMPLE
    .github\scripts\Assert-JobsPassed.ps1 -Needs '{"gate":{"result":"success","outputs":{"skip":""}},"tests":{"result":"success","outputs":{}}}'
#>
[Diagnostics.CodeAnalysis.SuppressMessageAttribute('PSAvoidUsingWriteHost', '',
    Justification = 'Workflow commands such as ::error:: go to the console, as in pipeline.yml.')]
[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $Needs
)

$ErrorActionPreference = 'Stop'
$jobs = ConvertFrom-Json $Needs -AsHashtable
if (-not $jobs.ContainsKey('gate')) {
    Write-Host '::error::gate is not among the jobs check needs.'
    exit 1
}

$allowed = @('success')
if ($jobs['gate'].outputs['skip'] -eq 'true') {
    $allowed += 'skipped'
}

$wrong = foreach ($name in $jobs.Keys | Sort-Object) {
    $result = $jobs[$name].result
    $accepted = if ($name -eq 'gate') { @('success') } else { $allowed }
    if ($result -notin $accepted) {
        "${name}: $result"
    }
}
if (@($wrong).Count -eq 0) {
    Write-Host "Every job passed: $(($jobs.Keys | Sort-Object) -join ', ')."
    exit 0
}

foreach ($line in $wrong) {
    Write-Host "::error::$line"
}
exit 1
