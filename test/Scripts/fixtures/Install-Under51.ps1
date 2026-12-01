# Run by Install.Tests.ps1 under Windows PowerShell 5.1 (powershell.exe -File): dot-sources install.ps1, replaces its
# network, PATH and process functions, installs a fake release's zip into the given folder and uninstalls it, so the script's own
# cmdlets and syntax run on 5.1 without reaching GitHub, the real PATH or a running Cader. Exit code 0 means it did both.
param(
    [Parameter(Mandatory)] [string] $Script,
    [Parameter(Mandatory)] [string] $LocalAppData
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'InstallScriptFixtures.ps1')
. $Script

$root = New-FixtureFolder $LocalAppData
$script:Release = New-FixtureRelease -Root $root -Version '0.22.0'
$script:Temporary = New-FixtureFolder $root
$script:UserPath = '%USERPROFILE%\bin'

function Get-CaderRelease { param([switch] $Prerelease) $script:Release }
function Save-CaderZip { param([string] $Url, [string] $Destination) Copy-Item -LiteralPath $Url -Destination $Destination }
function Get-CaderTemporaryFolder { $script:Temporary }
function Get-CaderUserPath { $script:UserPath }
function Set-CaderUserPath { param([string] $Value) $script:UserPath = $Value }
function Send-CaderSettingChange { }
function Add-CaderToSessionPath { param([string] $Folder) }
function Get-CaderProcess { param([string] $Folder) @() }
function Find-CaderOnPath { $null }
function Find-CaderEveryOnPath { @() }
function Invoke-CaderSetupTerminalRemove { param([string] $Executable) 0 }
function Test-CaderInteractive { $true }
function Read-CaderAnswer { param([string] $Prompt) 'y' }
function Invoke-CaderSetupTerminal { param([string] $Executable) 0 }

try {
    Install-Cader -SkipPrerequisites -LocalAppData $LocalAppData -ProgramFiles $root -Architecture x64
    if ($script:UserPath -ne "%USERPROFILE%\bin;$(Join-Path $LocalAppData 'Programs\Cader')") {
        throw "The user PATH reads $($script:UserPath)."
    }
    if (Get-ChildItem -LiteralPath $script:Temporary) {
        throw 'A temporary file was left behind.'
    }
    if ((Get-Content -LiteralPath (Join-Path $LocalAppData 'Programs\Cader\cader.exe')) -ne '0.22.0 win-x64') {
        throw 'The installed cader.exe is not the zip''s.'
    }

    Uninstall-Cader -RemoveSettings -LocalAppData $LocalAppData -ProgramFiles $root
    if (Test-Path -LiteralPath (Join-Path $LocalAppData 'Programs\Cader')) {
        throw 'The uninstall left the folder.'
    }
    if ($script:UserPath -ne '%USERPROFILE%\bin') {
        throw "After the uninstall the user PATH reads $($script:UserPath)."
    }
}
catch {
    Write-Host "Failed: $($_.Exception.Message)"
    exit 1
}
exit 0
