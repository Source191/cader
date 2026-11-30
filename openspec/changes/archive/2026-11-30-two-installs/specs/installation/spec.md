# Spec Delta

## ADDED Requirements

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

## MODIFIED Requirements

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
