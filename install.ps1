<#
.SYNOPSIS
    Installs, upgrades or uninstalls Cader in %LOCALAPPDATA%\Programs\Cader, from its GitHub releases.

.DESCRIPTION
    Run it from Windows PowerShell 5.1 or PowerShell 7, with no administrator rights:

        irm https://github.com/Source191/cader/releases/latest/download/install.ps1 | iex

    It first checks for Windows Terminal, PowerShell 7, git and Claude Code 2.1.309 or later and offers, once, to
    install any that is missing, and asks about each of the GitHub and Azure CLIs, which are optional. It then installs
    the newest stable release of Cader for this machine (win-arm64 on Arm when the release has one, win-x64 otherwise),
    checks the download's SHA-256 against the release, and adds the folder to your user PATH once. On a first install it
    offers to run cader setup-terminal, which adds Cader's Windows Terminal profiles and turns on Claude Code's terminal
    bell. Running it again upgrades, and never runs setup. It changes nothing while a Cader from that folder runs.

    Every release attaches this script and carries a copy inside its zip, which Cader's U key runs to update itself.

    Uninstall with -Uninstall:

        & ([scriptblock]::Create((irm https://github.com/Source191/cader/releases/latest/download/install.ps1))) -Uninstall

    It runs the installed cader setup-terminal --remove to take Cader's profiles out of Windows Terminal, then removes the
    program folder and its user PATH entry, and asks once whether to remove your settings and history as well (No unless
    you answer yes). When it finds another copy (a winget package, a local build of tools\install-local.ps1) it lists them
    and asks once whether to remove them all; one that stays keeps the settings, and the profiles that start it. It
    changes nothing while a Cader from any of them runs. It never touches Claude Code, its sessions or its settings, the
    prerequisites, or a copy extracted by hand, which it names.

.PARAMETER SkipPrerequisites
    Installs Cader without checking for or offering the prerequisites and the optional tools. Through the one-liner:
    & ([scriptblock]::Create((irm https://github.com/Source191/cader/releases/latest/download/install.ps1))) -SkipPrerequisites

.PARAMETER Prerelease
    Installs the newest release including previews, and keeps this install on previews when Cader updates itself.
    Running the script again without it returns the install to stable releases.

.PARAMETER Uninstall
    Uninstalls instead of installing.

.PARAMETER RemoveSettings
    With -Uninstall, removes your settings and history in %LOCALAPPDATA%\Cader without asking.

.PARAMETER Everything
    With -Uninstall, removes every copy found, Cader's Windows Terminal profiles and your settings and history, without asking.
#>
[CmdletBinding(DefaultParameterSetName = 'Install')]
param(
    [Parameter(ParameterSetName = 'Install')] [switch] $SkipPrerequisites,
    [Parameter(ParameterSetName = 'Install')] [switch] $Prerelease,
    [Parameter(ParameterSetName = 'Uninstall')] [switch] $Uninstall,
    [Parameter(ParameterSetName = 'Uninstall')] [switch] $RemoveSettings,
    [Parameter(ParameterSetName = 'Uninstall')] [switch] $Everything
)

# Everything is a function, so a test can dot-source the script and replace what reaches GitHub, the PATH or another
# program. The script never calls exit: run through iex, that would close the user's window. A failure is a terminating
# error with a plain sentence, so iex shows it and pwsh -File exits 1.

function Get-CaderReleasePage { 'https://github.com/Source191/cader/releases' }

function Get-CaderLanguageMode { $ExecutionContext.SessionState.LanguageMode.ToString() }

# Constrained Language Mode refuses the .NET calls the script needs, so nothing is started and the error says how to do it by hand.
function Assert-CaderFullLanguage {
    param([string] $ByHand)
    $mode = Get-CaderLanguageMode
    if ($mode -ne 'FullLanguage') {
        throw "This PowerShell runs in $mode, so the script cannot run here and nothing was changed. $ByHand"
    }
}

function Install-Cader {
    param(
        [switch] $SkipPrerequisites,
        [switch] $Prerelease,
        [string] $LocalAppData,
        [string] $ProgramFiles,
        [string] $Architecture
    )

    # Set here, not at the top of the script, so iex leaves the user's own preferences as they were. Windows
    # PowerShell's progress bar slows a large download many times over.
    $ErrorActionPreference = 'Stop'
    $ProgressPreference = 'SilentlyContinue'
    Assert-CaderFullLanguage -ByHand "Install Cader by hand: download the zip for your machine from $(Get-CaderReleasePage), extract it to a folder of your own and add that folder to your PATH."
    if (-not $LocalAppData) {
        $LocalAppData = [Environment]::GetFolderPath('LocalApplicationData')
    }
    if (-not $Architecture) {
        $Architecture = Get-CaderNativeArchitecture
    }
    if (-not $ProgramFiles) {
        $ProgramFiles = [Environment]::GetFolderPath('ProgramFiles')
    }
    $folder = Join-Path $LocalAppData 'Programs\Cader'
    $winget = @(Get-CaderCopies -LocalAppData $LocalAppData -ProgramFiles $ProgramFiles | Where-Object { $_.Kind -eq 'winget' }) | Select-Object -First 1
    if ($winget -and -not (Test-Path -LiteralPath (Join-Path $folder 'cader.exe'))) {
        throw "Cader is already installed as $($winget.Name), and two copies would share one set of settings, so nothing was changed: remove it with $(Get-CaderWingetUninstall) and run this again, or keep it and update it with U."
    }

    if (-not $SkipPrerequisites) {
        Invoke-CaderPrerequisites
        Invoke-CaderOptionalTools
    }
    Assert-CaderNotRunning -Folder $folder
    $release = Get-CaderRelease -Prerelease:$Prerelease
    $asset = Select-CaderAsset -Release $release -Architecture $Architecture
    if ($asset.Emulated) {
        Write-Host "Cader $($asset.Version) has no win-$Architecture build, so the win-x64 build is installed; it runs under emulation."
    }
    $previous = Get-CaderInstalledVersion -Folder $folder
    $channel = if ($Prerelease) { 'preview' } else { 'stable' }

    $zip = Join-Path (Get-CaderTemporaryFolder) ('cader-' + [Guid]::NewGuid().ToString('N') + '.zip')
    try {
        Save-CaderZip -Url $asset.Url -Destination $zip
        Assert-CaderDigest -Path $zip -Digest $asset.Digest
        Unblock-File -LiteralPath $zip
        Install-CaderFolder -Zip $zip -Folder $folder -Channel $channel
    }
    finally {
        if (Test-Path -LiteralPath $zip) {
            Remove-Item -LiteralPath $zip -Force
        }
    }

    $added = Add-CaderToUserPath -Folder $folder
    $replacing = if ($previous) { ", replacing $previous" } else { '' }
    Write-Host "Installed Cader $($asset.Version) ($($asset.Runtime)) in $folder$replacing." -ForegroundColor Green
    if ($added) {
        Write-Host "Added $folder to your user PATH; terminals opened from now on find cader."
    }
    $found = Find-CaderOnPath
    if ($found -and -not [string]::Equals((Split-Path -Parent $found).TrimEnd('\'), $folder.TrimEnd('\'), [StringComparison]::OrdinalIgnoreCase)) {
        Write-Host "Another cader comes first on your PATH: $found. Remove it, or run Cader as $(Join-Path $folder 'cader.exe')." -ForegroundColor Yellow
    }
    if ($winget) {
        Write-Host "Cader is installed as $($winget.Name) too, and both copies share the same settings and Windows Terminal profiles. Remove it with: $(Get-CaderWingetUninstall)" -ForegroundColor Yellow
    }
    # Only on a first install with no profiles yet: an update must not bring back profiles the user removed or replace
    # the sounds they chose.
    if (-not $previous -and -not (Get-CaderProfileExecutable -LocalAppData $LocalAppData)) {
        Add-CaderTerminalProfiles -Executable (Join-Path $folder 'cader.exe')
    }
    Write-Host 'Start it with cader in Windows Terminal.'
}

# Asks once, Yes unless the answer is no, because setup also changes one of Claude Code's own settings; asks nothing
# with no one to answer.
function Add-CaderTerminalProfiles {
    param([string] $Executable)
    $later = 'Add them later with: cader setup-terminal'
    if (-not (Test-CaderInteractive)) {
        Write-Host "Cader's Windows Terminal profiles were not added. $later"
        return
    }
    Write-Host @"
Cader adds two Windows Terminal profiles, Cader and Cader session, each with its own bell and icon, and turns on
Claude Code's terminal bell, so you hear when a session needs you.
"@
    if ((Read-CaderAnswer -Prompt 'Add the Cader profiles and the bell? [Y/n]') -match '^\s*(n|no)\s*$') {
        Write-Host $later
        return
    }
    $code = Invoke-CaderSetupTerminal -Executable $Executable
    if ($code -ne 0) {
        Write-Host "cader setup-terminal failed (exit code $code), so the profiles may not have been added. $later" -ForegroundColor Yellow
        return
    }
    Write-Host 'Restart Windows Terminal to see the Cader profiles in its new-tab menu.'
}

function Invoke-CaderSetupTerminal {
    param([string] $Executable)
    try {
        & $Executable setup-terminal --yes | Out-Host
        $LASTEXITCODE
    }
    catch {
        -1
    }
}

# The machine's own architecture, from the registry: an x64 PowerShell under emulation on Arm answers x64 for its own
# process, but the system's PROCESSOR_ARCHITECTURE stays ARM64.
function Get-CaderNativeArchitecture {
    $environment = Get-ItemProperty -LiteralPath 'HKLM:\SYSTEM\CurrentControlSet\Control\Session Manager\Environment' -Name 'PROCESSOR_ARCHITECTURE'
    if ($environment.PROCESSOR_ARCHITECTURE -eq 'ARM64') { 'arm64' } else { 'x64' }
}

function Get-CaderTemporaryFolder { [IO.Path]::GetTempPath() }

# The cader processes started from the install folder; a running cader.exe locks its own files.
function Get-CaderProcess {
    param([string] $Folder)
    $inside = $Folder.TrimEnd('\') + '\'
    @(Get-Process -Name 'cader' -ErrorAction SilentlyContinue | Where-Object { $_.Path -and $_.Path.StartsWith($inside, [StringComparison]::OrdinalIgnoreCase) })
}

# Never ends a Cader: the console is the user's, and the update tab has already waited for its own.
function Assert-CaderNotRunning {
    param([string] $Folder)
    $running = @(Get-CaderProcess -Folder $Folder)
    if ($running.Count -gt 0) {
        $ids = ($running | ForEach-Object { $_.Id }) -join ', '
        throw "Cader is running from $Folder (process $ids), and its files are in use: quit Cader and run this again."
    }
}

# One anonymous request to GitHub's releases API, which needs a User-Agent. Windows PowerShell 5.1 may not offer TLS 1.2 by default.
function Invoke-CaderGitHub {
    param([string] $Path)
    [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
    $headers = @{ 'User-Agent' = 'Cader-install-script'; 'Accept' = 'application/vnd.github+json' }
    try {
        Invoke-RestMethod -Uri "https://api.github.com/repos/Source191/cader/$Path" -Headers $headers -UseBasicParsing
    }
    catch {
        $status = 0
        if ($_.Exception.Response) {
            $status = [int]$_.Exception.Response.StatusCode
        }
        if ($status -eq 404) {
            throw "GitHub lists no stable release of Cader yet: see $(Get-CaderReleasePage)."
        }
        if ($status -eq 403 -or $status -eq 429) {
            throw "GitHub refused the request, most likely its hourly limit for anonymous requests: try again later, or download Cader from $(Get-CaderReleasePage)."
        }
        throw "Could not read Cader's releases from GitHub ($($_.Exception.Message)): try again, or download Cader from $(Get-CaderReleasePage)."
    }
}

# The latest stable release, or with -Prerelease the highest version among releases that are not drafts. GitHub's list
# is not in version order (docs\verified-facts\installing.md), so each tag is compared, from GitHub's largest page.
function Get-CaderRelease {
    param([switch] $Prerelease)
    if (-not $Prerelease) {
        return Invoke-CaderGitHub -Path 'releases/latest'
    }

    # Windows PowerShell 5.1 writes a JSON array as one object; the pipeline unrolls it on both editions.
    $releases = @(Invoke-CaderGitHub -Path 'releases?per_page=100' | ForEach-Object { $_ })
    $newest = $null
    foreach ($release in $releases) {
        if ($release.draft -or -not (ConvertTo-CaderReleaseVersion ([string]$release.tag_name))) {
            continue
        }
        if (-not $newest -or (Compare-CaderReleaseVersion $release.tag_name $newest.tag_name) -gt 0) {
            $newest = $release
        }
    }
    if (-not $newest) {
        throw "GitHub lists no release of Cader yet: see $(Get-CaderReleasePage)."
    }
    $newest
}

# A release tag as its core [version] and prerelease identifiers, or nothing for a tag that is not a version, read as
# Cader's ReleaseVersion.TryParse reads one: the leading v and any build metadata dropped, three numbers, and each
# prerelease identifier not empty, a numeric one with no leading zero.
function ConvertTo-CaderReleaseVersion {
    param([string] $Tag)
    if ($Tag.StartsWith('v', [StringComparison]::Ordinal)) {
        $Tag = $Tag.Substring(1)
    }
    $parts = $Tag.Split('+')[0].Trim().Split([char[]]'-', 2)
    $core = $parts[0].Split('.')
    $numbers = @($core | ForEach-Object { ConvertTo-CaderNumber $_ })
    if ($core.Count -ne 3 -or $numbers.Count -ne 3) {
        return $null
    }
    $prerelease = [string[]]@()
    if ($parts.Count -eq 2) {
        $prerelease = $parts[1].Split('.')
        foreach ($identifier in $prerelease) {
            if ($identifier.Length -eq 0 -or ((Test-CaderDigits $identifier) -and -not (Test-CaderNoLeadingZero $identifier))) {
                return $null
            }
        }
    }
    [pscustomobject]@{ Core = [version]::new($numbers[0], $numbers[1], $numbers[2]); Prerelease = $prerelease }
}

# Digits only with no leading zero, as ReleaseVersion reads a number (NumberStyles.None refuses a sign, spaces and an
# empty text): the number, or no output at all, so a pipeline collects only the numbers read.
function ConvertTo-CaderNumber {
    param([string] $Text)
    $number = 0
    if ((Test-CaderNoLeadingZero $Text) -and [int]::TryParse($Text, [Globalization.NumberStyles]::None, [Globalization.CultureInfo]::InvariantCulture, [ref]$number)) {
        $number
    }
}

function Test-CaderDigits {
    param([string] $Text)
    $Text.Length -gt 0 -and $Text.Trim([char[]]'0123456789').Length -eq 0
}

function Test-CaderNoLeadingZero {
    param([string] $Text)
    $Text -eq '0' -or -not $Text.StartsWith('0', [StringComparison]::Ordinal)
}

# Semantic Versioning 2.0 precedence of two release tags, as Cader's ReleaseVersion ranks them: -1, 0 or 1. The core
# ranks first; then a release ranks above its prereleases, whose identifiers rank in turn: numbers by value, a number
# below text, text by ordinal, and a shorter list below a longer one that starts the same.
function Compare-CaderReleaseVersion {
    param([string] $Left, [string] $Right)
    $first = ConvertTo-CaderReleaseVersion $Left
    $second = ConvertTo-CaderReleaseVersion $Right
    if (-not $first -or -not $second) {
        throw "Not a release version: $Left, $Right."
    }
    $core = $first.Core.CompareTo($second.Core)
    if ($core -ne 0) {
        return [Math]::Sign($core)
    }
    if ($first.Prerelease.Count -eq 0 -or $second.Prerelease.Count -eq 0) {
        return [Math]::Sign($second.Prerelease.Count - $first.Prerelease.Count)
    }
    $shorter = [Math]::Min($first.Prerelease.Count, $second.Prerelease.Count)
    for ($index = 0; $index -lt $shorter; $index++) {
        $order = Compare-CaderIdentifier $first.Prerelease[$index] $second.Prerelease[$index]
        if ($order -ne 0) {
            return $order
        }
    }
    [Math]::Sign($first.Prerelease.Count - $second.Prerelease.Count)
}

function Compare-CaderIdentifier {
    param([string] $Left, [string] $Right)
    $leftNumber = Test-CaderDigits $Left
    $rightNumber = Test-CaderDigits $Right
    if ($leftNumber -and $rightNumber) {
        return [Math]::Sign(([decimal]$Left).CompareTo([decimal]$Right))
    }
    if ($leftNumber -ne $rightNumber) {
        return $(if ($leftNumber) { -1 } else { 1 })
    }
    [Math]::Sign([string]::CompareOrdinal($Left, $Right))
}

# The release's zip for the machine: win-arm64 on Arm when there is one, else win-x64, which runs under emulation there.
function Select-CaderAsset {
    param($Release, [string] $Architecture)
    $version = ([string]$Release.tag_name) -replace '^v', ''
    $runtimes = if ($Architecture -eq 'arm64') { @('win-arm64', 'win-x64') } else { @('win-x64') }
    foreach ($runtime in $runtimes) {
        $asset = @($Release.assets) | Where-Object { $_.name -eq "cader_$($version)_$runtime.zip" } | Select-Object -First 1
        if ($asset) {
            return [pscustomobject]@{
                Version  = $version
                Runtime  = $runtime
                Url      = [string]$asset.browser_download_url
                Digest   = [string]$asset.digest
                Emulated = ($runtime -ne "win-$Architecture")
            }
        }
    }
    throw "Cader $version has no zip for this machine ($Architecture): see $(Get-CaderReleasePage)."
}

function Save-CaderZip {
    param([string] $Url, [string] $Destination)
    try {
        Invoke-WebRequest -Uri $Url -OutFile $Destination -UseBasicParsing -Headers @{ 'User-Agent' = 'Cader-install-script' }
    }
    catch {
        throw "Could not download $Url ($($_.Exception.Message)): nothing was changed. Try again, or download Cader from $(Get-CaderReleasePage)."
    }
}

# GitHub gives each release asset's SHA-256 as sha256:<hex>; without one there is nothing to check the download against.
function Assert-CaderDigest {
    param([string] $Path, [string] $Digest)
    if ($Digest -notmatch '^sha256:([0-9a-fA-F]{64})$') {
        throw "The release gives no SHA-256 to check the download against, so nothing was changed: download Cader from $(Get-CaderReleasePage)."
    }
    $expected = $Matches[1]
    $actual = (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash
    if (-not [string]::Equals($actual, $expected, [StringComparison]::OrdinalIgnoreCase)) {
        throw "The download's SHA-256 does not match the release's, so nothing was changed: try again, or download Cader from $(Get-CaderReleasePage)."
    }
}

function Get-CaderVersion {
    param([string] $Path)
    (Get-Item -LiteralPath $Path).VersionInfo.ProductVersion
}

function Get-CaderInstalledVersion {
    param([string] $Folder)
    $executable = Join-Path $Folder 'cader.exe'
    if (Test-Path -LiteralPath $executable) {
        Get-CaderVersion -Path $executable
    }
}

function Expand-CaderZip {
    param([string] $Zip, [string] $Destination)
    Expand-Archive -LiteralPath $Zip -DestinationPath $Destination -Force
}

function Remove-CaderFolder {
    param([string] $Path)
    if (Test-Path -LiteralPath $Path) {
        Remove-Item -LiteralPath $Path -Recurse -Force
    }
}

# Expands beside the install folder, then swaps the folders, so a failed expansion leaves the old copy working and no
# file of the old copy survives. The channel marker tells Cader whether its updates follow previews.
function Install-CaderFolder {
    param([string] $Zip, [string] $Folder, [string] $Channel)
    $name = Split-Path -Leaf $Folder
    $staging = "$Folder.new"
    $old = "$Folder.old"
    Remove-CaderFolder $staging
    Remove-CaderFolder $old
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $Folder) | Out-Null
    try {
        Expand-CaderZip -Zip $Zip -Destination $staging
        if (-not (Test-Path -LiteralPath (Join-Path $staging 'cader.exe'))) {
            throw "The download holds no cader.exe, so nothing was changed: download Cader from $(Get-CaderReleasePage)."
        }
        Set-Content -LiteralPath (Join-Path $staging 'update-channel.txt') -Value $Channel -Encoding Ascii
        if (Test-Path -LiteralPath $Folder) {
            Rename-Item -LiteralPath $Folder -NewName (Split-Path -Leaf $old)
        }
        try {
            Rename-Item -LiteralPath $staging -NewName $name
        }
        catch {
            if (Test-Path -LiteralPath $old) {
                Rename-Item -LiteralPath $old -NewName $name
            }
            throw
        }
        Remove-CaderFolder $old
    }
    finally {
        Remove-CaderFolder $staging
    }
}

# The user PATH as written, %USERPROFILE%-style entries unexpanded; [Environment]::SetEnvironmentVariable would expand them.
function Get-CaderUserPath {
    param([string] $Key = 'HKCU:\Environment')
    (Get-Item -LiteralPath $Key).GetValue('Path', '', 'DoNotExpandEnvironmentNames')
}

function Set-CaderUserPath {
    param([string] $Value, [string] $Key = 'HKCU:\Environment')
    New-ItemProperty -LiteralPath $Key -Name 'Path' -Value $Value -PropertyType ExpandString -Force | Out-Null
}

# Tells Explorer, and so every program started from now on, that the environment changed.
function Send-CaderSettingChange {
    if (-not ('Cader.Install.Native' -as [type])) {
        Add-Type -Namespace 'Cader.Install' -Name 'Native' -MemberDefinition '[DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr SendMessageTimeout(IntPtr window, uint message, UIntPtr wParam, string lParam, uint flags, uint timeout, out UIntPtr result);'
    }
    $result = [UIntPtr]::Zero
    [void][Cader.Install.Native]::SendMessageTimeout([IntPtr]0xffff, 0x1A, [UIntPtr]::Zero, 'Environment', 2, 5000, [ref]$result)
}

# Whether a PATH value names the folder: each entry expanded, without a trailing backslash, in any case.
function Test-CaderPathHolds {
    param([string] $PathValue, [string] $Folder)
    $wanted = $Folder.TrimEnd('\')
    foreach ($entry in ([string]$PathValue).Split(';')) {
        $expanded = [Environment]::ExpandEnvironmentVariables($entry.Trim()).TrimEnd('\')
        if ($expanded -and [string]::Equals($expanded, $wanted, [StringComparison]::OrdinalIgnoreCase)) {
            return $true
        }
    }
    $false
}

# So cader runs in this same window.
function Add-CaderToSessionPath {
    param([string] $Folder)
    if (-not (Test-CaderPathHolds -PathValue $env:Path -Folder $Folder)) {
        $env:Path = $env:Path.TrimEnd(';') + ";$Folder"
    }
}

# Adds the folder to the end of the user PATH once, never the machine PATH, keeping every other entry as written.
# Answers whether it added it.
function Add-CaderToUserPath {
    param([string] $Folder)
    $current = [string](Get-CaderUserPath)
    $added = $false
    if (-not (Test-CaderPathHolds -PathValue $current -Folder $Folder)) {
        $value = if ($current.Length -eq 0) { $Folder } elseif ($current.EndsWith(';')) { $current + $Folder } else { "$current;$Folder" }
        Set-CaderUserPath -Value $value
        Send-CaderSettingChange
        $added = $true
    }
    Add-CaderToSessionPath -Folder $Folder
    $added
}

function Find-CaderProgram {
    param([string] $Name)
    $command = Get-Command -Name $Name -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($command) { $command.Source }
}

function Find-CaderOnPath { Find-CaderProgram 'cader.exe' }

function Find-CaderEveryOnPath { @(Get-Command -Name 'cader.exe' -CommandType Application -All -ErrorAction SilentlyContinue | ForEach-Object { $_.Source }) }

function Find-CaderWinget { Find-CaderProgram 'winget.exe' }

function Test-CaderWindowsTerminal {
    if (Find-CaderProgram 'wt.exe') {
        return $true
    }
    try {
        [bool](Get-AppxPackage -Name 'Microsoft.WindowsTerminal' -ErrorAction Stop)
    }
    catch {
        $false
    }
}

function Test-CaderPowerShell7 {
    [bool](Find-CaderProgram 'pwsh.exe') -or (Test-Path -LiteralPath (Join-Path $env:ProgramFiles 'PowerShell\7\pwsh.exe'))
}

function Test-CaderGit { [bool](Find-CaderProgram 'git.exe') }

function Get-CaderUserHome { $HOME }

function Invoke-CaderClaudeVersion {
    param([string] $Path)
    & $Path --version 2>$null | Out-String
}

# The version claude --version prints for the copy Cader runs, found in Cader's order (ClaudeExecutable.Locate): the
# native installer's folder, then the PATH. A copy that will not start answers its path as NotStarted, so a broken
# install cannot stop this script; no copy answers nothing.
function Get-CaderClaudeCodeVersion {
    $claude = Join-Path (Get-CaderUserHome) '.local\bin\claude.exe'
    if (-not (Test-Path -LiteralPath $claude)) {
        $claude = Find-CaderProgram 'claude.exe'
    }
    if (-not $claude) {
        return $null
    }
    try {
        $printed = Invoke-CaderClaudeVersion -Path $claude
    }
    catch {
        return [pscustomobject]@{ NotStarted = $claude }
    }
    if ($printed -match '(\d+\.\d+\.\d+)') {
        $Matches[1]
    }
}

function Test-CaderInteractive { [Environment]::UserInteractive -and -not [Console]::IsInputRedirected }

function Read-CaderAnswer {
    param([string] $Prompt)
    Read-Host -Prompt $Prompt
}

function Invoke-CaderWinget {
    param([string] $Winget, [string[]] $Arguments)
    & $Winget @Arguments | Out-Host
    $LASTEXITCODE
}

# Claude Code's own installer, the one its documentation gives, in a child Windows PowerShell so its errors cannot stop
# this script; then its folder on the user PATH, as the installer leaves that to the user.
function Install-CaderClaudeCode {
    $powershell = Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe'
    & $powershell -NoProfile -ExecutionPolicy Bypass -Command 'irm https://claude.ai/install.ps1 | iex' | Out-Host
    $code = $LASTEXITCODE
    if ($code -eq 0) {
        [void](Add-CaderToUserPath -Folder (Join-Path $HOME '.local\bin'))
    }
    $code
}

# This session's PATH read again from the machine and user PATH, so what the installers added is found.
function Update-CaderSessionPath {
    $machine = [Environment]::GetEnvironmentVariable('Path', 'Machine')
    $user = [Environment]::GetEnvironmentVariable('Path', 'User')
    $env:Path = (@($machine, $user) | Where-Object { $_ }) -join ';'
}

function New-CaderPrerequisite {
    param([string] $Name, [string] $WingetId, [string] $Scope, [string] $Page, [string] $Command, [string] $Found, [switch] $MayNeedAdministrator)
    [pscustomobject]@{ Name = $Name; WingetId = $WingetId; Scope = $Scope; Page = $Page; Command = $Command; Found = $Found; MayNeedAdministrator = [bool]$MayNeedAdministrator }
}

# What Cader needs that is missing or too old, each with how it is installed.
function Get-CaderPrerequisites {
    if (-not (Test-CaderWindowsTerminal)) {
        New-CaderPrerequisite -Name 'Windows Terminal' -WingetId 'Microsoft.WindowsTerminal' -Page 'https://learn.microsoft.com/windows/terminal/install'
    }
    if (-not (Test-CaderPowerShell7)) {
        New-CaderPrerequisite -Name 'PowerShell 7' -WingetId 'Microsoft.PowerShell' -Scope 'user' -Page 'https://learn.microsoft.com/powershell/scripting/install/installing-powershell-on-windows' -MayNeedAdministrator
    }
    if (-not (Test-CaderGit)) {
        New-CaderPrerequisite -Name 'git' -WingetId 'Git.Git' -Scope 'user' -Page 'https://git-scm.com/downloads/win' -MayNeedAdministrator
    }
    $claude = Get-CaderClaudeCodeVersion
    $parsed = $null
    if ($claude -isnot [string] -or -not [version]::TryParse($claude, [ref]$parsed) -or $parsed -lt [version]'2.1.309') {
        $found = if ($claude -is [string]) { "$claude found" } elseif ($claude) { "$($claude.NotStarted) found, but Windows would not start it" }
        New-CaderPrerequisite -Name 'Claude Code 2.1.309 or later' -Command 'irm https://claude.ai/install.ps1 | iex' -Found $found
    }
}

# How to install one by hand: winget's command when winget is there, else its own page; Claude Code's installer command.
function Format-CaderManualInstall {
    param($Prerequisite, [string] $Winget)
    if ($Prerequisite.Command) {
        return $Prerequisite.Command
    }
    if ($Winget) {
        return "winget install --id $($Prerequisite.WingetId) --exact --source winget"
    }
    $Prerequisite.Page
}

function Install-CaderPrerequisite {
    param($Prerequisite, [string] $Winget)
    if ($Prerequisite.WingetId) {
        $arguments = @('install', '--id', $Prerequisite.WingetId, '--exact', '--source', 'winget', '--accept-package-agreements', '--accept-source-agreements')
        if ($Prerequisite.Scope) {
            $arguments += @('--scope', $Prerequisite.Scope)
        }
        $code = Invoke-CaderWinget -Winget $Winget -Arguments $arguments
    }
    else {
        $code = Install-CaderClaudeCode
    }
    if ($code -eq 0) {
        Write-Host "Installed $($Prerequisite.Name)."
    }
    else {
        Write-Host "$($Prerequisite.Name) did not install (exit code $code); install it yourself: $(Format-CaderManualInstall -Prerequisite $Prerequisite -Winget $Winget)" -ForegroundColor Yellow
    }
}

# Lists what is missing and asks once to install it all; without winget, an answer or a yes, says how to install each
# instead. Cader's own install follows whatever happens here.
function Invoke-CaderPrerequisites {
    $missing = @(Get-CaderPrerequisites)
    if ($missing.Count -eq 0) {
        return
    }

    $winget = Find-CaderWinget
    $list = foreach ($prerequisite in $missing) {
        $found = if ($prerequisite.Found) { " ($($prerequisite.Found))" } else { '' }
        @"

  - $($prerequisite.Name)$found
"@
    }
    Write-Host @"
Cader needs these, which are missing:$(-join $list)
"@

    if ($winget -and (Test-CaderInteractive)) {
        $administrator = @($missing | Where-Object { $_.MayNeedAdministrator } | ForEach-Object { $_.Name })
        if ($administrator.Count -gt 0) {
            Write-Host "The installers of $($administrator -join ' and ') may ask for an administrator; Cader's own install never does."
        }
        $answer = Read-CaderAnswer -Prompt 'Install them now? [Y/n]'
        if ($answer -match '^\s*(y|yes)?\s*$') {
            foreach ($prerequisite in $missing) {
                Install-CaderPrerequisite -Prerequisite $prerequisite -Winget $winget
            }
            Update-CaderSessionPath
            return
        }
    }

    $list = foreach ($prerequisite in $missing) {
        @"

  - $($prerequisite.Name): $(Format-CaderManualInstall -Prerequisite $prerequisite -Winget $winget)
"@
    }
    Write-Host @"
Cader is installed without them; install them yourself:$(-join $list)
"@
}

# The programs Cader reads pull requests through, each for one host and neither needed to run it.
function Get-CaderOptionalTools {
    if (-not (Find-CaderProgram 'gh.exe')) {
        [pscustomobject]@{ Name = 'the GitHub CLI (gh)'; Shows = 'GitHub repositories'; WingetId = 'GitHub.cli'; SignIn = 'gh auth login'; Extension = $false }
    }
    if (-not (Find-CaderProgram 'az.cmd')) {
        [pscustomobject]@{ Name = 'the Azure CLI (az)'; Shows = 'Azure DevOps repositories'; WingetId = 'Microsoft.AzureCLI'; SignIn = 'az login'; Extension = $true }
    }
}

# Asks for each missing one apart, No unless the answer is yes; asks nothing without winget or anyone to answer.
function Invoke-CaderOptionalTools {
    $winget = Find-CaderWinget
    if (-not $winget -or -not (Test-CaderInteractive)) {
        return
    }
    foreach ($tool in @(Get-CaderOptionalTools)) {
        Write-Host @"
Optional: $($tool.Name) shows the pull requests of $($tool.Shows) in Cader.
Its installer asks for an administrator; sign in afterwards with $($tool.SignIn).
"@
        $answer = Read-CaderAnswer -Prompt "Install $($tool.Name)? [y/N]"
        if ($answer -match '^\s*(y|yes)\s*$') {
            Install-CaderOptionalTool -Tool $tool -Winget $winget
        }
    }
}

function Install-CaderOptionalTool {
    param($Tool, [string] $Winget)
    $code = Invoke-CaderWinget -Winget $Winget -Arguments @('install', '--id', $Tool.WingetId, '--exact', '--source', 'winget', '--accept-package-agreements', '--accept-source-agreements')
    if ($code -ne 0) {
        Write-Host "Installing $($Tool.Name) failed (exit code $code); install it yourself: winget install --id $($Tool.WingetId) --exact --source winget" -ForegroundColor Yellow
        return
    }
    Update-CaderSessionPath
    if ($Tool.Extension) {
        $az = Find-CaderProgram 'az.cmd'
        $added = if ($az) { Invoke-CaderAzExtension -Az $az } else { -1 }
        if ($added -ne 0) {
            Write-Host 'Its azure-devops extension was not added; add it yourself: az extension add --name azure-devops' -ForegroundColor Yellow
        }
    }
    Write-Host "Installed $($Tool.Name). Sign in with: $($Tool.SignIn)"
}

# The extension az repos needs.
function Invoke-CaderAzExtension {
    param([string] $Az)
    & $Az extension add --name azure-devops --yes | Out-Host
    $LASTEXITCODE
}

# Installing: above. Uninstalling, with -Uninstall: below.

# The copies of Cader on this machine, each with its kind, its folder and the folders its process may run from: the
# script's, winget's (winget's link to it lies in a Links folder), the local builds of tools\install-local.ps1, and the one
# the PATH finds anywhere else, which was extracted by hand.
function Get-CaderCopies {
    param([string] $LocalAppData, [string] $ProgramFiles)
    $script = Join-Path $LocalAppData 'Programs\Cader'
    if (Test-Path -LiteralPath $script) {
        New-CaderCopy -Kind 'script' -Folder $script
    }
    $links = @()
    foreach ($winget in @((Join-Path $LocalAppData 'Microsoft\WinGet'), (Join-Path $ProgramFiles 'WinGet'))) {
        $link = Join-Path $winget 'Links'
        $links += $link
        $packages = Join-Path $winget 'Packages'
        if (Test-Path -LiteralPath $packages) {
            Get-ChildItem -LiteralPath $packages -Directory -Filter 'Source191.Cader_*' | ForEach-Object { New-CaderCopy -Kind 'winget' -Folder $_.FullName -Link $link }
        }
    }
    $local = Join-Path $LocalAppData 'Cader\local'
    if (Test-Path -LiteralPath (Join-Path $local 'cader.exe')) {
        New-CaderCopy -Kind 'local' -Folder $local
    }
    $known = @($script, $local) + $links
    Find-CaderEveryOnPath |
        ForEach-Object { Split-Path -Parent $_ } |
        Where-Object { $folder = $_; $folder -notmatch '\\WinGet\\Packages\\Source191\.Cader_' -and -not ($known | Where-Object { Test-CaderInside -Path $folder -Folder $_ }) } |
        Select-Object -Unique |
        ForEach-Object { New-CaderCopy -Kind 'hand' -Folder $_ }
}

function New-CaderCopy {
    param([string] $Kind, [string] $Folder, [string] $Link)
    $names = @{ script = 'the install script''s copy'; winget = 'the winget package'; local = 'the local build'; hand = 'a copy extracted by hand' }
    [pscustomobject]@{ Kind = $Kind; Folder = $Folder; Link = $Link; Name = "$($names[$Kind]) in $Folder" }
}

# Whether a path is the folder or lies inside it, in any case.
function Test-CaderInside {
    param([string] $Path, [string] $Folder)
    ($Path.TrimEnd('\') + '\').StartsWith($Folder.TrimEnd('\') + '\', [StringComparison]::OrdinalIgnoreCase)
}

function Get-CaderWingetUninstall { 'winget uninstall --id Source191.Cader --exact --source winget' }

# The program the Cader profile starts, as cader setup-terminal wrote it; nothing when there is no fragment, 'unknown' when
# it cannot be read.
function Get-CaderProfileExecutable {
    param([string] $LocalAppData)
    $fragment = Join-Path $LocalAppData 'Microsoft\Windows Terminal\Fragments\Cader\cader.json'
    if (-not (Test-Path -LiteralPath $fragment)) {
        return $null
    }
    try {
        $read = Get-Content -LiteralPath $fragment -Raw -Encoding UTF8 | ConvertFrom-Json
        $console = @($read.profiles) | Where-Object { $_.name -eq 'Cader' } | Select-Object -First 1
        $command = ([string]$console.commandline).Trim('"')
    }
    catch {
        return 'unknown'
    }
    if ($command) { $command } else { 'unknown' }
}

function Uninstall-Cader {
    param(
        [switch] $RemoveSettings,
        [switch] $Everything,
        [string] $LocalAppData,
        [string] $ProgramFiles
    )

    # Set here, not at the top of the script, so iex leaves the user's own preference as it was.
    $ErrorActionPreference = 'Stop'
    Assert-CaderFullLanguage -ByHand 'Remove Cader by hand: delete %LOCALAPPDATA%\Programs\Cader and take it out of your user PATH.'
    if (-not $LocalAppData) {
        $LocalAppData = [Environment]::GetFolderPath('LocalApplicationData')
    }
    if (-not $ProgramFiles) {
        $ProgramFiles = [Environment]::GetFolderPath('ProgramFiles')
    }
    $folder = Join-Path $LocalAppData 'Programs\Cader'
    $settings = Join-Path $LocalAppData 'Cader'
    $found = @(Get-CaderCopies -LocalAppData $LocalAppData -ProgramFiles $ProgramFiles)
    $copies = @($found | Where-Object { $_.Kind -ne 'hand' })
    $byHand = @($found | Where-Object { $_.Kind -eq 'hand' })

    if ($copies.Count -eq 0 -and -not $Everything) {
        Write-Host "Cader is not installed in $folder; nothing to remove."
        Write-CaderStaying -Copies $byHand
        return
    }
    foreach ($copy in $copies) {
        Assert-CaderNotRunning -Folder $copy.Folder
        if ($copy.Link) {
            Assert-CaderNotRunning -Folder $copy.Link
        }
    }

    $removing = @(Select-CaderRemoval -Copies $copies -Everything:$Everything)
    if ($copies.Count -gt 0 -and $removing.Count -eq 0) {
        Write-Host 'Nothing was removed.'
        return
    }
    $staying = @($copies | Where-Object { $removing -notcontains $_ })
    $dropSettings = $Everything -or $RemoveSettings -or ($staying.Count -eq 0 -and (Confirm-CaderSettingsRemoval))

    if ($removing.Count -gt 0) {
        Remove-CaderProfilesOf -Removing $removing -Staying $staying -LocalAppData $LocalAppData
    }
    # winget's first: what it refuses is known before the rest goes.
    $left = @()
    $wingetCopies = @($removing | Where-Object { $_.Kind -eq 'winget' })
    if ($wingetCopies.Count -gt 0) {
        $left = @(Remove-CaderWingetCopies -Copies $wingetCopies)
    }
    foreach ($copy in $removing | Where-Object { $_.Kind -eq 'script' }) {
        Remove-Item -LiteralPath $copy.Folder -Recurse -Force
        $fromPath = if (Remove-CaderFromUserPath -Folder $copy.Folder) { ' and your PATH' } else { '' }
        Write-Host "Removed Cader from $($copy.Folder)$fromPath." -ForegroundColor Green
    }
    foreach ($copy in $removing | Where-Object { $_.Kind -eq 'local' }) {
        Remove-Item -LiteralPath $copy.Folder -Recurse -Force
        Write-Host "Removed the local build from $($copy.Folder)." -ForegroundColor Green
    }

    if ($dropSettings) {
        Remove-CaderSettings -Folder $settings
        Write-Host "Removed your settings and history from $settings."
    }
    else {
        Write-Host "Kept your settings and history in $settings."
    }
    Write-CaderStaying -Copies ($staying + $left + $byHand)
}

# The copies to remove. The script's alone needs no question; beside others, everything is listed and asked about once, No
# unless the answer is yes, and with no one to answer only the script's goes.
function Select-CaderRemoval {
    param([object[]] $Copies, [switch] $Everything)
    $own = @($Copies | Where-Object { $_.Kind -eq 'script' })
    if ($Everything -or $Copies.Count -eq $own.Count) {
        return $Copies
    }
    if (Test-CaderInteractive) {
        $list = foreach ($copy in $Copies) {
            @"

  - $($copy.Name)
"@
        }
        Write-Host @"
Cader is on this machine as:$(-join $list)
"@
        $answer = Read-CaderAnswer -Prompt 'Remove all of these? [y/N]'
        if ($answer -match '^\s*(y|yes)\s*$') {
            return $Copies
        }
    }
    $own
}

# Windows Terminal's Cader profiles go with the last copy, or with the copy they start; another copy's stay.
function Remove-CaderProfilesOf {
    param([object[]] $Removing, [object[]] $Staying, [string] $LocalAppData)
    if ($Staying.Count -gt 0) {
        $starts = Get-CaderProfileExecutable -LocalAppData $LocalAppData
        if (-not $starts) {
            return
        }
        $own = $Removing | Where-Object { (Test-CaderInside -Path $starts -Folder $_.Folder) -or ($_.Link -and (Test-CaderInside -Path $starts -Folder $_.Link)) }
        if (-not $own) {
            Write-Host "Kept Windows Terminal's Cader profiles, which another copy uses or which could not be read."
            return
        }
    }
    $runs = @($Removing | ForEach-Object { Join-Path $_.Folder 'cader.exe' })
    $executable = $runs | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    if (-not $executable) {
        $executable = $runs[0]
    }
    Remove-CaderTerminalProfiles -Executable $executable
}

# winget removes its own package; answers the copies it left, which the summary names.
function Remove-CaderWingetCopies {
    param([object[]] $Copies)
    $winget = Find-CaderWinget
    $code = -1
    if ($winget) {
        $code = Invoke-CaderWinget -Winget $winget -Arguments @('uninstall', '--id', 'Source191.Cader', '--exact', '--source', 'winget')
    }
    foreach ($copy in $Copies) {
        if ($code -eq 0 -and -not (Test-Path -LiteralPath (Join-Path $copy.Folder 'cader.exe'))) {
            Write-Host "Removed $($copy.Name)." -ForegroundColor Green
        }
        else {
            $why = if ($winget) { "winget did not remove it (exit code $code)" } else { 'winget was not found' }
            Write-Host "$($copy.Name) stays: $why. Remove it with: $(Get-CaderWingetUninstall)" -ForegroundColor Yellow
            $copy
        }
    }
}

# What is still on the machine, so a removal of one copy, or one half done, never reads as all.
function Write-CaderStaying {
    param([object[]] $Copies)
    if ($Copies.Count -eq 0) {
        return
    }
    $list = foreach ($copy in $Copies) {
        @"

  - $($copy.Name)
"@
    }
    Write-Host @"
Still on this machine, using the same settings:$(-join $list)
"@ -ForegroundColor Yellow
}
# Asked once, No unless the answer is yes; with no one to answer, the settings stay.
function Confirm-CaderSettingsRemoval {
    if (-not (Test-CaderInteractive)) {
        return $false
    }
    (Read-CaderAnswer -Prompt 'Also remove your settings and history? [y/N]') -match '^\s*(y|yes)\s*$'
}

function Invoke-CaderSetupTerminalRemove {
    param([string] $Executable)
    try {
        & $Executable setup-terminal --remove --yes | Out-Host
        $LASTEXITCODE
    }
    catch {
        -1
    }
}

# The installed copy takes its own profiles out of Windows Terminal; when it cannot, the uninstall says how to do it by
# hand and carries on.
function Remove-CaderTerminalProfiles {
    param([string] $Executable)
    $byHand = "If you set them up, remove the Cader profiles in Windows Terminal's settings and the folder %LOCALAPPDATA%\Microsoft\Windows Terminal\Fragments\Cader."
    if (-not (Test-Path -LiteralPath $Executable)) {
        Write-Host "$Executable is missing, so Windows Terminal's Cader profiles were not removed. $byHand" -ForegroundColor Yellow
        return
    }
    $code = Invoke-CaderSetupTerminalRemove -Executable $Executable
    if ($code -ne 0) {
        Write-Host "cader setup-terminal --remove failed (exit code $code), so Windows Terminal's Cader profiles may still be there. $byHand" -ForegroundColor Yellow
    }
}

# Takes out every entry naming the folder (expanded, without a trailing backslash, in any case), keeping the others as
# written. Answers whether it took one out.
function Remove-CaderFromUserPath {
    param([string] $Folder)
    $wanted = $Folder.TrimEnd('\')
    $entries = ([string](Get-CaderUserPath)).Split(';')
    $kept = @($entries | Where-Object { -not [string]::Equals([Environment]::ExpandEnvironmentVariables($_.Trim()).TrimEnd('\'), $wanted, [StringComparison]::OrdinalIgnoreCase) })
    if ($kept.Count -eq $entries.Count) {
        return $false
    }
    Set-CaderUserPath -Value ($kept -join ';')
    Send-CaderSettingChange
    $true
}

# Only what Cader writes in its folder: JsonFileStore's files and folders (and those of earlier versions), the diagnostic
# log and its older file, the crash log, and a write's left-over <file>.<guid>.tmp. Never the local builds' folder, nor
# anything else; the folder goes only when nothing is left in it.
function Remove-CaderSettings {
    param([string] $Folder)
    if (-not (Test-Path -LiteralPath $Folder)) {
        return
    }
    $files = @('config.json', 'accounts.json', 'update-check.json', 'last-run.json', 'claude-version.json', 'recent.json', 'created.json', 'sessions.json', 'cader.log', 'cader.log.1', 'last-crash.log')
    $folders = @('tabs', 'recent', 'created', 'session-descriptions', 'descriptions', 'launch-drafts')
    foreach ($name in $files) {
        $file = Join-Path $Folder $name
        if (Test-Path -LiteralPath $file) {
            Remove-Item -LiteralPath $file -Force
        }
        Get-ChildItem -LiteralPath $Folder -Filter "$name.*.tmp" -File -Force | ForEach-Object { Remove-Item -LiteralPath $_.FullName -Force }
    }
    foreach ($name in $folders) {
        $child = Join-Path $Folder $name
        if (Test-Path -LiteralPath $child) {
            Remove-Item -LiteralPath $child -Recurse -Force
        }
    }
    if (-not (Get-ChildItem -LiteralPath $Folder -Force | Select-Object -First 1)) {
        Remove-Item -LiteralPath $Folder -Force
    }
}

if ($MyInvocation.InvocationName -ne '.') {
    if (($RemoveSettings -or $Everything) -and -not $Uninstall) {
        throw '-RemoveSettings and -Everything go with -Uninstall; nothing was changed.'
    }
    if ($Uninstall) {
        Uninstall-Cader -RemoveSettings:$RemoveSettings -Everything:$Everything
    }
    else {
        Install-Cader -SkipPrerequisites:$SkipPrerequisites -Prerelease:$Prerelease
    }
}
