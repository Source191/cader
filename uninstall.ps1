<#
.SYNOPSIS
    Removes a Cader that install.ps1 installed in %LOCALAPPDATA%\Programs\Cader, and its user PATH entry.

.DESCRIPTION
    Run it from Windows PowerShell 5.1 or PowerShell 7:

        irm https://github.com/Source191/cader/releases/latest/download/uninstall.ps1 | iex

    It asks once whether to remove your settings and history as well (No unless you answer yes), runs the installed
    cader setup-terminal --remove to take Cader's profiles out of Windows Terminal, then removes the program folder and its
    user PATH entry. It changes nothing while a Cader from that folder runs, and never touches a winget install, the
    local builds of tools\install-local.ps1 or your Claude Code sessions.

.PARAMETER RemoveSettings
    Removes your settings and history in %LOCALAPPDATA%\Cader without asking. Through the one-liner:
    & ([scriptblock]::Create((irm https://github.com/Source191/cader/releases/latest/download/uninstall.ps1))) -RemoveSettings
#>
param(
    [switch] $RemoveSettings
)

# Everything is a function, so a test can dot-source the script and replace what reaches the PATH or another program.
# The script never calls exit: run through iex, that would close the user's window. It stands alone, so the few
# functions it shares with install.ps1 are repeated here.

function Get-CaderLanguageMode { $ExecutionContext.SessionState.LanguageMode.ToString() }

function Assert-CaderFullLanguage {
    $mode = Get-CaderLanguageMode
    if ($mode -ne 'FullLanguage') {
        throw "This PowerShell runs in $mode, so the uninstall script cannot run here and nothing was changed. Remove Cader by hand: delete %LOCALAPPDATA%\Programs\Cader and take it out of your user PATH."
    }
}

function Uninstall-Cader {
    param(
        [switch] $RemoveSettings,
        [string] $LocalAppData
    )

    # Set here, not at the top of the script, so iex leaves the user's own preference as it was.
    $ErrorActionPreference = 'Stop'
    Assert-CaderFullLanguage
    if (-not $LocalAppData) {
        $LocalAppData = [Environment]::GetFolderPath('LocalApplicationData')
    }
    $folder = Join-Path $LocalAppData 'Programs\Cader'
    $settings = Join-Path $LocalAppData 'Cader'

    if (-not (Test-Path -LiteralPath $folder)) {
        Write-Host "Cader is not installed in $folder; nothing to remove."
        return
    }
    Assert-CaderNotRunning -Folder $folder
    $dropSettings = $RemoveSettings -or (Confirm-CaderSettingsRemoval)

    Remove-CaderTerminalProfiles -Executable (Join-Path $folder 'cader.exe')
    Remove-Item -LiteralPath $folder -Recurse -Force
    $fromPath = if (Remove-CaderFromUserPath -Folder $folder) { ' and your PATH' } else { '' }
    Write-Host "Removed Cader from $folder$fromPath." -ForegroundColor Green

    if ($dropSettings) {
        Remove-CaderSettings -Folder $settings
        Write-Host "Removed your settings and history from $settings."
    }
    else {
        Write-Host "Kept your settings and history in $settings."
    }
}

# The cader processes started from the install folder; a running cader.exe locks its own files.
function Get-CaderProcess {
    param([string] $Folder)
    $inside = $Folder.TrimEnd('\') + '\'
    @(Get-Process -Name 'cader' -ErrorAction SilentlyContinue | Where-Object { $_.Path -and $_.Path.StartsWith($inside, [StringComparison]::OrdinalIgnoreCase) })
}

function Assert-CaderNotRunning {
    param([string] $Folder)
    $running = @(Get-CaderProcess -Folder $Folder)
    if ($running.Count -gt 0) {
        $ids = ($running | ForEach-Object { $_.Id }) -join ', '
        throw "Cader is running from $Folder (process $ids), and its files are in use: quit Cader and run this again."
    }
}

function Test-CaderInteractive { [Environment]::UserInteractive -and -not [Console]::IsInputRedirected }

function Read-CaderAnswer {
    param([string] $Prompt)
    Read-Host -Prompt $Prompt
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

# The user PATH as written, %USERPROFILE%-style entries unexpanded; [Environment]::SetEnvironmentVariable would expand them.
function Get-CaderUserPath {
    param([string] $Key = 'HKCU:\Environment')
    (Get-Item -LiteralPath $Key).GetValue('Path', '', 'DoNotExpandEnvironmentNames')
}

function Set-CaderUserPath {
    param([string] $Value, [string] $Key = 'HKCU:\Environment')
    New-ItemProperty -LiteralPath $Key -Name 'Path' -Value $Value -PropertyType ExpandString -Force | Out-Null
}

function Send-CaderSettingChange {
    if (-not ('Cader.Install.Native' -as [type])) {
        Add-Type -Namespace 'Cader.Install' -Name 'Native' -MemberDefinition '[DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr SendMessageTimeout(IntPtr window, uint message, UIntPtr wParam, string lParam, uint flags, uint timeout, out UIntPtr result);'
    }
    $result = [UIntPtr]::Zero
    [void][Cader.Install.Native]::SendMessageTimeout([IntPtr]0xffff, 0x1A, [UIntPtr]::Zero, 'Environment', 2, 5000, [ref]$result)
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
    $files = @('config.json', 'accounts.json', 'update-check.json', 'last-run.json', 'recent.json', 'created.json', 'sessions.json', 'cader.log', 'cader.log.1', 'last-crash.log')
    $folders = @('tabs', 'recent', 'created', 'descriptions')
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
    Uninstall-Cader -RemoveSettings:$RemoveSettings
}
