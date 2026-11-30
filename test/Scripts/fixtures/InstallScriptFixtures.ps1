# Shared by Install.Tests.ps1, Uninstall.Tests.ps1 and Install-Under51.ps1: fake releases and folders under a temporary
# root, so no test reaches GitHub, the real %LOCALAPPDATA% or the real PATH. Runs on Windows PowerShell 5.1 as well.

# A new empty folder under $Root.
function New-FixtureFolder([string] $Root) {
    $folder = Join-Path $Root ([guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $folder | Out-Null
    $folder
}

# A release zip as the release job attaches it: cader.exe (text naming the version and runtime, which the tests read
# back), CHANGELOG.md and any extra files, named cader_<version>_<runtime>.zip.
function New-FixtureZip([string] $Root, [string] $Version, [string] $Runtime, [string[]] $Extra = @()) {
    $staging = New-FixtureFolder $Root
    Set-Content -LiteralPath (Join-Path $staging 'cader.exe') -Value "$Version $Runtime"
    Set-Content -LiteralPath (Join-Path $staging 'CHANGELOG.md') -Value "# $Version"
    foreach ($name in $Extra) {
        Set-Content -LiteralPath (Join-Path $staging $name) -Value $name
    }
    $zip = Join-Path (New-FixtureFolder $Root) "cader_$($Version)_$Runtime.zip"
    Compress-Archive -Path (Join-Path $staging '*') -DestinationPath $zip
    $zip
}

# A release as GitHub's API answers it, each asset's download address being its local zip and its digest the zip's SHA-256.
function New-FixtureRelease {
    param(
        [Parameter(Mandatory)] [string] $Root,
        [Parameter(Mandatory)] [string] $Version,
        [string[]] $Runtimes = @('win-x64'),
        [string[]] $Extra = @(),
        [switch] $Draft,
        [switch] $Prerelease
    )
    $assets = foreach ($runtime in $Runtimes) {
        $zip = New-FixtureZip $Root $Version $runtime $Extra
        [pscustomobject]@{
            name                 = Split-Path -Leaf $zip
            browser_download_url = $zip
            digest               = 'sha256:' + (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
        }
    }
    [pscustomobject]@{ tag_name = "v$Version"; draft = [bool]$Draft; prerelease = [bool]$Prerelease; assets = @($assets) }
}

# An installed copy as the install script leaves it: cader.exe naming its version, and the channel marker.
function New-FixtureInstall {
    param(
        [Parameter(Mandatory)] [string] $LocalAppData,
        [Parameter(Mandatory)] [string] $Version,
        [string] $Channel = 'stable',
        [string[]] $Extra = @()
    )
    $folder = Join-Path $LocalAppData 'Programs\Cader'
    New-Item -ItemType Directory -Force -Path $folder | Out-Null
    Set-Content -LiteralPath (Join-Path $folder 'cader.exe') -Value "$Version win-x64"
    Set-Content -LiteralPath (Join-Path $folder 'update-channel.txt') -Value $Channel
    foreach ($name in $Extra) {
        Set-Content -LiteralPath (Join-Path $folder $name) -Value $name
    }
    $folder
}

# A winget package folder as winget extracts it.
function New-FixtureWinget {
    param(
        [Parameter(Mandatory)] [string] $WingetRoot
    )
    $folder = Join-Path $WingetRoot 'Packages\Source191.Cader_Microsoft.Winget.Source_8wekyb3d8bbwe'
    New-Item -ItemType Directory -Force -Path $folder | Out-Null
    Set-Content -LiteralPath (Join-Path $folder 'cader.exe') -Value 'winget'
    $folder
}

# A local build as tools\install-local.ps1 leaves it.
function New-FixtureLocalBuild {
    param([Parameter(Mandatory)] [string] $LocalAppData)
    $folder = Join-Path $LocalAppData 'Cader\local'
    New-Item -ItemType Directory -Force -Path $folder | Out-Null
    Set-Content -LiteralPath (Join-Path $folder 'cader.exe') -Value 'local'
    $folder
}

# Windows Terminal's Cader fragment, its console profile starting the given program.
function New-FixtureFragment {
    param([Parameter(Mandatory)] [string] $LocalAppData, [Parameter(Mandatory)] [string] $Executable)
    $file = Join-Path $LocalAppData 'Microsoft\Windows Terminal\Fragments\Cader\cader.json'
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $file) | Out-Null
    @{ profiles = @(@{ name = 'Cader'; commandline = """$Executable""" }, @{ name = 'Cader session'; commandline = 'pwsh.exe' }) } | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $file
    $file
}
