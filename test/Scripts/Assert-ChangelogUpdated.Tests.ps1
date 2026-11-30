#Requires -Modules @{ ModuleName = 'Pester'; ModuleVersion = '5.0.0' }

# Assert-ChangelogUpdated.ps1 over a throwaway repository whose first commit is the base and whose second is the change.
BeforeAll {
    $script:Script = (Resolve-Path (Join-Path $PSScriptRoot '..\..\.github\scripts\Assert-ChangelogUpdated.ps1')).Path

    function Write-Commit([string] $Root, [string] $Changelog, [string] $Version, [string] $Source) {
        New-Item -ItemType Directory -Force -Path (Join-Path $Root 'src/Source191.Cader') | Out-Null
        Set-Content -LiteralPath (Join-Path $Root 'CHANGELOG.md') -Value $Changelog
        Set-Content -LiteralPath (Join-Path $Root 'src/Source191.Cader/Source191.Cader.csproj') -Value "<Project><PropertyGroup><Version>$Version</Version></PropertyGroup></Project>"
        Set-Content -LiteralPath (Join-Path $Root 'src/Program.cs') -Value $Source
        git -C $Root -c core.autocrlf=false add -A
        git -C $Root -c user.name=me -c user.email=me@northwind.example -c commit.gpgsign=false commit -q -m $Source
    }

    # The check's exit code and output for a change of the tool from one changelog to another.
    function Invoke-Check([string] $Before, [string] $After, [string] $FromVersion, [string] $ToVersion) {
        $root = Join-Path $TestDrive ([guid]::NewGuid().ToString('N'))
        New-Item -ItemType Directory -Path $root | Out-Null
        git -C $root init -q
        Write-Commit $root $Before $FromVersion 'base'
        Write-Commit $root $After $ToVersion 'change'
        Push-Location $root
        try {
            $output = & pwsh -NoProfile -File $script:Script -Base 'HEAD~1' -Head 'HEAD' 2>&1 | Out-String
            [pscustomobject]@{ ExitCode = $LASTEXITCODE; Output = $output }
        }
        finally {
            Pop-Location
        }
    }

    $script:Released = @'

## 0.21.1 - 2026-11-13

### Fixed

- A fix with no number
'@
}

Describe 'Assert-ChangelogUpdated' {
    It 'passes an entry that ends with <Numbers>' -ForEach @(@{ Numbers = '(#413)' }, @{ Numbers = '(#312, #313, #325)' }) {
        $result = Invoke-Check -Before "## Unreleased$script:Released" -After "## Unreleased`n`n### Added`n`n- A thing $Numbers$script:Released" -FromVersion '0.22.0-preview.1' -ToVersion '0.22.0-preview.2'

        $result.ExitCode | Should -Be 0 -Because $result.Output
    }

    It 'fails an Unreleased entry that <Why>, quoting it' -ForEach @(
        @{ Why = 'names no pull request'; Entry = 'A thing' }
        @{ Why = 'names one in its middle'; Entry = 'A thing (#413) and more' }
        @{ Why = 'has an empty bracket'; Entry = 'A thing (#)' }
    ) {
        $result = Invoke-Check -Before "## Unreleased$script:Released" -After "## Unreleased`n`n### Added`n`n- $Entry$script:Released" -FromVersion '0.22.0-preview.1' -ToVersion '0.22.0-preview.2'

        $result.ExitCode | Should -Be 1
        $result.Output | Should -Match ([regex]::Escape($Entry))
        $result.Output | Should -Match 'pull request'
    }

    It 'fails an entry without a number in the section a stable version adds' {
        $result = Invoke-Check -Before "## Unreleased`n`n### Added`n`n- A thing$script:Released" -After "## Unreleased`n`n## 0.22.0 - 2026-11-30`n`n### Added`n`n- A thing$script:Released" -FromVersion '0.22.0-preview.1' -ToVersion '0.22.0'

        $result.ExitCode | Should -Be 1
        $result.Output | Should -Match 'A thing'
    }

    It 'leaves the entries of earlier releases alone' {
        $result = Invoke-Check -Before "## Unreleased$script:Released" -After "## Unreleased`n`n### Added`n`n- A thing (#1)$script:Released" -FromVersion '0.22.0-preview.1' -ToVersion '0.22.0-preview.2'

        $result.ExitCode | Should -Be 0 -Because $result.Output
    }

    It 'still fails a change of the tool with no entry' {
        $result = Invoke-Check -Before "## Unreleased$script:Released" -After "## Unreleased$script:Released" -FromVersion '0.22.0-preview.1' -ToVersion '0.22.0-preview.2'

        $result.ExitCode | Should -Be 1
        $result.Output | Should -Match 'CHANGELOG\.md is unchanged'
    }
}
