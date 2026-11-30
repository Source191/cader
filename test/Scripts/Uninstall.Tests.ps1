#Requires -Modules @{ ModuleName = 'Pester'; ModuleVersion = '5.0.0' }

# install.ps1 -Uninstall, dot-sourced so it only defines its functions. Nothing here touches the real %LOCALAPPDATA% or PATH or
# runs a real cader: each is behind a function the tests replace.
BeforeAll {
    $script:InstallScript = Join-Path $PSScriptRoot '..\..\install.ps1'
    . (Join-Path $PSScriptRoot 'fixtures\InstallScriptFixtures.ps1')
    . $script:InstallScript

    # Every file and folder Cader writes in %LOCALAPPDATA%\Cader, as JsonFileStore, the diagnostic log and the crash file name them.
    $script:SettingsFiles = @('config.json', 'accounts.json', 'update-check.json', 'last-run.json', 'claude-version.json', 'recent.json', 'created.json', 'sessions.json', 'cader.log', 'cader.log.1', 'last-crash.log', 'config.json.0123456789abcdef0123456789abcdef.tmp', 'claude-version.json.0123456789abcdef0123456789abcdef.tmp')
    $script:SettingsFolders = @('tabs', 'recent', 'created', 'descriptions')

    function New-Settings([string] $LocalAppData) {
        $settings = Join-Path $LocalAppData 'Cader'
        New-Item -ItemType Directory -Force -Path $settings | Out-Null
        foreach ($name in $script:SettingsFiles) { Set-Content -LiteralPath (Join-Path $settings $name) -Value $name }
        foreach ($name in $script:SettingsFolders) {
            New-Item -ItemType Directory -Path (Join-Path $settings $name) | Out-Null
            Set-Content -LiteralPath (Join-Path $settings "$name\entry.json") -Value '{}'
        }
        $settings
    }

    function Invoke-Uninstall([switch] $RemoveSettings) {
        Uninstall-Cader -LocalAppData $script:LocalAppData -RemoveSettings:$RemoveSettings 6>&1 | Out-String
    }
}

Describe 'Uninstall-Cader' {
    BeforeEach {
        $script:LocalAppData = New-FixtureFolder $TestDrive
        $script:Folder = New-FixtureInstall $script:LocalAppData -Version '0.21.1'
        $script:Settings = New-Settings $script:LocalAppData
        $script:UserPath = "C:\Windows\System32;$script:Folder;%USERPROFILE%\bin;$($script:Folder.ToUpperInvariant())\"
        $script:SetupRemoved = $null
        Mock Get-CaderUserPath { $script:UserPath }
        Mock Set-CaderUserPath { $script:UserPath = $Value }
        Mock Send-CaderSettingChange { }
        Mock Get-CaderProcess { @() }
        Mock Test-CaderInteractive { $true }
        Mock Read-CaderAnswer { '' }
        Mock Invoke-CaderSetupTerminalRemove { $script:SetupRemoved = @{ Executable = $Executable; Existed = (Test-Path -LiteralPath $Executable) }; 0 }
    }

    It 'removes the Terminal profiles with the installed cader first, then the folder and every PATH entry naming it' {
        $output = Invoke-Uninstall

        $script:SetupRemoved.Executable | Should -Be (Join-Path $script:Folder 'cader.exe')
        $script:SetupRemoved.Existed | Should -BeTrue -Because 'setup-terminal --remove runs before the folder is removed'
        $script:Folder | Should -Not -Exist
        $script:UserPath | Should -Be 'C:\Windows\System32;%USERPROFILE%\bin'
        $output | Should -Match ([regex]::Escape("Removed Cader from $script:Folder"))
    }

    It 'keeps the settings when the answer is <Answer>' -ForEach @(@{ Answer = '' }, @{ Answer = 'n' }, @{ Answer = 'no' }) {
        $script:Answer = $Answer
        Mock Read-CaderAnswer { $script:Answer }

        $output = Invoke-Uninstall

        Join-Path $script:Settings 'config.json' | Should -Exist
        $output | Should -Match ([regex]::Escape("Kept your settings and history in $script:Settings"))
        Should -Invoke Read-CaderAnswer -Times 1 -Exactly -ParameterFilter { $Prompt -match 'Also remove your settings and history\? \[y/N\]' }
    }

    It 'says nothing is installed, changing nothing and succeeding' {
        Remove-Item -LiteralPath $script:Folder -Recurse -Force
        $before = $script:UserPath

        $output = Invoke-Uninstall

        $output | Should -Match 'not installed'
        $script:UserPath | Should -Be $before
        Should -Invoke Invoke-CaderSetupTerminalRemove -Times 0 -Exactly
        Should -Invoke Read-CaderAnswer -Times 0 -Exactly
    }

    It 'refuses while Cader runs from the folder, asking and removing nothing' {
        Mock Get-CaderProcess { @([pscustomobject]@{ Id = 4242 }) }

        { Invoke-Uninstall } | Should -Throw '*4242*quit Cader and run this again*'
        $script:Folder | Should -Exist
        Should -Invoke Read-CaderAnswer -Times 0 -Exactly
        Should -Invoke Invoke-CaderSetupTerminalRemove -Times 0 -Exactly
    }

    It 'leaves a winget install' {
        $winget = Join-Path $script:LocalAppData 'Microsoft\WinGet\Packages\Source191.Cader_winget'
        New-Item -ItemType Directory -Path $winget | Out-Null
        Set-Content -LiteralPath (Join-Path $winget 'cader.exe') -Value 'winget'

        Invoke-Uninstall -RemoveSettings | Out-Null

        Join-Path $winget 'cader.exe' | Should -Exist
    }

    It 'carries on, saying so, when the installed cader.exe is missing' {
        Remove-Item -LiteralPath (Join-Path $script:Folder 'cader.exe')

        $output = Invoke-Uninstall

        $output | Should -Match 'profiles were not removed'
        $output | Should -Match ([regex]::Escape('Fragments\Cader'))
        Should -Invoke Invoke-CaderSetupTerminalRemove -Times 0 -Exactly
        $script:Folder | Should -Not -Exist
    }

    It 'carries on, saying so, when setup-terminal --remove fails' {
        Mock Invoke-CaderSetupTerminalRemove { 1 }

        $output = Invoke-Uninstall

        $output | Should -Match 'setup-terminal --remove failed'
        $script:Folder | Should -Not -Exist
    }

    It 'removes Cader''s own settings with <Way>, keeping the local builds and files it did not write' -ForEach @(
        @{ Way = '-RemoveSettings'; Switch = $true; Answer = '' }
        @{ Way = 'a yes'; Switch = $false; Answer = 'y' }
    ) {
        $script:Answer = $Answer
        Mock Read-CaderAnswer { $script:Answer }
        $local = Join-Path $script:Settings 'local'
        New-Item -ItemType Directory -Path $local | Out-Null
        Set-Content -LiteralPath (Join-Path $local 'cader.exe') -Value 'local build'
        Set-Content -LiteralPath (Join-Path $script:Settings 'notes.txt') -Value 'mine'

        $output = Invoke-Uninstall -RemoveSettings:$Switch

        foreach ($name in $script:SettingsFiles + $script:SettingsFolders) { Join-Path $script:Settings $name | Should -Not -Exist }
        Join-Path $local 'cader.exe' | Should -Exist
        Join-Path $script:Settings 'notes.txt' | Should -Exist
        $output | Should -Match ([regex]::Escape("Removed your settings and history from $script:Settings"))
    }

    It 'removes the settings folder itself when nothing else is left in it' {
        Invoke-Uninstall -RemoveSettings | Out-Null

        $script:Settings | Should -Not -Exist
    }

    It 'asks nothing and keeps the settings when the session is not interactive' {
        Mock Test-CaderInteractive { $false }

        Invoke-Uninstall | Out-Null

        Should -Invoke Read-CaderAnswer -Times 0 -Exactly
        Join-Path $script:Settings 'config.json' | Should -Exist
    }

    It 'asks nothing with -RemoveSettings' {
        Invoke-Uninstall -RemoveSettings | Out-Null

        Should -Invoke Read-CaderAnswer -Times 0 -Exactly
    }

    It 'changes nothing in Constrained Language Mode' {
        Mock Get-CaderLanguageMode { 'ConstrainedLanguage' }

        { Invoke-Uninstall } | Should -Throw
        $script:Folder | Should -Exist
    }

    It 'uninstalls through a scriptblock with -Uninstall, passing <Switches>' -ForEach @(
        @{ Switches = 'nothing more'; Parameters = @{ Uninstall = $true }; Removes = $false }
        @{ Switches = '-RemoveSettings'; Parameters = @{ Uninstall = $true; RemoveSettings = $true }; Removes = $true }
    ) {
        Mock Install-Cader { throw 'It installed.' }
        Mock Uninstall-Cader { $script:Removed = [bool]$RemoveSettings }
        $script:Removed = $null

        & ([scriptblock]::Create((Get-Content -LiteralPath $script:InstallScript -Raw))) @Parameters

        $script:Removed | Should -Be $Removes
    }

    It 'changes nothing when given <Name>' -ForEach @(
        @{ Name = '-Uninstall -Prerelease'; Parameters = @{ Uninstall = $true; Prerelease = $true } }
        @{ Name = '-Uninstall -SkipPrerequisites'; Parameters = @{ Uninstall = $true; SkipPrerequisites = $true } }
        @{ Name = '-RemoveSettings alone'; Parameters = @{ RemoveSettings = $true } }
    ) {
        Mock Install-Cader { }
        Mock Uninstall-Cader { }
        $text = Get-Content -LiteralPath $script:InstallScript -Raw

        { & ([scriptblock]::Create($text)) @Parameters } | Should -Throw
        Should -Invoke Install-Cader -Times 0 -Exactly
        Should -Invoke Uninstall-Cader -Times 0 -Exactly
    }

    It 'defines no function twice' {
        $ast = [Management.Automation.Language.Parser]::ParseFile((Resolve-Path $script:InstallScript).Path, [ref]$null, [ref]$null)
        $functions = $ast.FindAll({ param($node) $node -is [Management.Automation.Language.FunctionDefinitionAst] }, $true)

        $functions.Name | Group-Object | Where-Object Count -GT 1 | Should -BeNullOrEmpty
    }
}