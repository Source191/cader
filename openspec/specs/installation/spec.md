# installation Specification

## Purpose
Says how Cader reaches a machine: installed and upgraded with winget as a self-contained program, with the prerequisites winget can bring, and previews tried from a zip.

## Requirements

### Requirement: Stable releases install with winget
Each stable release SHALL be installable with `winget install Source191.Cader` on Windows 10 or 11 with no .NET SDK or runtime on the machine. The installed `cader` command SHALL run from any new terminal and print the release's version with `--version`.

#### Scenario: A machine with no .NET
- **WHEN** `winget install Source191.Cader` completes on a machine with no .NET installed and the user opens a new terminal and runs cader --version
- **THEN** standard output is the installed release's version and the exit code is 0

#### Scenario: Upgrading
- **WHEN** a newer stable release is in the winget community repository and the user runs `winget upgrade Source191.Cader` while no Cader runs
- **THEN** the installed version becomes the newer release and the user's `config.json` and state files are untouched

#### Scenario: Uninstalling
- **WHEN** the user runs `winget uninstall Source191.Cader`
- **THEN** the `cader` command is removed and the user's `config.json`, state files and Claude Code sessions are untouched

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
Every release published by the release workflow, stable or prerelease, SHALL attach a zip of the self-contained single-file `win-x64` build to its GitHub Release, with build provenance attested for the repository's release workflow. The zip SHALL hold the executable, every file it reads from beside itself, including the changelog and the icon, and the install script that updates and removes it.

#### Scenario: A stable release
- **WHEN** a push to main raises `Version` to 0.21.0
- **THEN** the GitHub Release v0.21.0 carries `cader_0.21.0_win-x64.zip` with a provenance attestation, and the zip holds `cader.exe`, `CHANGELOG.md`, `logo.ico` and `install.ps1`, and no `uninstall.ps1`

#### Scenario: A prerelease
- **WHEN** a push to main raises `Version` to 0.21.0-preview.3
- **THEN** the GitHub prerelease v0.21.0-preview.3 carries the same kind of zip, and nothing is submitted to the winget community repository

### Requirement: Stable releases reach the winget community repository
A stable GitHub Release SHALL reach the winget community repository only when the owner runs the publish workflow for its tag and approves the run; its manifest SHALL then be submitted as a pull request that names the release's zip and its SHA-256, so that the version becomes installable once that pull request is merged. A prerelease SHALL never be submitted, nor a zip whose provenance attestation was not signed by the release workflow from main.

#### Scenario: A stable release is published
- **WHEN** the release workflow publishes v0.21.0
- **THEN** no pull request is made to the winget community repository until the owner runs the publish workflow for v0.21.0

#### Scenario: The owner submits a stable release
- **WHEN** the owner runs the publish workflow for v0.21.0 and approves the run
- **THEN** a pull request to the winget community repository adds 0.21.0 of Source191.Cader, whose installer URL is the release's zip and whose SHA-256 is the zip's

#### Scenario: A prerelease tag is given
- **WHEN** the owner runs the publish workflow for v0.21.0-preview.3
- **THEN** the run fails and no pull request is made to the winget community repository

### Requirement: The first winget version is submitted by hand
While the winget community repository holds no Source191.Cader, the publish workflow SHALL submit nothing and SHALL fail saying that the first version must be submitted by hand.

#### Scenario: The first stable release
- **WHEN** the owner runs the publish workflow for v0.21.0 and the winget community repository has no Source191.Cader yet
- **THEN** no pull request is made, and the run fails saying to submit the first version by hand

### Requirement: Previews are tried from the zip
A preview SHALL be installable from the zip of a pull request check's artefact or of a GitHub prerelease, extracted to a folder the user chooses, and `tools\install-local.ps1` SHALL do the extraction and report the path of the executable. A preview SHALL NOT replace or alter an installed winget package.

#### Scenario: A preview from a check run
- **WHEN** a developer runs `tools\install-local.ps1 -FromArtifact` on a downloaded check artefact
- **THEN** its executable is extracted beside the script's chosen folder, its full path is printed and `cader --version` run from that path prints the preview's version

#### Scenario: A winget install is present
- **WHEN** a winget-installed Cader exists and a preview is installed locally
- **THEN** the `cader` command on the PATH still runs the winget-installed version

### Requirement: A release carries a build for each architecture
Every release published by the release workflow SHALL attach a zip of the self-contained single-file build for `win-x64` and another for `win-arm64`, each named `cader_<version>_<architecture>.zip`, each with build provenance attested for the repository's release workflow and each holding the same files. A release SHALL NOT be published unless both zips were built and passed the smoke check on a runner of their own architecture.

#### Scenario: A stable release
- **WHEN** a push to main raises `Version` to 0.22.0 and both builds pass
- **THEN** the GitHub Release v0.22.0 carries `cader_0.22.0_win-x64.zip` and `cader_0.22.0_win-arm64.zip`, each with an attestation

#### Scenario: One architecture fails
- **WHEN** the `win-arm64` smoke check fails
- **THEN** no release is published and no zip is attached

### Requirement: winget installs the build for the machine
The winget manifest submitted for a stable release SHALL list an `x64` and an `arm64` installer, each naming its zip and that zip's SHA-256, so that `winget install Source191.Cader` installs the build for the machine's architecture.

#### Scenario: An Arm machine
- **WHEN** `winget install Source191.Cader` runs on Windows 11 on Arm and the user then runs cader --version
- **THEN** the installed executable is the `win-arm64` build and the output is the release's version

#### Scenario: The owner submits a release
- **WHEN** the owner runs the publish workflow for v0.22.0 and approves it
- **THEN** the pull request to the winget community repository names both zips and both SHA-256 values

#### Scenario: A zip's provenance does not verify
- **WHEN** either zip was not attested by the release workflow from main
- **THEN** the publish run fails and no pull request is made

### Requirement: A local install matches the machine
`tools\install-local.ps1` SHALL publish, and `-FromArtifact` SHALL extract, the build for the architecture of the machine it runs on.

#### Scenario: An Arm machine
- **WHEN** a developer runs `tools\install-local.ps1` on Windows 11 on Arm
- **THEN** the printed executable is a `win-arm64` build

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
With `-Prerelease`, the install script SHALL install the GitHub Release with the highest version by semantic version precedence among those that are not drafts, prereleases included, whatever order GitHub lists them in, skipping any tag that is not a version, and SHALL record in the install folder whether it installed with `-Prerelease`, so that the update check and the update key follow the same channel. Without it, the script SHALL record the stable channel.

#### Scenario: Trying a preview
- **WHEN** the owner runs the install script with `-Prerelease` and the newest release is the prerelease 0.23.0-preview.2
- **THEN** 0.23.0-preview.2 is installed and the install folder records the preview channel

#### Scenario: GitHub lists an older preview first
- **WHEN** the owner runs the install script with `-Prerelease` and GitHub lists v0.27.0-preview.9 before v0.27.0-preview.15
- **THEN** 0.27.0-preview.15 is installed

#### Scenario: A stable release above its previews
- **WHEN** the owner runs the install script with `-Prerelease` and the releases include v0.27.0-preview.15 and v0.27.0
- **THEN** 0.27.0 is installed and the install folder records the preview channel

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
`install.ps1 -Uninstall`, run from the latest release's link or the installed copy, SHALL remove Windows Terminal's Cader profiles by running the installed `cader setup-terminal --remove`, unless they start another copy that stays, then `%LOCALAPPDATA%\Programs\Cader` and every user PATH entry naming it, and say what it removed, or succeed saying nothing is installed. It SHALL change nothing while a Cader from the install folder runs, and SHALL NOT touch another copy unless the user says so.

#### Scenario: Uninstalling
- **WHEN** Cader is installed by the script and the user runs the uninstall one-liner
- **THEN** the installed `cader setup-terminal --remove` runs first, then the folder and its PATH entry are gone and every other PATH entry is as it was

#### Scenario: The profiles cannot be removed
- **WHEN** the installed `cader.exe` is missing or `cader setup-terminal --remove` fails
- **THEN** the script says so and how to remove the profiles by hand, and still removes the folder and its PATH entry

#### Scenario: Nothing installed
- **WHEN** the uninstall one-liner runs and no copy of Cader is found
- **THEN** it says Cader is not installed there, changes nothing and does not fail

#### Scenario: Cader is running
- **WHEN** a Cader started from `%LOCALAPPDATA%\Programs\Cader` is running and the uninstall runs
- **THEN** nothing is asked or removed, and the script says to quit Cader and run it again

#### Scenario: A winget install beside it
- **WHEN** a winget install of Cader exists, the uninstall one-liner runs and the user does not say yes to removing every copy
- **THEN** the winget package folder, its link, the settings and any profile that starts it are untouched, and the script says they stay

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

### Requirement: The README installs with the script
The README SHALL give the install and uninstall one-liners, SHALL say which prerequisites the install script checks for and offers to install, and SHALL NOT mention winget or `-Prerelease`.

#### Scenario: A person reads the README
- **WHEN** a person reads the README
- **THEN** it names no winget command, badge, banner or repository and no `-Prerelease`, and its privacy line names only GitHub

### Requirement: A first install stops beside a winget copy
When a winget copy of Cader is found and the script has not installed one before, the install script SHALL change nothing and name the command that removes the winget copy. An update of a copy the script installed SHALL carry on and warn.

#### Scenario: A first install
- **WHEN** a winget package folder of Cader exists, `%LOCALAPPDATA%\Programs\Cader` does not and the one-liner runs
- **THEN** nothing is downloaded and the script names `winget uninstall --id Source191.Cader --exact`

#### Scenario: An update
- **WHEN** both copies exist and the update tab runs the script
- **THEN** the script copy is updated and the script warns that two copies share the settings

### Requirement: The uninstall can remove every copy
When the uninstall finds a copy besides the script's (a winget package or local builds), it SHALL list them and ask once whether to remove them all, No unless the user says yes; `-Everything` SHALL remove every copy, the profiles and the settings and history without asking. It SHALL NOT delete a copy found only on the PATH, Claude Code, its sessions or settings, or a prerequisite.

#### Scenario: Yes to every copy
- **WHEN** a script copy, a winget copy and a local build exist and the user answers yes
- **THEN** winget removes its package, the script's folder and PATH entry and the local builds are gone, and the settings question follows

#### Scenario: Everything
- **WHEN** the script runs with `-Uninstall -Everything` in a non-interactive session
- **THEN** every copy, the Windows Terminal profiles and the settings and history are removed and nothing is asked

#### Scenario: Only a winget copy
- **WHEN** no script copy exists and a winget copy does
- **THEN** the uninstall lists it and asks whether to remove it

#### Scenario: winget refuses
- **WHEN** `winget uninstall` fails or winget is missing
- **THEN** the other copies are still removed, and the script ends by naming the winget copy as left and the command to remove it

#### Scenario: A copy extracted by hand
- **WHEN** the PATH finds a `cader.exe` in D:\Tools\Cader
- **THEN** the script names it and leaves it

#### Scenario: One is running
- **WHEN** a Cader from any copy to be removed is running
- **THEN** nothing is asked or removed, and the script says to quit it and run the uninstall again

### Requirement: The install script offers the pull request tools
After the prerequisites, the install script SHALL ask for each of the GitHub CLI and the Azure CLI that is missing whether to install it with winget, No unless the user says yes, saying which host's pull requests it shows, that its installer asks for an administrator and how to sign in. It SHALL NOT ask with `-SkipPrerequisites`, without winget or where no one can answer, and SHALL install Cader whatever the answer.

#### Scenario: gh is missing
- **WHEN** the one-liner runs interactively with winget and `az` but no `gh`, and the user presses Enter at the question
- **THEN** nothing but Cader is installed and the Azure CLI is not asked about

#### Scenario: Yes to the Azure CLI
- **WHEN** the user answers yes for the Azure CLI
- **THEN** winget installs `Microsoft.AzureCLI`, the azure-devops extension is added and the script says to run az login

#### Scenario: A failed install
- **WHEN** the installer is declined at its administrator prompt
- **THEN** the script says the tool was not installed and how to install it, and installs Cader

### Requirement: A first install offers the Windows Terminal profiles
After a first install with no Cader fragment, the install script SHALL ask once, Yes unless the answer is no, and on Yes run the installed `cader setup-terminal --yes`. Otherwise it SHALL still install Cader and name the command. An update SHALL NOT ask or run setup.

#### Scenario: A first install
- **WHEN** the user installs Cader for the first time and presses Enter at the profiles question
- **THEN** the installed `cader setup-terminal --yes` runs and the script says to restart Windows Terminal

#### Scenario: The user says no
- **WHEN** the user answers n at the profiles question
- **THEN** setup does not run, Cader is installed, and the script names `cader setup-terminal`

#### Scenario: Nobody to answer
- **WHEN** a first install runs with its input redirected
- **THEN** nothing is asked, setup does not run, and the script names `cader setup-terminal`

#### Scenario: An update
- **WHEN** the script, or U, updates an installed copy
- **THEN** it asks nothing about the profiles and does not run setup, so profiles the user removed stay removed and chosen sounds stay

#### Scenario: Setup fails
- **WHEN** `cader setup-terminal --yes` exits 1
- **THEN** Cader stays installed and the script says setup failed and how to run it again

### Requirement: The install script checks the Claude Code copy Cader runs
The install script's prerequisites check SHALL read the version of the Claude Code copy Cader runs: the one Claude Code's own installer puts in the user's `.local\bin` folder when there is one, otherwise the first `claude.exe` on the PATH. A copy that cannot be started SHALL be listed as missing, naming its path and that Windows would not start it, and SHALL NOT stop the script.

#### Scenario: A broken copy earlier on the PATH
- **WHEN** the user's `.local\bin\claude.exe` prints 2.1.337 and the first `claude.exe` on the PATH is a copy Windows refuses to start
- **THEN** Claude Code is not listed, as the copy Cader runs is new enough, and the copy on the PATH is never started

#### Scenario: The copy Cader runs will not start
- **WHEN** there is no `.local\bin\claude.exe` and the first `claude.exe` on the PATH cannot be started
- **THEN** Claude Code is listed as missing with that path and that Windows would not start it, Claude Code's installer is offered, and Cader is installed whatever the answer

#### Scenario: Only a copy on the PATH
- **WHEN** there is no `.local\bin\claude.exe` and the first `claude.exe` on the PATH prints 2.1.320
- **THEN** Claude Code is not listed
