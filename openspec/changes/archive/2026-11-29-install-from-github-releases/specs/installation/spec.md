## ADDED Requirements

### Requirement: Stable releases install with a script
`install.ps1` at the repository root, run through `irm | iex` from `https://github.com/Source191/cader/releases/latest/download/install.ps1` in Windows PowerShell 5.1 or PowerShell 7 with no administrator rights, SHALL install the newest stable GitHub Release into `%LOCALAPPDATA%\Programs\Cader`, replacing any older copy, add that folder to the user PATH once, never the machine PATH, and say what it installed and where. Running it again SHALL upgrade.

#### Scenario: A first install
- **WHEN** a user with no administrator rights runs the one-liner on an x64 machine and the newest stable release is 0.22.0
- **THEN** `%LOCALAPPDATA%\Programs\Cader` holds the files of `cader_0.22.0_win-x64.zip`, the user PATH ends with that folder once, the machine PATH is unchanged, and the script says it installed Cader 0.22.0 (win-x64) there

#### Scenario: Running it again
- **WHEN** 0.21.1 is installed by the script and the one-liner runs once 0.22.0 is the newest stable release
- **THEN** the folder holds 0.22.0 and no file of 0.21.1 that 0.22.0 does not ship, the user PATH still names the folder once, and the script says it replaced 0.21.1

#### Scenario: Entries the user wrote with variables
- **WHEN** the user PATH holds `%USERPROFILE%\bin` and the script adds its folder
- **THEN** the entry still reads `%USERPROFILE%\bin`, unexpanded

### Requirement: The install script installs previews on request
With `-Prerelease`, the install script SHALL install the newest GitHub Release including prereleases, and SHALL record in the install folder whether it installed with `-Prerelease`, so that the update check and the update key follow the same channel. Without it, the script SHALL record the stable channel.

#### Scenario: Trying a preview
- **WHEN** the owner runs the install script with `-Prerelease` and the newest release is the prerelease 0.23.0-preview.2
- **THEN** 0.23.0-preview.2 is installed and the install folder records the preview channel

#### Scenario: Back to stable releases
- **WHEN** the install script runs without `-Prerelease` over a preview install
- **THEN** the newest stable release is installed and the install folder records the stable channel

### Requirement: The install script picks the build for the machine
The install script SHALL download the zip for the machine's native architecture, or the `win-x64` zip on an Arm machine when the release has no `win-arm64` one, saying so.

#### Scenario: An Arm machine
- **WHEN** the one-liner runs on Windows 11 on Arm and the release carries `cader_0.22.0_win-arm64.zip`
- **THEN** the `win-arm64` build is installed, even from an x64 PowerShell running under emulation

#### Scenario: A release with no Arm build
- **WHEN** the one-liner runs on Windows 11 on Arm and the newest stable release carries only `cader_0.21.1_win-x64.zip`
- **THEN** the `win-x64` build is installed and the script says it will run under emulation

### Requirement: The install script never leaves a broken install
The install script SHALL check the download's SHA-256 against the release's digest when one is given and unblock it before expanding it. It SHALL change nothing, and say why, while a Cader from the install folder runs, when the download or its check fails, or in a restricted PowerShell, and SHALL NOT end the user's PowerShell session when it fails.

#### Scenario: Cader is running
- **WHEN** a Cader started from `%LOCALAPPDATA%\Programs\Cader` is running and the one-liner runs
- **THEN** nothing is downloaded or replaced, the script names the running process and says to quit Cader and run it again, and the PowerShell window stays open

#### Scenario: A failed download
- **WHEN** the download fails or its SHA-256 does not match the release's digest
- **THEN** the installed copy, if any, is unchanged and no temporary file is left

#### Scenario: A restricted PowerShell
- **WHEN** the one-liner runs in Constrained Language Mode
- **THEN** nothing is changed and the script names the release page and the manual steps

### Requirement: The install script offers the missing prerequisites
Before installing Cader, the install script SHALL check for Windows Terminal, PowerShell 7, git and Claude Code 2.1.309 or later, list any missing and ask once whether to install them: the first three with winget, Claude Code with its own installer, naming those that may ask for an administrator. Without winget, an interactive session or a yes, it SHALL say how to install each instead. It SHALL install Cader whatever the answer, and skip the check with `-SkipPrerequisites`.

#### Scenario: git and PowerShell 7 are missing
- **WHEN** the one-liner runs on a machine with winget and Windows Terminal but no git or PowerShell 7, and the user answers yes
- **THEN** the script lists git and PowerShell 7, says their installers may ask for an administrator, runs `winget install --id Git.Git --exact --source winget` and the same for `Microsoft.PowerShell`, then installs Cader

#### Scenario: The user declines
- **WHEN** Claude Code is missing and the user answers no
- **THEN** nothing but Cader is installed, and the script prints Claude Code's install command

#### Scenario: No winget
- **WHEN** git is missing and winget is not on the PATH
- **THEN** the script asks nothing, prints git's install page, and installs Cader

#### Scenario: An old Claude Code
- **WHEN** `claude --version` reads 2.1.300
- **THEN** Claude Code is listed as missing, with the version found

#### Scenario: Skipped
- **WHEN** the script runs with `-SkipPrerequisites`, as the update tab runs it
- **THEN** no prerequisite is checked or asked about

### Requirement: A script install is uninstalled with a script
`uninstall.ps1`, run through `irm | iex` from the latest release's link, SHALL remove Windows Terminal's Cader profiles by running the installed `cader setup-terminal --remove`, then `%LOCALAPPDATA%\Programs\Cader` and every user PATH entry naming it, and say what it removed, or succeed saying nothing is installed. It SHALL change nothing while a Cader from the install folder runs, and SHALL NOT touch a winget install.

#### Scenario: Uninstalling
- **WHEN** Cader is installed by the script and the user runs the uninstall one-liner
- **THEN** the installed `cader setup-terminal --remove` runs first, then the folder and its PATH entry are gone and every other PATH entry is as it was

#### Scenario: The profiles cannot be removed
- **WHEN** the installed `cader.exe` is missing or `cader setup-terminal --remove` fails
- **THEN** the script says so and how to remove the profiles by hand, and still removes the folder and its PATH entry

#### Scenario: Nothing installed
- **WHEN** the uninstall one-liner runs and `%LOCALAPPDATA%\Programs\Cader` does not exist
- **THEN** it says Cader is not installed there, changes nothing and does not fail

#### Scenario: Cader is running
- **WHEN** a Cader started from `%LOCALAPPDATA%\Programs\Cader` is running and the uninstall runs
- **THEN** nothing is asked or removed, and the script says to quit Cader and run it again

#### Scenario: A winget install beside it
- **WHEN** a winget install of Cader exists and the uninstall one-liner runs
- **THEN** the winget package folder and its link are untouched

### Requirement: The uninstall keeps settings unless asked
The uninstall script SHALL ask once whether to remove the settings and history as well, keeping them unless the user says yes or passes `-RemoveSettings`, and asking nothing in a non-interactive session. Removing them SHALL delete only the files Cader writes in `%LOCALAPPDATA%\Cader`, never its `local` folder.

#### Scenario: Keeping settings
- **WHEN** the user runs the uninstall and answers no, or just presses Enter
- **THEN** `%LOCALAPPDATA%\Cader` with `config.json` and the state files is untouched, and the script says where they were kept

#### Scenario: Removing settings too
- **WHEN** the user runs the uninstall with `-RemoveSettings`, or answers yes
- **THEN** `config.json`, the state files and the diagnostic logs in `%LOCALAPPDATA%\Cader` are deleted, and its `local` folder and any file Cader did not write stay

#### Scenario: A non-interactive session
- **WHEN** the uninstall runs where no one can answer
- **THEN** it asks nothing and keeps the settings and history

### Requirement: Each release attaches the install scripts
The release workflow SHALL attach `install.ps1` and `uninstall.ps1` to every GitHub Release, with build provenance attested as for the zips, so that the one-liners only ever run a released script.

#### Scenario: A stable release
- **WHEN** a push to main raises `Version` to 0.22.0
- **THEN** the GitHub Release v0.22.0 carries `install.ps1` and `uninstall.ps1` with attestations, and `https://github.com/Source191/cader/releases/latest/download/install.ps1` answers that release's script

#### Scenario: A change to the script on main
- **WHEN** a pull request changing `install.ps1` merges with a prerelease `Version`
- **THEN** the one-liner still answers the latest stable release's script

### Requirement: The README installs with the script
The README SHALL give the install and uninstall one-liners, SHALL say which prerequisites the install script checks for and offers to install, and SHALL NOT mention winget or `-Prerelease`.

#### Scenario: A person reads the README
- **WHEN** a person reads the README
- **THEN** it names no winget command, badge, banner or repository and no `-Prerelease`, and its privacy line names only GitHub

## MODIFIED Requirements

### Requirement: The package brings the prerequisites winget can
The winget package SHALL declare Windows Terminal, PowerShell 7 and git as package dependencies, so that installing it installs any of them that is missing. It SHALL NOT declare Claude Code, because the winget Claude Code package can be older than the version Cader needs and does not update itself.

#### Scenario: Nothing installed yet
- **WHEN** a machine has none of Windows Terminal, PowerShell 7 or git and the user runs `winget install Source191.Cader`
- **THEN** all three are installed before Cader

#### Scenario: Claude Code is not installed for the user
- **WHEN** the user runs `winget install Source191.Cader` on a machine with no Claude Code
- **THEN** Claude Code is not installed, and starting Cader says Claude Code is missing as it does today

#### Scenario: The README names what is left
- **WHEN** a person reads the install section of the README
- **THEN** it gives the install script's one-liner, says the script checks for Windows Terminal, PowerShell 7, git and Claude Code 2.1.309 or later and offers to install any that is missing, that git's and PowerShell 7's installers may ask for an administrator, and links each one's own installer for doing it by hand

### Requirement: A release carries a self-contained build
Every release published by the release workflow, stable or prerelease, SHALL attach a zip of the self-contained single-file `win-x64` build to its GitHub Release, with build provenance attested for the repository's release workflow. The zip SHALL hold the executable, every file it reads from beside itself, including the changelog and the icon, and the install and uninstall scripts that update and remove it.

#### Scenario: A stable release
- **WHEN** a push to main raises `Version` to 0.21.0
- **THEN** the GitHub Release v0.21.0 carries `cader_0.21.0_win-x64.zip` with a provenance attestation, and the zip holds `cader.exe`, `CHANGELOG.md`, `logo.ico`, `install.ps1` and `uninstall.ps1`

#### Scenario: A prerelease
- **WHEN** a push to main raises `Version` to 0.21.0-preview.3
- **THEN** the GitHub prerelease v0.21.0-preview.3 carries the same kind of zip, and nothing is submitted to the winget community repository
