#Requires -Modules @{ ModuleName = 'Pester'; ModuleVersion = '5.0.0' }

# Assert-JobsPassed.ps1 over the shape of GitHub's needs context, as pipeline.yml's check job passes it.
BeforeAll {
    $script:Script = Join-Path $PSScriptRoot '..\..\.github\scripts\Assert-JobsPassed.ps1'

    function Invoke-Check([hashtable] $Results, [string] $Skip = '') {
        $needs = @{}
        foreach ($job in $Results.Keys) {
            $needs[$job] = @{ result = $Results[$job]; outputs = @{} }
        }
        if ($needs.ContainsKey('gate')) {
            $needs['gate'].outputs = @{ skip = $Skip; tree = 'f3b26d79' }
        }
        $output = & pwsh -NoProfile -File $script:Script -Needs (ConvertTo-Json $needs -Depth 4 -Compress) 2>&1 | Out-String
        [pscustomobject]@{ ExitCode = $LASTEXITCODE; Output = $output }
    }
}

Describe 'Assert-JobsPassed' {
    It 'passes when every job succeeded' {
        $result = Invoke-Check @{ gate = 'success'; tests = 'success'; scripts = 'success'; package = 'success' }

        $result.ExitCode | Should -Be 0 -Because $result.Output
    }

    It 'fails when a job <Result>, naming it' -ForEach @(@{ Result = 'failure' }, @{ Result = 'cancelled' }, @{ Result = 'skipped' }) {
        $outcome = Invoke-Check @{ gate = 'success'; tests = $Result; scripts = 'success'; package = 'success' }

        $outcome.ExitCode | Should -Be 1
        $outcome.Output | Should -Match "tests: $Result"
        $outcome.Output | Should -Not -Match 'scripts:'
    }

    It 'passes the skip the gate asked for' {
        $result = Invoke-Check @{ gate = 'success'; tests = 'skipped'; scripts = 'skipped'; package = 'skipped' } -Skip 'true'

        $result.ExitCode | Should -Be 0 -Because $result.Output
    }

    It 'fails a job that <Result> although the gate asked for a skip' -ForEach @(@{ Result = 'failure' }, @{ Result = 'cancelled' }) {
        $outcome = Invoke-Check @{ gate = 'success'; tests = $Result; scripts = 'skipped'; package = 'skipped' } -Skip 'true'

        $outcome.ExitCode | Should -Be 1
        $outcome.Output | Should -Match "tests: $Result"
    }

    It 'fails a gate that <Result>, with the rest skipped' -ForEach @(@{ Result = 'failure' }, @{ Result = 'cancelled' }, @{ Result = 'skipped' }) {
        $outcome = Invoke-Check @{ gate = $Result; tests = 'skipped'; scripts = 'skipped'; package = 'skipped' } -Skip 'true'

        $outcome.ExitCode | Should -Be 1
        $outcome.Output | Should -Match "gate: $Result"
    }

    It 'fails with no gate at all' {
        $result = Invoke-Check @{ tests = 'success' }

        $result.ExitCode | Should -Be 1
        $result.Output | Should -Match 'gate'
    }
}
