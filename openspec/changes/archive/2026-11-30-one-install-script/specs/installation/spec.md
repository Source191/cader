# Spec Delta

## MODIFIED Requirements

### Requirement: A release carries a self-contained build
Every release published by the release workflow, stable or prerelease, SHALL attach a zip of the self-contained single-file `win-x64` build to its GitHub Release, with build provenance attested for the repository's release workflow. The zip SHALL hold the executable, every file it reads from beside itself, including the changelog and the icon, and the install script that updates and removes it.

#### Scenario: A stable release
- **WHEN** a push to main raises `Version` to 0.21.0
- **THEN** the GitHub Release v0.21.0 carries `cader_0.21.0_win-x64.zip` with a provenance attestation, and the zip holds `cader.exe`, `CHANGELOG.md`, `logo.ico` and `install.ps1`, and no `uninstall.ps1`

#### Scenario: A prerelease
- **WHEN** a push to main raises `Version` to 0.21.0-preview.3
- **THEN** the GitHub prerelease v0.21.0-preview.3 carries the same kind of zip, and nothing is submitted to the winget community repository

### Requirement: The install script never leaves a broken install
The install script SHALL check the download's SHA-256 against the release's digest, refuse a release that gives none, and unblock it before expanding it. It SHALL change nothing, and say why, while a Cader from the install folder runs, when the download or its check fails, or in a restricted PowerShell, and SHALL NOT end the user's PowerShell session when it fails.

#### Scenario: Cader is running
- **WHEN** a Cader started from `%LOCALAPPDATA%\Programs\Cader` is running and the one-liner runs
- **THEN** nothing is downloaded or replaced, the script names the running process and says to quit Cader and run it again, and the PowerShell window stays open

#### Scenario: A failed download
- **WHEN** the download fails or its SHA-256 does not match the release's digest
- **THEN** the installed copy, if any, is unchanged and no temporary file is left

#### Scenario: A restricted PowerShell
- **WHEN** the one-liner runs in Constrained Language Mode
- **THEN** nothing is changed and the script names the release page and the manual steps

#### Scenario: A release with no digest
- **WHEN** the release's asset gives no SHA-256
- **THEN** nothing is changed and the script names the release page for installing by hand

### Requirement: A script install is uninstalled with a script
`install.ps1 -Uninstall`, run from the latest release's link or the installed copy, SHALL remove Windows Terminal's Cader profiles by running the installed `cader setup-terminal --remove`, then `%LOCALAPPDATA%\Programs\Cader` and every user PATH entry naming it, and say what it removed, or succeed saying nothing is installed. It SHALL change nothing while a Cader from the install folder runs, and SHALL NOT touch a winget install.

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

#### Scenario: Install switches with -Uninstall
- **WHEN** the script runs with `-Uninstall -Prerelease` or `-Uninstall -SkipPrerequisites`
- **THEN** it fails as a parameter error and changes nothing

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

#### Scenario: Nothing of Cader's is left
- **WHEN** the settings are removed and `%LOCALAPPDATA%\Cader` holds only files Cader wrote, `claude-version.json` among them
- **THEN** the folder is gone

### Requirement: Each release attaches the install scripts
The release workflow SHALL attach `install.ps1` to every GitHub Release, with build provenance attested as for the zips, so that the one-liners, the uninstall one included, only ever run a released script.

#### Scenario: A stable release
- **WHEN** a push to main raises `Version` to 0.22.0
- **THEN** the GitHub Release v0.22.0 carries `install.ps1` with its attestation and no `uninstall.ps1`, and `https://github.com/Source191/cader/releases/latest/download/install.ps1` answers that release's script

#### Scenario: A change to the script on main
- **WHEN** a pull request changing `install.ps1` merges with a prerelease `Version`
- **THEN** the one-liner still answers the latest stable release's script
