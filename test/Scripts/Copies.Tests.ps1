#Requires -Modules @{ ModuleName = 'Pester'; ModuleVersion = '5.0.0' }

# How install.ps1 finds the copies of Cader on a machine, stops beside a winget one and removes them all on request. Every
# copy is a folder in TestDrive; the PATH, winget, processes and cader itself are mocked.
BeforeAll {
    . (Join-Path $PSScriptRoot 'fixtures\InstallScriptFixtures.ps1')
    . (Join-Path $PSScriptRoot '..\..\install.ps1')

    function Invoke-Uninstall([switch] $Everything) {
        Uninstall-Cader -LocalAppData $script:LocalAppData -ProgramFiles $script:ProgramFiles -Everything:$Everything 6>&1 | Out-String
    }

    # What Read-CaderAnswer answers, by what its prompt is about.
    function Set-Answers([string] $All, [string] $Settings) {
        $script:AllAnswer = $All
        $script:SettingsAnswer = $Settings
    }
}

Describe 'Get-CaderCopies' {
    BeforeEach {
        $script:LocalAppData = New-FixtureFolder $TestDrive
        $script:ProgramFiles = New-FixtureFolder $TestDrive
        Mock Find-CaderEveryOnPath { @() }
    }

    It 'finds none on a machine with none' {
        Get-CaderCopies -LocalAppData $script:LocalAppData -ProgramFiles $script:ProgramFiles | Should -BeNullOrEmpty
    }

    It 'finds the script''s, winget''s in both places, the local build and one on the PATH, each once' {
        $own = New-FixtureInstall $script:LocalAppData -Version '0.22.0'
        $user = New-FixtureWinget (Join-Path $script:LocalAppData 'Microsoft\WinGet')
        $machine = New-FixtureWinget (Join-Path $script:ProgramFiles 'WinGet')
        $local = New-FixtureLocalBuild $script:LocalAppData
        $script:OnPath = @((Join-Path $own 'cader.exe'), (Join-Path $script:LocalAppData 'Microsoft\WinGet\Links\cader.exe'), (Join-Path $user 'cader.exe'), 'D:\Tools\Cader\cader.exe', 'D:\Tools\Cader\cader.exe')
        Mock Find-CaderEveryOnPath { $script:OnPath }

        $copies = @(Get-CaderCopies -LocalAppData $script:LocalAppData -ProgramFiles $script:ProgramFiles)

        $copies.Kind | Should -Be @('script', 'winget', 'winget', 'local', 'hand')
        $copies.Folder | Should -Be @($own, $user, $machine, $local, 'D:\Tools\Cader')
    }
}

Describe 'Installing beside a winget copy' {
    BeforeEach {
        $script:LocalAppData = New-FixtureFolder $TestDrive
        $script:ProgramFiles = New-FixtureFolder $TestDrive
        $script:Temporary = New-FixtureFolder $TestDrive
        $script:Release = New-FixtureRelease -Root $TestDrive -Version '0.22.0'
        New-FixtureWinget (Join-Path $script:LocalAppData 'Microsoft\WinGet') | Out-Null
        Mock Get-CaderRelease { $script:Release }
        Mock Save-CaderZip { Copy-Item -LiteralPath $Url -Destination $Destination }
        Mock Get-CaderTemporaryFolder { $script:Temporary }
        Mock Get-CaderUserPath { '' }
        Mock Set-CaderUserPath { }
        Mock Send-CaderSettingChange { }
        Mock Add-CaderToSessionPath { }
        Mock Get-CaderProcess { @() }
        Mock Find-CaderOnPath { $null }
        Mock Find-CaderEveryOnPath { @() }
        Mock Invoke-CaderPrerequisites { throw 'The prerequisites were checked.' }
    }

    It 'changes nothing on a first install and names the command that removes the winget copy' {
        { Install-Cader -LocalAppData $script:LocalAppData -ProgramFiles $script:ProgramFiles -Architecture x64 6>&1 } | Should -Throw '*winget uninstall --id Source191.Cader --exact --source winget*'

        Join-Path $script:LocalAppData 'Programs\Cader' | Should -Not -Exist
        Should -Invoke Get-CaderRelease -Times 0 -Exactly
    }

    It 'updates a copy the script installed before, warning' {
        $folder = New-FixtureInstall $script:LocalAppData -Version '0.21.1'

        $output = Install-Cader -SkipPrerequisites -LocalAppData $script:LocalAppData -ProgramFiles $script:ProgramFiles -Architecture x64 6>&1 | Out-String

        (Get-Content (Join-Path $folder 'cader.exe')) | Should -Be '0.22.0 win-x64'
        $output | Should -Match 'share the same settings'
        $output | Should -Match 'winget uninstall --id Source191\.Cader'
    }
}

Describe 'Uninstalling with several copies' {
    BeforeEach {
        $script:LocalAppData = New-FixtureFolder $TestDrive
        $script:ProgramFiles = New-FixtureFolder $TestDrive
        $script:Own = New-FixtureInstall $script:LocalAppData -Version '0.22.0'
        $script:Package = New-FixtureWinget (Join-Path $script:LocalAppData 'Microsoft\WinGet')
        $script:Local = New-FixtureLocalBuild $script:LocalAppData
        $script:Settings = Join-Path $script:LocalAppData 'Cader'
        Set-Content -LiteralPath (Join-Path $script:Settings 'config.json') -Value '{}'
        $script:UserPath = "C:\Windows\System32;$script:Own"
        $script:Steps = @()
        $script:WingetCode = 0
        Set-Answers '' ''
        Mock Get-CaderUserPath { $script:UserPath }
        Mock Set-CaderUserPath { $script:UserPath = $Value }
        Mock Send-CaderSettingChange { }
        Mock Get-CaderProcess { @() }
        Mock Find-CaderEveryOnPath { @() }
        Mock Find-CaderWinget { 'C:\Users\me\AppData\Local\Microsoft\WindowsApps\winget.exe' }
        Mock Test-CaderInteractive { $true }
        Mock Read-CaderAnswer {
            $script:Steps += "asked $Prompt"
            if ($Prompt -match 'Remove all') { $script:AllAnswer } else { $script:SettingsAnswer }
        }
        Mock Invoke-CaderSetupTerminalRemove { $script:Steps += "profiles by $Executable"; 0 }
        Mock Invoke-CaderWinget {
            $script:Steps += "winget $($Arguments -join ' ')"
            if ($script:WingetCode -eq 0) { Remove-Item -LiteralPath $script:Package -Recurse -Force }
            $script:WingetCode
        }
    }

    It 'lists every copy, asks once, and removes only its own when the answer is <Answer>' -ForEach @(@{ Answer = '' }, @{ Answer = 'n' }) {
        Set-Answers $Answer 'y'

        $output = Invoke-Uninstall

        $output | Should -Match ([regex]::Escape("the install script's copy in $script:Own"))
        $output | Should -Match ([regex]::Escape("the winget package in $script:Package"))
        $output | Should -Match ([regex]::Escape("the local build in $script:Local"))
        $script:Own | Should -Not -Exist
        Join-Path $script:Package 'cader.exe' | Should -Exist
        Join-Path $script:Local 'cader.exe' | Should -Exist
        Join-Path $script:Settings 'config.json' | Should -Exist
        $output | Should -Match 'Still on this machine, using the same settings:'
        Should -Invoke Read-CaderAnswer -Times 1 -Exactly -ParameterFilter { $Prompt -eq 'Remove all of these? [y/N]' }
        Should -Invoke Read-CaderAnswer -Times 1 -Exactly
        Should -Invoke Invoke-CaderWinget -Times 0 -Exactly
    }

    It 'removes every copy on a yes, then asks about the settings' {
        Set-Answers 'y' 'n'

        $output = Invoke-Uninstall

        $script:Steps | Should -Be @(
            'asked Remove all of these? [y/N]'
            'asked Also remove your settings and history? [y/N]'
            "profiles by $(Join-Path $script:Own 'cader.exe')"
            'winget uninstall --id Source191.Cader --exact --source winget'
        )
        $script:Own | Should -Not -Exist
        $script:Package | Should -Not -Exist
        $script:Local | Should -Not -Exist
        $script:UserPath | Should -Be 'C:\Windows\System32'
        Join-Path $script:Settings 'config.json' | Should -Exist
        $output | Should -Not -Match 'Still on this machine'
    }

    It 'removes everything without a question with -Everything, in a session no one can answer in' {
        Mock Test-CaderInteractive { $false }

        Invoke-Uninstall -Everything | Out-Null

        $script:Own | Should -Not -Exist
        $script:Package | Should -Not -Exist
        $script:Settings | Should -Not -Exist
        Should -Invoke Read-CaderAnswer -Times 0 -Exactly
        Should -Invoke Invoke-CaderSetupTerminalRemove -Times 1 -Exactly
    }

    It 'removes only its own copy where no one can answer' {
        Mock Test-CaderInteractive { $false }

        Invoke-Uninstall | Out-Null

        $script:Own | Should -Not -Exist
        Join-Path $script:Package 'cader.exe' | Should -Exist
        Join-Path $script:Settings 'config.json' | Should -Exist
    }

    It 'removes the rest and names the winget copy as left when <Why>' -ForEach @(
        @{ Why = 'winget refuses'; Code = -1978335212; Winget = 'winget.exe'; Says = 'exit code -1978335212' }
        @{ Why = 'winget is missing'; Code = 0; Winget = ''; Says = 'winget was not found' }
    ) {
        $script:WingetCode = $Code
        $script:WingetFound = $Winget
        Mock Find-CaderWinget { $script:WingetFound }

        $output = Invoke-Uninstall -Everything

        $script:Own | Should -Not -Exist
        $script:Local | Should -Not -Exist
        Join-Path $script:Package 'cader.exe' | Should -Exist
        $output | Should -Match $Says
        $output | Should -Match 'winget uninstall --id Source191\.Cader --exact --source winget'
        $output | Should -Match ([regex]::Escape("  - the winget package in $script:Package"))
    }

    It 'changes nothing while a Cader from <Where> runs' -ForEach @(
        @{ Where = 'the winget package'; At = { $script:Package } }
        @{ Where = 'winget''s link'; At = { Join-Path $script:LocalAppData 'Microsoft\WinGet\Links' } }
        @{ Where = 'the local build'; At = { $script:Local } }
    ) {
        $script:Running = & $At
        Mock Get-CaderProcess { if ($Folder -eq $script:Running) { @([pscustomobject]@{ Id = 4242 }) } else { @() } }

        { Invoke-Uninstall -Everything } | Should -Throw '*4242*'
        $script:Own | Should -Exist
        Should -Invoke Read-CaderAnswer -Times 0 -Exactly
        Should -Invoke Invoke-CaderWinget -Times 0 -Exactly
    }

    It 'offers the others when the script installed nothing, removing <Removes>' -ForEach @(
        @{ Answer = 'y'; Removes = 'them on a yes' }
        @{ Answer = 'n'; Removes = 'nothing on a no' }
    ) {
        Remove-Item -LiteralPath $script:Own -Recurse -Force
        Set-Answers $Answer 'n'

        $output = Invoke-Uninstall

        Test-Path -LiteralPath $script:Package | Should -Be ($Answer -eq 'n')
        Test-Path -LiteralPath $script:Local | Should -Be ($Answer -eq 'n')
        $output -match 'Nothing was removed' | Should -Be ($Answer -eq 'n')
    }

    It 'names a copy extracted by hand and leaves it' {
        $script:Hand = New-FixtureFolder $TestDrive
        Set-Content -LiteralPath (Join-Path $script:Hand 'cader.exe') -Value 'hand'
        Mock Find-CaderEveryOnPath { @(Join-Path $script:Hand 'cader.exe') }

        $output = Invoke-Uninstall -Everything

        Join-Path $script:Hand 'cader.exe' | Should -Exist
        $output | Should -Match ([regex]::Escape("a copy extracted by hand in $script:Hand"))
    }

    It 'takes the profiles with the copy they start' {
        New-FixtureFragment $script:LocalAppData (Join-Path $script:Own 'cader.exe') | Out-Null

        Invoke-Uninstall | Out-Null

        Should -Invoke Invoke-CaderSetupTerminalRemove -Times 1 -Exactly
    }

    It 'keeps the profiles that <Case>, saying so' -ForEach @(
        @{ Case = 'start another copy'; Write = { New-FixtureFragment $script:LocalAppData (Join-Path $script:LocalAppData 'Microsoft\WinGet\Links\cader.exe') } }
        @{ Case = 'cannot be read'; Write = { Set-Content -LiteralPath (New-FixtureFragment $script:LocalAppData 'C:\cader.exe') -Value '{ not json' } }
        @{ Case = 'name no program'; Write = { Set-Content -LiteralPath (New-FixtureFragment $script:LocalAppData 'C:\cader.exe') -Value '{"profiles":[]}' } }
    ) {
        & $Write | Out-Null

        $output = Invoke-Uninstall

        Should -Invoke Invoke-CaderSetupTerminalRemove -Times 0 -Exactly
        $output | Should -Match 'Kept Windows Terminal''s Cader profiles'
        $script:Own | Should -Not -Exist
    }

    It 'says nothing of profiles that were never set up while another copy stays' {
        $output = Invoke-Uninstall

        Should -Invoke Invoke-CaderSetupTerminalRemove -Times 0 -Exactly
        $output | Should -Not -Match 'profiles'
    }
}
