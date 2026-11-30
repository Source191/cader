#Requires -Modules @{ ModuleName = 'Pester'; ModuleVersion = '5.0.0' }

# Assert-NoStableSkipped.ps1 over a throwaway repository whose first commit is main and whose second is the pull request.
BeforeAll {
    $script:Script = Join-Path $PSScriptRoot '..\..\.github\scripts\Assert-NoStableSkipped.ps1'

    function Write-Commit([string] $Root, [string[]] $Sections, [string] $Version) {
        New-Item -ItemType Directory -Force -Path (Join-Path $Root 'src/Source191.Cader') | Out-Null
        $changelog = (@('Unreleased') + $Sections | ForEach-Object { "## $_`n`n### Added`n`n- A thing (#1)`n" }) -join "`n"
        Set-Content -LiteralPath (Join-Path $Root 'CHANGELOG.md') -Value $changelog
        Set-Content -LiteralPath (Join-Path $Root 'src/Source191.Cader/Source191.Cader.csproj') -Value "<Project><PropertyGroup><Version>$Version</Version></PropertyGroup></Project>"
        git -C $Root -c core.autocrlf=false add -A
        git -C $Root -c user.name=me -c user.email=me@northwind.example -c commit.gpgsign=false commit -q --allow-empty -m $Version
    }

    # The check's exit code and output for a pull request with these sections and Version, over a main with those.
    function Invoke-Check([string[]] $Main, [string] $MainVersion, [string[]] $Change, [string] $Version) {
        $root = Join-Path $TestDrive ([guid]::NewGuid().ToString('N'))
        New-Item -ItemType Directory -Path $root | Out-Null
        git -C $root init -q
        Write-Commit $root $Main $MainVersion
        Write-Commit $root $Change $Version
        Push-Location $root
        try {
            $output = & pwsh -NoProfile -File $script:Script -Base 'HEAD~1' -Head 'HEAD' 2>&1 | Out-String
            [pscustomobject]@{ ExitCode = $LASTEXITCODE; Output = $output }
        }
        finally {
            Pop-Location
        }
    }
}

Describe 'Assert-NoStableSkipped' {
    It 'fails a preview above a stable version main has not had, naming both' {
        $result = Invoke-Check -Main '0.21.1 - 2026-11-13' -MainVersion '0.22.0-preview.75' -Change '0.22.0 - 2026-11-30', '0.21.1 - 2026-11-13' -Version '0.23.0-preview.5'

        $result.ExitCode | Should -Be 1
        $result.Output | Should -Match '0\.22\.0 would never be released'
        $result.Output | Should -Match '0\.23\.0-preview\.5'
    }

    It 'passes the pull request that raises Version to the stable version' {
        $result = Invoke-Check -Main '0.21.1 - 2026-11-13' -MainVersion '0.22.0-preview.75' -Change '0.22.0 - 2026-11-30', '0.21.1 - 2026-11-13' -Version '0.22.0'

        $result.ExitCode | Should -Be 0 -Because $result.Output
    }

    It 'passes a preview once main has the stable version' {
        $result = Invoke-Check -Main '0.22.0 - 2026-11-30', '0.21.1 - 2026-11-13' -MainVersion '0.22.0' -Change '0.22.0 - 2026-11-30', '0.21.1 - 2026-11-13' -Version '0.23.0-preview.5'

        $result.ExitCode | Should -Be 0 -Because $result.Output
    }

    It 'fails only for the lower of two stable versions main has not had' {
        $result = Invoke-Check -Main '0.21.1 - 2026-11-13' -MainVersion '0.21.1' -Change '0.23.0 - 2026-12-02', '0.22.0 - 2026-11-30', '0.21.1 - 2026-11-13' -Version '0.23.0'

        $result.ExitCode | Should -Be 1
        $result.Output | Should -Match '0\.22\.0 would never be released'
        $result.Output | Should -Not -Match '0\.23\.0 would never be released'
    }

    It 'passes a branch older than main' {
        $result = Invoke-Check -Main '0.22.0 - 2026-11-30', '0.21.1 - 2026-11-13' -MainVersion '0.22.0' -Change '0.21.1 - 2026-11-13' -Version '0.22.0-preview.75'

        $result.ExitCode | Should -Be 0 -Because $result.Output
    }

    It 'passes a section whose date changed' {
        $result = Invoke-Check -Main '0.22.0 - 2026-11-30' -MainVersion '0.22.0' -Change '0.22.0 - 2026-12-01' -Version '0.23.0-preview.1'

        $result.ExitCode | Should -Be 0 -Because $result.Output
    }
}
