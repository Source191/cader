## ADDED Requirements

### Requirement: Cader knows how it was installed
Cader SHALL tell how it was installed from the folder its executable really sits in, following a link: by the install script when that folder is `%LOCALAPPDATA%\Programs\Cader`, by winget when it is inside a winget package folder, and by hand otherwise.

#### Scenario: A script install
- **WHEN** Cader runs from C:\Users\me\AppData\Local\Programs\Cader\cader.exe
- **THEN** it is a script install

#### Scenario: A winget install started through its link
- **WHEN** Cader is started through %LOCALAPPDATA%\Microsoft\WinGet\Links\cader.exe, a link to the executable in %LOCALAPPDATA%\Microsoft\WinGet\Packages\Source191.Cader_winget
- **THEN** it is a winget install

#### Scenario: A zip extracted by hand
- **WHEN** Cader runs from C:\Users\me\tools\cader\cader.exe
- **THEN** it is a hand install

### Requirement: The update tab follows how Cader was installed
For a winget install the update tab SHALL run `winget upgrade --id Source191.Cader --exact --source winget`. For a script install it SHALL run the `install.ps1` installed beside the program with PowerShell 7 by its full path, never reading or interpolating the script's text. For a hand install `U` SHALL open no tab, keep the console running and say that the release page has the new release.

#### Scenario: A winget install
- **WHEN** a winget install has an update to 0.22.0 and the user chooses Update now
- **THEN** the update tab runs `winget upgrade --id Source191.Cader --exact --source winget`

#### Scenario: A script install
- **WHEN** a script install has an update to 0.22.0 and the user chooses Update now
- **THEN** the update tab runs a copy of the installed `install.ps1` with PowerShell 7 by its full path, and starts Cader 0.22.0 only when the script succeeded

#### Scenario: A hand install
- **WHEN** a hand install has an update to 0.22.0 and the user presses `U` and chooses Update now
- **THEN** no tab opens, Cader keeps running, and the status line says to press U and choose Release page to download 0.22.0

## MODIFIED Requirements

### Requirement: Cader checks for a newer release at most once a day
Cader SHALL ask for the newest release at most once in any 24 hours, recording when it last asked and what it found: a winget install asks the winget community repository, and a script or hand install asks GitHub for the latest stable release. When that release is newer than the running version, the check SHALL ask GitHub once for its changelog and record its notes. The check SHALL run in the background and SHALL NOT delay the first screen, a key or a refresh.

#### Scenario: First start of the day
- **WHEN** Cader starts and its last recorded check is more than 24 hours old
- **THEN** it requests the newest release once and records the time and the newest release version

#### Scenario: A script install
- **WHEN** a script install of Cader 0.21.1 checks and GitHub's latest stable release is v0.22.0
- **THEN** it records 0.22.0 without asking the winget community repository

#### Scenario: A newer release is found
- **WHEN** the check finds 0.21.0 while Cader 0.19.0 runs
- **THEN** it requests the changelog at the 0.21.0 tag once, from GitHub, and records its notes with 0.21.0

#### Scenario: Already the newest
- **WHEN** the check finds the running version is the newest release
- **THEN** it requests no release notes

#### Scenario: The notes cannot be read
- **WHEN** the newest release is 0.21.0 but the request for its changelog fails or takes longer than 3 seconds
- **THEN** 0.21.0 is recorded without notes, the update is still offered, and the next due check asks for the notes again

#### Scenario: Checked recently
- **WHEN** Cader starts within 24 hours of its last recorded check
- **THEN** it makes no request and uses the recorded newest release and its notes

#### Scenario: A recorded release is shown from the start
- **WHEN** Cader 0.16.0 using 29 MB starts within 24 hours of a check that recorded 0.99.0
- **THEN** the header reads `Cader: 0.16.0 (29 MB; 0.99.0 available, U to update)` without a key being pressed, and `U` offers the update

#### Scenario: The newest release cannot be found
- **WHEN** the request for the newest release, or the one for its changelog, fails or takes longer than 3 seconds
- **THEN** Cader shows no update notice, says nothing about the failure, and tries again on the next start

#### Scenario: The check fails unexpectedly
- **WHEN** anything inside the check fails, such as the record that cannot be written
- **THEN** the console keeps running and shows no update notice, the failure is recorded only in the diagnostic log (as an exception summary, also written to the log file while the Diagnostic log setting is on), and the next start tries again

#### Scenario: A release not yet merged
- **WHEN** a winget install checks and v0.21.0 is a GitHub Release but its manifest is not yet in the winget community repository
- **THEN** the check does not find 0.21.0 and no update to it is offered

### Requirement: The header names an available update
When the newest recorded release is higher than the running version by semantic version precedence, the header's Cader version line SHALL name that release and the update key after Cader's own memory figure, inside the same brackets, drawn in amber. A prerelease SHALL be ignored, whichever source lists it.

#### Scenario: A newer release exists
- **WHEN** Cader 0.9.0 runs using 29 MB and the newest recorded release is 0.10.0
- **THEN** the header reads `Cader: 0.9.0 (29 MB; 0.10.0 available, U to update)`, with `0.10.0 available, U to update` in amber

#### Scenario: Already up to date
- **WHEN** the newest recorded release equals the running version
- **THEN** the header reads `Cader: 0.9.0 (29 MB)` with no notice

### Requirement: The update key updates Cader in a new tab
`U` in the sessions and worktrees views SHALL open the What's new dialogue and, when Update now is chosen for a winget or script install, open a Windows Terminal tab that waits for this Cader to exit, updates it as its install kind needs, and starts Cader again when the update succeeds; Cader SHALL then quit. Background sessions SHALL keep running.

#### Scenario: Confirmed update
- **WHEN** an update to 0.10.0 is available to a winget or script install and the user presses `U` and chooses Update now
- **THEN** a tab titled for the update opens, Cader quits, the tab updates Cader and starts Cader 0.10.0, and every background session is still listed

#### Scenario: Cancelled
- **WHEN** the user presses `U` and chooses Later or presses Esc
- **THEN** nothing is opened and Cader stays on the same view and selection

#### Scenario: Update fails
- **WHEN** `winget upgrade` or the install script fails in the update tab, for example because another Cader still runs or winget has not yet indexed the release
- **THEN** the tab stays open showing the failure and a hint for that install kind, and Cader is not started again

#### Scenario: No update known
- **WHEN** the user presses `U` and no newer release is recorded, or the check is off
- **THEN** no dialog opens and the status line says that Cader is up to date or that the check is off
