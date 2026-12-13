#Requires -Modules @{ ModuleName = 'Pester'; ModuleVersion = '5.0.0' }

# install.ps1, dot-sourced so it only defines its functions. Nothing here reaches GitHub, the real %LOCALAPPDATA%, the
# real PATH, winget or the Claude Code installer: each is behind a function the tests replace.
BeforeAll {
    $script:InstallScript = Join-Path $PSScriptRoot '..\..\install.ps1'
    . (Join-Path $PSScriptRoot 'fixtures\InstallScriptFixtures.ps1')
    . $script:InstallScript

    function Invoke-Install {
        param([string] $Architecture = 'x64', [switch] $Prerelease, [switch] $WithPrerequisites)
        Install-Cader -LocalAppData $script:LocalAppData -ProgramFiles $script:ProgramFiles -Architecture $Architecture -Prerelease:$Prerelease -SkipPrerequisites:(-not $WithPrerequisites) 6>&1 | Out-String
    }
}

Describe 'Install-Cader' {
    BeforeEach {
        $script:LocalAppData = New-FixtureFolder $TestDrive
        $script:ProgramFiles = New-FixtureFolder $TestDrive
        $script:Temporary = New-FixtureFolder $TestDrive
        $script:Folder = Join-Path $script:LocalAppData 'Programs\Cader'
        $script:UserPath = 'C:\Windows\System32;%USERPROFILE%\bin'
        $script:Release = New-FixtureRelease -Root $TestDrive -Version '0.22.0'
        $script:Steps = @()
        Mock Get-CaderRelease { $script:Release }
        Mock Save-CaderZip { Copy-Item -LiteralPath $Url -Destination $Destination }
        Mock Get-CaderTemporaryFolder { $script:Temporary }
        Mock Get-CaderUserPath { $script:UserPath }
        Mock Set-CaderUserPath { $script:UserPath = $Value }
        Mock Send-CaderSettingChange { }
        Mock Add-CaderToSessionPath { }
        Mock Get-CaderProcess { @() }
        Mock Find-CaderEveryOnPath { @() }
        Mock Find-CaderOnPath { Join-Path $script:Folder 'cader.exe' }
        Mock Get-CaderVersion { (Get-Content -LiteralPath $Path -TotalCount 1).Split(' ')[0] }
        Mock Test-CaderInteractive { $true }
        Mock Read-CaderAnswer { '' }
        Mock Invoke-CaderSetupTerminal { 0 }
    }

    It 'installs the x64 zip into Programs\Cader, adds the folder to the user PATH once and says what it installed' {
        $output = Invoke-Install

        (Get-Content (Join-Path $script:Folder 'cader.exe')) | Should -Be '0.22.0 win-x64'
        $script:UserPath | Should -Be "C:\Windows\System32;%USERPROFILE%\bin;$script:Folder"
        $output | Should -Match ([regex]::Escape("Installed Cader 0.22.0 (win-x64) in $script:Folder"))
        Should -Invoke Send-CaderSettingChange -Times 1 -Exactly
    }

    It 'records the stable channel' {
        Invoke-Install | Out-Null

        (Get-Content (Join-Path $script:Folder 'update-channel.txt')).Trim() | Should -Be 'stable'
    }

    It 'picks the arm64 zip on an Arm machine' {
        $script:Release = New-FixtureRelease -Root $TestDrive -Version '0.22.0' -Runtimes 'win-x64', 'win-arm64'

        $output = Invoke-Install -Architecture arm64

        (Get-Content (Join-Path $script:Folder 'cader.exe')) | Should -Be '0.22.0 win-arm64'
        $output | Should -Not -Match 'emulation'
    }

    It 'falls back to x64 on an Arm machine when the release has no Arm build, saying it runs under emulation' {
        $output = Invoke-Install -Architecture arm64

        (Get-Content (Join-Path $script:Folder 'cader.exe')) | Should -Be '0.22.0 win-x64'
        $output | Should -Match 'emulation'
    }

    It 'fails when the release has no zip for the machine' {
        $script:Release = New-FixtureRelease -Root $TestDrive -Version '0.22.0' -Runtimes 'win-arm64'

        { Invoke-Install } | Should -Throw '*no zip for this machine*'
        $script:Folder | Should -Not -Exist
    }

    It 'replaces an older copy, leaving no file of the old zip, and says which version it replaced' {
        New-FixtureInstall $script:LocalAppData -Version '0.21.1' -Extra 'old.dll' | Out-Null

        $output = Invoke-Install

        (Get-Content (Join-Path $script:Folder 'cader.exe')) | Should -Be '0.22.0 win-x64'
        Join-Path $script:Folder 'old.dll' | Should -Not -Exist
        $output | Should -Match 'replacing 0\.21\.1'
        "$script:Folder.new" | Should -Not -Exist
        "$script:Folder.old" | Should -Not -Exist
    }

    It 'leaves the old copy when the download fails' {
        New-FixtureInstall $script:LocalAppData -Version '0.21.1' | Out-Null
        Mock Save-CaderZip { throw 'Could not download.' }

        { Invoke-Install } | Should -Throw
        (Get-Content (Join-Path $script:Folder 'cader.exe')) | Should -Be '0.21.1 win-x64'
    }

    It 'refuses when the digest does not match, leaving the old copy' {
        New-FixtureInstall $script:LocalAppData -Version '0.21.1' | Out-Null
        $script:Release.assets[0].digest = 'sha256:' + ('0' * 64)

        { Invoke-Install } | Should -Throw '*SHA-256*'
        (Get-Content (Join-Path $script:Folder 'cader.exe')) | Should -Be '0.21.1 win-x64'
    }

    It 'refuses a release whose asset gives <Name>, leaving the old copy' -ForEach @(
        @{ Name = 'no digest'; Digest = $null }
        @{ Name = 'an empty digest'; Digest = '' }
        @{ Name = 'another kind of digest'; Digest = 'sha512:' + ('0' * 128) }
        @{ Name = 'a short digest'; Digest = 'sha256:' + ('0' * 63) }
    ) {
        New-FixtureInstall $script:LocalAppData -Version '0.21.1' | Out-Null
        $script:Release.assets[0].digest = $Digest

        { Invoke-Install } | Should -Throw '*no SHA-256*https://github.com/Source191/cader/releases*'
        (Get-Content (Join-Path $script:Folder 'cader.exe')) | Should -Be '0.21.1 win-x64'
        Get-ChildItem -LiteralPath $script:Temporary | Should -BeNullOrEmpty
    }

    It 'leaves no temporary file, after a success or a failure' {
        Invoke-Install | Out-Null
        $script:Release.assets[0].digest = 'sha256:' + ('0' * 64)
        { Invoke-Install } | Should -Throw

        Get-ChildItem -LiteralPath $script:Temporary | Should -BeNullOrEmpty
    }

    It 'unblocks the zip before expanding it' {
        Mock Unblock-File { $script:Steps += 'unblock' }
        Mock Expand-CaderZip { $script:Steps += 'expand'; Expand-Archive -LiteralPath $Zip -DestinationPath $Destination }

        Invoke-Install | Out-Null

        $script:Steps | Should -Be @('unblock', 'expand')
    }

    It 'refuses while Cader runs from the folder, downloading nothing' {
        New-FixtureInstall $script:LocalAppData -Version '0.21.1' | Out-Null
        Mock Get-CaderProcess { @([pscustomobject]@{ Id = 4242 }) }

        { Invoke-Install } | Should -Throw '*4242*quit Cader and run this again*'
        Should -Invoke Get-CaderRelease -Times 0 -Exactly
        Should -Invoke Save-CaderZip -Times 0 -Exactly
    }

    It 'adds the PATH entry only once, when an entry <Entry> names the folder already' -ForEach @(
        @{ Entry = 'with a trailing backslash'; Spelling = { "$script:Folder\" } }
        @{ Entry = 'in another case'; Spelling = { $script:Folder.ToUpperInvariant() } }
    ) {
        $script:UserPath = "C:\Windows\System32;$(& $Spelling)"
        $before = $script:UserPath

        $output = Invoke-Install

        $script:UserPath | Should -Be $before
        Should -Invoke Set-CaderUserPath -Times 0 -Exactly
        $output | Should -Not -Match 'PATH'
    }

    It 'keeps unexpanded entries as they are' {
        Invoke-Install | Out-Null

        $script:UserPath.Split(';') | Should -Contain '%USERPROFILE%\bin'
    }

    It 'never calls exit, so a failure inside iex leaves the window open' {
        $ast = [Management.Automation.Language.Parser]::ParseFile((Resolve-Path $script:InstallScript).Path, [ref]$null, [ref]$null)

        $ast.FindAll({ param($node) $node -is [Management.Automation.Language.ExitStatementAst] }, $true) | Should -BeNullOrEmpty
        Mock Get-CaderRelease { throw 'GitHub lists no stable release of Cader yet.' }
        { Invoke-Install } | Should -Throw '*no stable release*'
    }

    It 'changes nothing in Constrained Language Mode and names the release page' {
        Mock Get-CaderLanguageMode { 'ConstrainedLanguage' }

        { Invoke-Install } | Should -Throw '*https://github.com/Source191/cader/releases*'
        Should -Invoke Get-CaderRelease -Times 0 -Exactly
        $script:Folder | Should -Not -Exist
    }

    It 'warns when another Cader comes first on the PATH' {
        Mock Find-CaderOnPath { 'C:\Users\me\AppData\Local\Microsoft\WinGet\Links\cader.exe' }

        $output = Invoke-Install

        $output | Should -Match ([regex]::Escape('C:\Users\me\AppData\Local\Microsoft\WinGet\Links\cader.exe'))
    }

    It 'installs the newest release including previews with -Prerelease and records the preview channel' {
        $script:Release = New-FixtureRelease -Root $TestDrive -Version '0.23.0-preview.2' -Prerelease

        Invoke-Install -Prerelease | Out-Null

        Should -Invoke Get-CaderRelease -Times 1 -Exactly -ParameterFilter { $Prerelease }
        (Get-Content (Join-Path $script:Folder 'cader.exe')) | Should -Be '0.23.0-preview.2 win-x64'
        (Get-Content (Join-Path $script:Folder 'update-channel.txt')).Trim() | Should -Be 'preview'
    }

    It 'returns a preview install to the stable channel without -Prerelease' {
        New-FixtureInstall $script:LocalAppData -Version '0.23.0-preview.2' -Channel 'preview' | Out-Null

        Invoke-Install | Out-Null

        Should -Invoke Get-CaderRelease -Times 1 -Exactly -ParameterFilter { -not $Prerelease }
        (Get-Content (Join-Path $script:Folder 'update-channel.txt')).Trim() | Should -Be 'stable'
    }

    It 'adds the Windows Terminal profiles on a first install, Yes unless the answer is no, and says to restart Terminal' {
        $output = Invoke-Install

        Should -Invoke Read-CaderAnswer -Times 1 -Exactly -ParameterFilter { $Prompt -eq 'Add the Cader profiles and the bell? [Y/n]' }
        Should -Invoke Invoke-CaderSetupTerminal -Times 1 -Exactly -ParameterFilter { $Executable -eq (Join-Path $script:Folder 'cader.exe') }
        $output | Should -Match 'Restart Windows Terminal'
    }

    It 'adds no profiles when the answer is no, saying how to add them later' {
        Mock Read-CaderAnswer { 'n' }

        $output = Invoke-Install

        Should -Invoke Invoke-CaderSetupTerminal -Times 0
        $output | Should -Match 'cader setup-terminal'
    }

    It 'asks nothing and adds no profiles with no one to answer, saying how to add them' {
        Mock Test-CaderInteractive { $false }

        $output = Invoke-Install

        Should -Invoke Read-CaderAnswer -Times 0
        Should -Invoke Invoke-CaderSetupTerminal -Times 0
        $output | Should -Match 'cader setup-terminal'
    }

    It 'leaves the profiles alone on an update, so a removal or a chosen sound stays' {
        New-FixtureInstall $script:LocalAppData -Version '0.21.1' | Out-Null

        Invoke-Install | Out-Null

        Should -Invoke Read-CaderAnswer -Times 0
        Should -Invoke Invoke-CaderSetupTerminal -Times 0
    }

    It 'leaves the profiles alone when another copy already set them up' {
        $fragment = Join-Path $script:LocalAppData 'Microsoft\Windows Terminal\Fragments\Cader'
        New-Item -ItemType Directory -Path $fragment -Force | Out-Null
        Set-Content -LiteralPath (Join-Path $fragment 'cader.json') -Value '{ "profiles": [] }'

        Invoke-Install | Out-Null

        Should -Invoke Invoke-CaderSetupTerminal -Times 0
    }

    It 'says how to add the profiles when setup fails, and still installs' {
        Mock Invoke-CaderSetupTerminal { 1 }

        $output = Invoke-Install

        $output | Should -Match 'failed \(exit code 1\)'
        $output | Should -Match 'cader setup-terminal'
        (Get-Content (Join-Path $script:Folder 'cader.exe')) | Should -Be '0.22.0 win-x64'
    }
}

Describe 'ConvertTo-CaderReleaseVersion' {
    It 'reads nothing from <Tag>, as ReleaseVersion refuses it' -TestCases @(
        @{ Tag = 'v0.27.0-01' }
        @{ Tag = 'v01.2.3' }
        @{ Tag = 'nightly' }
        @{ Tag = 'v1.2' }
        @{ Tag = 'v1.2.3.4' }
        @{ Tag = 'v1.2.3-' }
        @{ Tag = 'v1.2.3-alpha..1' }
        @{ Tag = 'v-1.2.3' }
        @{ Tag = 'v1. 2.3' }
    ) {
        ConvertTo-CaderReleaseVersion $Tag | Should -BeNullOrEmpty
    }

    It 'reads a zero and a prerelease with a hyphen in it' {
        $version = ConvertTo-CaderReleaseVersion 'v0.27.0-preview-x.0+build.7'

        $version.Core | Should -Be ([version]'0.27.0')
        $version.Prerelease | Should -Be @('preview-x', '0')
    }
}

Describe 'Compare-CaderReleaseVersion' {
    It 'ranks <Left> above <Right>' -TestCases @(
        @{ Left = '0.27.0-preview.15'; Right = 'v0.27.0-preview.9' }
        @{ Left = '0.27.0'; Right = '0.27.0-preview.15' }
        @{ Left = '0.10.0'; Right = '0.9.0' }
        @{ Left = '1.0.0-rc.1'; Right = '1.0.0-2' }
        @{ Left = '1.0.0-alpha.1'; Right = '1.0.0-alpha' }
        @{ Left = '1.0.0-beta'; Right = '1.0.0-alpha.9' }
    ) {
        Compare-CaderReleaseVersion -Left $Left -Right $Right | Should -Be 1
        Compare-CaderReleaseVersion -Left $Right -Right $Left | Should -Be -1
    }

    It 'ranks a version equal to itself, ignoring the v and build metadata' {
        Compare-CaderReleaseVersion -Left 'v0.22.0+abc' -Right '0.22.0' | Should -Be 0
    }
}

Describe 'Get-CaderRelease' {
    It 'takes the highest version that is not a draft with -Prerelease, whatever order GitHub lists them in' {
        Mock Invoke-CaderGitHub {
            , @(
                [pscustomobject]@{ tag_name = 'v0.27.0-preview.9'; draft = $false; prerelease = $true; assets = @() }
                [pscustomobject]@{ tag_name = 'v0.27.0-preview.3'; draft = $false; prerelease = $true; assets = @() }
                [pscustomobject]@{ tag_name = 'v0.27.0-preview.16'; draft = $true; prerelease = $true; assets = @() }
                [pscustomobject]@{ tag_name = 'v0.27.0-preview.15'; draft = $false; prerelease = $true; assets = @() }
                [pscustomobject]@{ tag_name = 'v0.27.0-preview.10'; draft = $false; prerelease = $true; assets = @() }
                [pscustomobject]@{ tag_name = 'v0.26.0'; draft = $false; prerelease = $false; assets = @() }
            )
        }

        (Get-CaderRelease -Prerelease).tag_name | Should -Be 'v0.27.0-preview.15'
        Should -Invoke Invoke-CaderGitHub -ParameterFilter { $Path -eq 'releases?per_page=100' }
    }

    It 'skips a tag that is not a version' {
        Mock Invoke-CaderGitHub {
            , @(
                [pscustomobject]@{ tag_name = 'nightly'; draft = $false; prerelease = $true; assets = @() }
                [pscustomobject]@{ tag_name = 'v0.22.0'; draft = $false; prerelease = $false; assets = @() }
            )
        }

        (Get-CaderRelease -Prerelease).tag_name | Should -Be 'v0.22.0'
    }

    It 'says GitHub lists no release when none is readable' {
        Mock Invoke-CaderGitHub {
            , @(
                [pscustomobject]@{ tag_name = 'nightly'; draft = $false; prerelease = $true; assets = @() }
                [pscustomobject]@{ tag_name = 'v0.23.0'; draft = $true; prerelease = $false; assets = @() }
            )
        }

        { Get-CaderRelease -Prerelease } | Should -Throw 'GitHub lists no release of Cader yet*'
    }

    It 'asks for the latest stable release otherwise' {
        Mock Invoke-CaderGitHub { [pscustomobject]@{ tag_name = 'v0.22.0'; draft = $false; prerelease = $false; assets = @() } }

        (Get-CaderRelease).tag_name | Should -Be 'v0.22.0'
        Should -Invoke Invoke-CaderGitHub -ParameterFilter { $Path -eq 'releases/latest' }
    }
}

Describe 'The user PATH in the registry' {
    BeforeEach {
        $script:Key = 'TestRegistry:\Environment'
        New-Item -Path $script:Key -Force | Out-Null
        New-ItemProperty -Path $script:Key -Name Path -Value '%USERPROFILE%\bin;C:\tools' -PropertyType ExpandString -Force | Out-Null
    }

    It 'reads the PATH raw, its variables unexpanded' {
        Get-CaderUserPath -Key $script:Key | Should -Be '%USERPROFILE%\bin;C:\tools'
    }

    It 'writes it back as an expandable string' {
        Set-CaderUserPath -Value '%USERPROFILE%\bin;C:\tools;C:\Users\me\AppData\Local\Programs\Cader' -Key $script:Key

        $item = Get-Item -LiteralPath $script:Key
        $item.GetValueKind('Path') | Should -Be ([Microsoft.Win32.RegistryValueKind]::ExpandString)
        $item.GetValue('Path', '', 'DoNotExpandEnvironmentNames') | Should -Be '%USERPROFILE%\bin;C:\tools;C:\Users\me\AppData\Local\Programs\Cader'
    }
}

Describe 'Get-CaderNativeArchitecture' {
    It 'answers x64 or arm64 for this machine' {
        Get-CaderNativeArchitecture | Should -BeIn @('x64', 'arm64')
    }
}

Describe 'install.ps1 under Windows PowerShell 5.1' {
    It 'installs a local zip and uninstalls it' -Skip:(-not (Test-Path "$env:SystemRoot\System32\WindowsPowerShell\v1.0\powershell.exe")) {
        $localAppData = New-FixtureFolder $TestDrive
        $harness = Join-Path $PSScriptRoot 'fixtures\Install-Under51.ps1'

        $output = & "$env:SystemRoot\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -ExecutionPolicy Bypass -File $harness -Script (Resolve-Path $script:InstallScript).Path -LocalAppData $localAppData 2>&1 | Out-String

        $LASTEXITCODE | Should -Be 0 -Because $output
        $output | Should -Match 'Installed Cader 0\.22\.0 \(win-x64\)'
        $output | Should -Match 'Removed Cader from'
    }
}

Describe 'Prerequisites' {
    BeforeEach {
        $script:Winget = 'C:\Users\me\AppData\Local\Microsoft\WindowsApps\winget.exe'
        Mock Test-CaderWindowsTerminal { $true }
        Mock Test-CaderPowerShell7 { $true }
        Mock Test-CaderGit { $true }
        Mock Get-CaderClaudeCodeVersion { '2.1.312' }
        Mock Find-CaderWinget { $script:Winget }
        Mock Test-CaderInteractive { $true }
        Mock Read-CaderAnswer { 'y' }
        Mock Invoke-CaderWinget { 0 }
        Mock Install-CaderClaudeCode { 0 }
        Mock Update-CaderSessionPath { }
    }

    It 'asks nothing when nothing is missing' {
        Invoke-CaderPrerequisites 6>&1 | Out-Null

        Should -Invoke Read-CaderAnswer -Times 0 -Exactly
    }

    It 'lists what is missing and asks once' {
        Mock Test-CaderGit { $false }
        Mock Get-CaderClaudeCodeVersion { $null }

        $output = Invoke-CaderPrerequisites 6>&1 | Out-String

        $output | Should -Match 'git'
        $output | Should -Match 'Claude Code'
        Should -Invoke Read-CaderAnswer -Times 1 -Exactly
    }

    It 'installs each with winget from the winget source' {
        Mock Test-CaderWindowsTerminal { $false }
        Mock Test-CaderPowerShell7 { $false }
        Mock Test-CaderGit { $false }

        Invoke-CaderPrerequisites 6>&1 | Out-Null

        Should -Invoke Invoke-CaderWinget -Times 1 -Exactly -ParameterFilter { $Winget -eq $script:Winget -and ($Arguments -join ' ') -eq 'install --id Microsoft.WindowsTerminal --exact --source winget --accept-package-agreements --accept-source-agreements' }
        Should -Invoke Invoke-CaderWinget -Times 1 -Exactly -ParameterFilter { ($Arguments -join ' ') -eq 'install --id Microsoft.PowerShell --exact --source winget --accept-package-agreements --accept-source-agreements --scope user' }
        Should -Invoke Invoke-CaderWinget -Times 1 -Exactly -ParameterFilter { ($Arguments -join ' ') -eq 'install --id Git.Git --exact --source winget --accept-package-agreements --accept-source-agreements --scope user' }
        Should -Invoke Update-CaderSessionPath -Times 1 -Exactly
    }

    It 'runs Claude Code''s installer when agreed, in the same prompt' {
        Mock Test-CaderGit { $false }
        Mock Get-CaderClaudeCodeVersion { $null }

        Invoke-CaderPrerequisites 6>&1 | Out-Null

        Should -Invoke Install-CaderClaudeCode -Times 1 -Exactly
        Should -Invoke Read-CaderAnswer -Times 1 -Exactly
    }

    It 'says which installers may ask for an administrator' {
        Mock Test-CaderPowerShell7 { $false }
        Mock Test-CaderGit { $false }
        Mock Get-CaderClaudeCodeVersion { $null }

        $output = Invoke-CaderPrerequisites 6>&1 | Out-String

        $output | Should -Match 'PowerShell 7 and git may ask for an administrator'
    }

    It 'counts an old Claude Code as missing, naming the version found' {
        Mock Get-CaderClaudeCodeVersion { '2.1.300' }

        $output = Invoke-CaderPrerequisites 6>&1 | Out-String

        $output | Should -Match '2\.1\.300 found'
        Should -Invoke Install-CaderClaudeCode -Times 1 -Exactly
    }

    It 'goes on after a failed prerequisite' {
        Mock Test-CaderPowerShell7 { $false }
        Mock Test-CaderGit { $false }
        Mock Invoke-CaderWinget { 1 } -ParameterFilter { $Arguments -contains 'Microsoft.PowerShell' }

        $output = Invoke-CaderPrerequisites 6>&1 | Out-String

        $output | Should -Match 'PowerShell 7 did not install'
        Should -Invoke Invoke-CaderWinget -Times 1 -Exactly -ParameterFilter { $Arguments -contains 'Git.Git' }
    }

    It 'prints what is missing without winget, naming no winget command and asking nothing' {
        Mock Find-CaderWinget { $null }
        Mock Test-CaderGit { $false }

        $output = Invoke-CaderPrerequisites 6>&1 | Out-String

        $output | Should -Match ([regex]::Escape('https://git-scm.com/downloads/win'))
        $output | Should -Not -Match 'winget'
        Should -Invoke Read-CaderAnswer -Times 0 -Exactly
        Should -Invoke Invoke-CaderWinget -Times 0 -Exactly
    }

    It 'prints what is missing when declined' {
        Mock Read-CaderAnswer { 'n' }
        Mock Get-CaderClaudeCodeVersion { $null }

        $output = Invoke-CaderPrerequisites 6>&1 | Out-String

        $output | Should -Match ([regex]::Escape('irm https://claude.ai/install.ps1 | iex'))
        Should -Invoke Install-CaderClaudeCode -Times 0 -Exactly
    }

    It 'asks nothing when the session is not interactive' {
        Mock Test-CaderInteractive { $false }
        Mock Test-CaderGit { $false }

        $output = Invoke-CaderPrerequisites 6>&1 | Out-String

        $output | Should -Match ([regex]::Escape('winget install --id Git.Git --exact --source winget'))
        Should -Invoke Read-CaderAnswer -Times 0 -Exactly
        Should -Invoke Invoke-CaderWinget -Times 0 -Exactly
    }

    It 'installs Cader whatever the answer' -ForEach @(@{ Answer = 'y' }, @{ Answer = 'n' }) {
        $script:LocalAppData = New-FixtureFolder $TestDrive
        $script:Temporary = New-FixtureFolder $TestDrive
        $script:UserPath = ''
        $script:Release = New-FixtureRelease -Root $TestDrive -Version '0.22.0'
        $script:Answer = $Answer
        Mock Read-CaderAnswer { $script:Answer }
        Mock Test-CaderGit { $false }
        Mock Invoke-CaderWinget { 1 }
        Mock Get-CaderOptionalTools { @() }
        Mock Get-CaderRelease { $script:Release }
        Mock Save-CaderZip { Copy-Item -LiteralPath $Url -Destination $Destination }
        Mock Get-CaderTemporaryFolder { $script:Temporary }
        Mock Get-CaderUserPath { $script:UserPath }
        Mock Set-CaderUserPath { $script:UserPath = $Value }
        Mock Send-CaderSettingChange { }
        Mock Add-CaderToSessionPath { }
        Mock Get-CaderProcess { @() }
        Mock Find-CaderOnPath { $null }
        Mock Invoke-CaderSetupTerminal { 0 }

        Invoke-Install -WithPrerequisites | Out-Null

        Join-Path $script:LocalAppData 'Programs\Cader\cader.exe' | Should -Exist
        Should -Invoke Read-CaderAnswer -Times 1 -Exactly -ParameterFilter { $Prompt -notmatch 'Cader profiles' }
    }

    It 'skips the check with -SkipPrerequisites, passed through a scriptblock as the README gives it' {
        Mock Install-Cader { $script:Skipped = [bool]$SkipPrerequisites }
        $script:Skipped = $false

        & ([scriptblock]::Create((Get-Content -LiteralPath $script:InstallScript -Raw))) -SkipPrerequisites

        $script:Skipped | Should -BeTrue
    }
}

Describe 'The Claude Code check' {
    BeforeEach {
        $script:UserHome = New-FixtureFolder $TestDrive
        $script:Native = Join-Path $script:UserHome '.local\bin\claude.exe'
        $script:OnPath = 'C:\Program Files (x86)\WinGet\Links\claude.exe'
        Mock Get-CaderUserHome { $script:UserHome }
        Mock Find-CaderProgram { $script:OnPath } -ParameterFilter { $Name -eq 'claude.exe' }
    }

    It 'reads the native copy before the PATH' {
        New-Item -ItemType File -Path $script:Native -Force | Out-Null
        Mock Invoke-CaderClaudeVersion { '2.1.337 (Claude Code)' } -ParameterFilter { $Path -eq $script:Native }
        Mock Invoke-CaderClaudeVersion { throw 'Access is denied.' } -ParameterFilter { $Path -eq $script:OnPath }

        Get-CaderClaudeCodeVersion | Should -Be '2.1.337'
        Should -Invoke Invoke-CaderClaudeVersion -Times 0 -Exactly -ParameterFilter { $Path -eq $script:OnPath }
    }

    It 'falls back to the PATH when there is no native copy' {
        Mock Invoke-CaderClaudeVersion { '2.1.320 (Claude Code)' } -ParameterFilter { $Path -eq $script:OnPath }

        Get-CaderClaudeCodeVersion | Should -Be '2.1.320'
    }

    It 'answers nothing when there is no copy' {
        Mock Find-CaderProgram { $null } -ParameterFilter { $Name -eq 'claude.exe' }
        Mock Invoke-CaderClaudeVersion { '2.1.320 (Claude Code)' }

        Get-CaderClaudeCodeVersion | Should -BeNullOrEmpty
        Should -Invoke Invoke-CaderClaudeVersion -Times 0 -Exactly
    }

    It 'lists a copy that will not start without stopping' {
        Mock Invoke-CaderClaudeVersion { throw 'Access is denied.' }
        Mock Test-CaderWindowsTerminal { $true }
        Mock Test-CaderPowerShell7 { $true }
        Mock Test-CaderGit { $true }
        Mock Find-CaderWinget { 'C:\Users\me\AppData\Local\Microsoft\WindowsApps\winget.exe' }
        Mock Test-CaderInteractive { $true }
        Mock Read-CaderAnswer { 'y' }
        Mock Install-CaderClaudeCode { 0 }
        Mock Update-CaderSessionPath { }

        $output = Invoke-CaderPrerequisites 6>&1 | Out-String

        $output | Should -Match ([regex]::Escape('Claude Code 2.1.309 or later (C:\Program Files (x86)\WinGet\Links\claude.exe found, but Windows would not start it)'))
        Should -Invoke Install-CaderClaudeCode -Times 1 -Exactly
    }
}

Describe 'The optional pull request tools' {
    BeforeEach {
        $script:Winget = 'C:\Users\me\AppData\Local\Microsoft\WindowsApps\winget.exe'
        $script:Answer = 'y'
        $script:OnPath = @()
        $script:WingetCode = 0
        $script:AzCode = 0
        Mock Find-CaderWinget { $script:Winget }
        Mock Find-CaderProgram { if ($script:OnPath -contains $Name) { "C:\Tools\$Name" } }
        Mock Test-CaderInteractive { $true }
        Mock Read-CaderAnswer { $script:Answer }
        Mock Invoke-CaderWinget { if ($script:WingetCode -eq 0 -and $Arguments -contains 'Microsoft.AzureCLI') { $script:OnPath += 'az.cmd' }; $script:WingetCode }
        Mock Invoke-CaderAzExtension { $script:AzCode }
        Mock Update-CaderSessionPath { }
    }

    It 'asks about each missing one apart, No by default, and installs nothing on <Answer>' -ForEach @(@{ Answer = '' }, @{ Answer = 'n' }) {
        $script:Answer = $Answer

        $output = Invoke-CaderOptionalTools 6>&1 | Out-String

        $output | Should -Match 'GitHub repositories'
        $output | Should -Match 'Azure DevOps repositories'
        $output | Should -Match 'asks for an administrator; sign in afterwards with gh auth login'
        Should -Invoke Read-CaderAnswer -Times 1 -Exactly -ParameterFilter { $Prompt -eq 'Install the GitHub CLI (gh)? [y/N]' }
        Should -Invoke Read-CaderAnswer -Times 1 -Exactly -ParameterFilter { $Prompt -eq 'Install the Azure CLI (az)? [y/N]' }
        Should -Invoke Invoke-CaderWinget -Times 0 -Exactly
    }

    It 'asks nothing about one that is there' {
        $script:OnPath = @('gh.exe', 'az.cmd')

        Invoke-CaderOptionalTools 6>&1 | Out-Null

        Should -Invoke Read-CaderAnswer -Times 0 -Exactly
    }

    It 'installs each from the winget source on a yes, and az''s extension after it' {
        $output = Invoke-CaderOptionalTools 6>&1 | Out-String

        Should -Invoke Invoke-CaderWinget -Times 1 -Exactly -ParameterFilter { $Winget -eq $script:Winget -and ($Arguments -join ' ') -eq 'install --id GitHub.cli --exact --source winget --accept-package-agreements --accept-source-agreements' }
        Should -Invoke Invoke-CaderWinget -Times 1 -Exactly -ParameterFilter { ($Arguments -join ' ') -eq 'install --id Microsoft.AzureCLI --exact --source winget --accept-package-agreements --accept-source-agreements' }
        Should -Invoke Invoke-CaderAzExtension -Times 1 -Exactly -ParameterFilter { $Az -eq 'C:\Tools\az.cmd' }
        $output | Should -Match 'Sign in with: az login'
    }

    It 'says how to install one that failed, and goes on to the next' {
        $script:WingetCode = 1602

        $output = Invoke-CaderOptionalTools 6>&1 | Out-String

        $output | Should -Match 'Installing the GitHub CLI \(gh\) failed \(exit code 1602\)'
        $output | Should -Match 'winget install --id Microsoft\.AzureCLI --exact --source winget'
        $output | Should -Not -Match 'Sign in with'
        Should -Invoke Invoke-CaderAzExtension -Times 0 -Exactly
    }

    It 'says how to add the extension when it was not added' {
        $script:AzCode = 1

        Invoke-CaderOptionalTools 6>&1 | Out-String | Should -Match 'az extension add --name azure-devops'
    }

    It 'asks nothing without <Without>' -ForEach @(@{ Without = 'winget'; Interactive = $true; Found = $null }, @{ Without = 'anyone to answer'; Interactive = $false; Found = 'winget.exe' }) {
        $script:Interactive = $Interactive
        $script:Winget = $Found
        Mock Test-CaderInteractive { $script:Interactive }

        Invoke-CaderOptionalTools 6>&1 | Should -BeNullOrEmpty

        Should -Invoke Read-CaderAnswer -Times 0 -Exactly
    }
}
