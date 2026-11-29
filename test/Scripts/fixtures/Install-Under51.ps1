# Run by Install.Tests.ps1 under Windows PowerShell 5.1 (powershell.exe -File): dot-sources install.ps1, replaces its
# network, PATH and process functions, and installs a fake release's zip into the given folder, so the script's own
# cmdlets and syntax run on 5.1 without reaching GitHub, the real PATH or a running Cader. Exit code 0 means it installed.
param(
    [Parameter(Mandatory)] [string] $Script,
    [Parameter(Mandatory)] [string] $LocalAppData
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'InstallScriptFixtures.ps1')
. $Script

$root = New-FixtureFolder $LocalAppData
$script:Release = New-FixtureRelease -Root $root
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

try {
    Install-Cader -SkipPrerequisites -LocalAppData $LocalAppData -Architecture x64
    if ($script:UserPath -ne "%USERPROFILE%\bin;$(Join-Path $LocalAppData 'Programs\Cader')") {
        throw "The user PATH reads $($script:UserPath)."
    }
    if (Get-ChildItem -LiteralPath $script:Temporary) {
        throw 'A temporary file was left behind.'
    }
}
catch {
    Write-Host "Failed: $($_.Exception.Message)"
    exit 1
}
exit 0
