# tool-updates Specification

## Purpose
Lets a person who installed Cader with winget learn that a newer release exists and update to it from inside Cader, without the running tool blocking its own update.

## Requirements

### Requirement: Cader checks for a newer release at most once a day
By itself, at its start and while open, Cader SHALL ask for the newest release at most once in 24 hours, recording when and what it found: a winget install asks the winget community repository, any other install GitHub's releases, the highest version including prereleases on the preview channel. For one newer than the running version it SHALL ask GitHub once for its changelog and record its notes. The check SHALL run in the background and SHALL NOT delay the first screen, a key or a refresh.

#### Scenario: First start of the day
- **WHEN** Cader starts and its last recorded check is more than 24 hours old
- **THEN** it requests the newest release once and records the time and the newest release version

#### Scenario: A script install
- **WHEN** a script install of Cader 0.21.1 checks and GitHub's latest stable release is v0.22.0
- **THEN** it records 0.22.0 without asking the winget community repository

#### Scenario: A script install on the preview channel
- **WHEN** a preview-channel script install of Cader 0.22.0-preview.66 checks and GitHub's newest release is the prerelease v0.22.0-preview.67
- **THEN** it records 0.22.0-preview.67 and offers it

#### Scenario: GitHub lists an older preview first
- **WHEN** a preview-channel script install of Cader 0.27.0-preview.9 checks and GitHub lists v0.27.0-preview.9 before v0.27.0-preview.15
- **THEN** it records 0.27.0-preview.15 and offers it

#### Scenario: Left open for a day
- **WHEN** a console has been open for 25 hours since the last recorded check
- **THEN** it has asked for the newest release once more, without a key being pressed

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
- **THEN** Cader shows no update notice, says nothing about the failure, and tries again within the hour or on the next start

#### Scenario: The check fails unexpectedly
- **WHEN** anything inside the check fails, such as the record that cannot be written
- **THEN** the console keeps running and shows no update notice, the failure is recorded only in the diagnostic log (as an exception summary, also written to the log file while the Diagnostic log setting is on), and the next start tries again

#### Scenario: A release not yet merged
- **WHEN** a winget install checks and v0.21.0 is a GitHub Release but its manifest is not yet in the winget community repository
- **THEN** the check does not find 0.21.0 and no update to it is offered

### Requirement: Development builds never check
A Cader whose own version is a prerelease (a local or CI build) SHALL NOT check for updates and SHALL NOT offer one, unless it is a script install on the preview channel. A local build SHALL NOT check or offer one whatever its version.

#### Scenario: Local build
- **WHEN** Cader `0.10.0-local` starts
- **THEN** no request is made and the header shows no update notice

#### Scenario: A stable zip in the local builds' folder
- **WHEN** Cader 0.22.0 runs from `%LOCALAPPDATA%\Cader\local`, put there by `tools\install-local.ps1 -FromArtifact`
- **THEN** no request is made and the header shows no update notice

#### Scenario: A preview installed by the script
- **WHEN** Cader 0.22.0-preview.66 runs as a script install on the preview channel
- **THEN** it checks for updates as a release does

### Requirement: The check can be turned off
The user configuration SHALL have a `checkForUpdates` setting, true when absent, editable in the settings dialog. When it is false Cader SHALL make no update request and show no notice.

#### Scenario: Turned off
- **WHEN** `checkForUpdates` is false
- **THEN** Cader makes no request to the winget community repository or GitHub and the header shows only its own version and memory

#### Scenario: Configuration from an earlier version
- **WHEN** `config.json` has no `checkForUpdates` property
- **THEN** Cader checks for updates as if it were true

### Requirement: The header names an available update
When the newest recorded release is higher than the running version by semantic version precedence, the header's Cader version line SHALL name that release and the update key after Cader's own memory figure, inside the same brackets, drawn in amber. A prerelease SHALL be ignored, whichever source lists it, except by a script install on the preview channel.

#### Scenario: A newer release exists
- **WHEN** Cader 0.9.0 runs using 29 MB and the newest recorded release is 0.10.0
- **THEN** the header reads `Cader: 0.9.0 (29 MB; 0.10.0 available, U to update)`, with `0.10.0 available, U to update` in amber

#### Scenario: Already up to date
- **WHEN** the newest recorded release equals the running version
- **THEN** the header reads `Cader: 0.9.0 (29 MB)` with no notice

#### Scenario: A recorded prerelease on the stable channel
- **WHEN** Cader 0.22.0 on the stable channel starts with a record naming 0.23.0-preview.1
- **THEN** the header shows no notice

### Requirement: The update key updates Cader in a new tab
`U` in the sessions and worktrees views SHALL open the What's new dialogue and, when Update now is chosen for a winget or script install, open a Windows Terminal tab that waits for this Cader to exit and updates it as its install kind needs; Cader SHALL then quit. When the update succeeds, the tab SHALL open Cader in a fresh tab that sets its own title and colour, in the Cader profile when it is installed, and close itself. Background sessions SHALL keep running.

#### Scenario: Confirmed update
- **WHEN** an update to 0.10.0 is available to a winget or script install and the user presses `U` and Enter
- **THEN** a tab titled for the update opens, Cader quits, the tab updates Cader, opens Cader 0.10.0 in a fresh tab and closes, and every background session is still listed

#### Scenario: Cader's own title and colour after the update
- **WHEN** the update succeeds and Cader 0.10.0 starts in its fresh tab
- **THEN** the tab shows Cader's own title and colour, not the update tab's

#### Scenario: The Cader profile is installed
- **WHEN** `cader setup-terminal` has installed Cader's profiles and the update succeeds
- **THEN** the fresh tab opens in the Cader profile

#### Scenario: No Cader profile
- **WHEN** Cader's profiles are not installed and the update succeeds
- **THEN** the fresh tab runs Cader by its full path, with no fixed title or colour

#### Scenario: Cancelled
- **WHEN** the user presses `U` and chooses Later or presses Esc
- **THEN** nothing is opened and Cader stays on the same view and selection

#### Scenario: Update fails
- **WHEN** `winget upgrade` or the install script fails in the update tab, for example because another Cader still runs or winget has not yet indexed the release
- **THEN** the tab stays open showing the failure and a hint for that install kind, and Cader is not started again

#### Scenario: No update known
- **WHEN** the user presses `U` and no newer release is known once it has asked, or the check is off
- **THEN** no update is offered: the running version's notes open, and the status line says that Cader is up to date or that the check is off

### Requirement: An environment variable turns the check off
When the environment variable `CADER_NO_UPDATE_CHECK` is set to any value with a non-whitespace character, Cader SHALL make no update request, SHALL NOT write `update-check.json`, and SHALL show no update notice, whatever the `checkForUpdates` setting says. The hand-off harness SHALL set it on every Cader process it starts.

#### Scenario: Variable set
- **WHEN** `CADER_NO_UPDATE_CHECK` is `1` and the last recorded check is more than 24 hours old
- **THEN** Cader makes no request to the winget community repository or GitHub, writes nothing to `update-check.json` and the header shows only its own version

#### Scenario: Variable empty or absent
- **WHEN** `CADER_NO_UPDATE_CHECK` is unset, empty or blank
- **THEN** the check follows the `checkForUpdates` setting as before

#### Scenario: Harness run
- **WHEN** the hand-off check starts Cader
- **THEN** the Cader process has `CADER_NO_UPDATE_CHECK` set, whatever the harness inherited

### Requirement: A newly found release is announced once
When the check finds a newest release higher than both the running version and the release it had recorded before, the status line SHALL say once that the release is available and that `U` shows what changed. A release already recorded SHALL NOT be announced again on later starts.

#### Scenario: Found today
- **WHEN** the record named 0.20.0 and today's check finds 0.21.0 while Cader 0.19.0 runs
- **THEN** the status line says 0.21.0 is available and to press U to see what changed

#### Scenario: Known since yesterday
- **WHEN** Cader 0.19.0 starts within 24 hours of a check that recorded 0.21.0
- **THEN** the header names 0.21.0 and the status line says nothing about it

#### Scenario: Found on a first check
- **WHEN** no check has been recorded and the first check finds 0.21.0 while Cader 0.19.0 runs
- **THEN** the status line says 0.21.0 is available and to press U to see what changed

### Requirement: Cader knows how it was installed
Cader SHALL tell how it was installed from the folder its executable really sits in, following a link, and its own version: as a local build when that folder is `%LOCALAPPDATA%\Cader\local` or its version is `<version>-local.<timestamp>`, by the install script when the folder is `%LOCALAPPDATA%\Programs\Cader`, by winget when it is inside a winget package folder, and by hand otherwise. A script install SHALL follow the channel its install recorded, the stable one when none is recorded.

#### Scenario: A script install
- **WHEN** Cader runs from C:\Users\me\AppData\Local\Programs\Cader\cader.exe
- **THEN** it is a script install on the stable channel

#### Scenario: A script install of a preview
- **WHEN** Cader runs from C:\Users\me\AppData\Local\Programs\Cader\cader.exe and its install recorded the preview channel
- **THEN** it is a script install on the preview channel

#### Scenario: A winget install started through its link
- **WHEN** Cader is started through %LOCALAPPDATA%\Microsoft\WinGet\Links\cader.exe, a link to the executable in %LOCALAPPDATA%\Microsoft\WinGet\Packages\Source191.Cader_winget
- **THEN** it is a winget install

#### Scenario: A local build
- **WHEN** Cader 0.22.0-local.20261129101500 runs from C:\Users\me\AppData\Local\Cader\local\cader.exe
- **THEN** it is a local build

#### Scenario: A zip extracted by hand
- **WHEN** Cader runs from C:\Users\me\tools\cader\cader.exe
- **THEN** it is a hand install

### Requirement: The update tab follows how Cader was installed
For a winget install the update tab SHALL run `winget upgrade --id Source191.Cader --exact --source winget`. For a script install it SHALL run the `install.ps1` installed beside the program with PowerShell 7 by its full path, never reading or interpolating the script's text, passing `-Prerelease` on the preview channel.

#### Scenario: A winget install
- **WHEN** a winget install has an update to 0.22.0 and the user chooses Update now
- **THEN** the update tab runs `winget upgrade --id Source191.Cader --exact --source winget`

#### Scenario: A script install
- **WHEN** a script install has an update to 0.22.0 and the user chooses Update now
- **THEN** the update tab runs a copy of the installed `install.ps1` with PowerShell 7 by its full path and `-SkipPrerequisites`, and starts Cader 0.22.0 only when the script succeeded

#### Scenario: A script install on the preview channel
- **WHEN** a preview-channel script install has an update to 0.23.0-preview.3 and the user chooses Update now
- **THEN** the update tab runs the installed `install.ps1` with `-SkipPrerequisites -Prerelease`

### Requirement: Hand installs and local builds are not updated in place
For a hand install the What's new dialogue SHALL say that Update now opens the release page, and Update now SHALL open the newest release's GitHub page in the browser, open no tab, keep the console running and say on the status line to download the release there. For a local build `U` SHALL offer no update and say to rerun `tools\install-local.ps1`. Cader SHALL NOT suggest switching how it is installed.

#### Scenario: A hand install
- **WHEN** a hand install has an update to 0.22.0 and the user presses `U` and chooses Update now
- **THEN** `https://github.com/Source191/cader/releases/tag/v0.22.0` opens in the browser, no tab opens, Cader keeps running, and the status line says to download 0.22.0 from that page

#### Scenario: The browser does not open
- **WHEN** a hand install chooses Update now and the release page cannot be opened
- **THEN** Cader keeps running and the status line says the page did not open and why

#### Scenario: A local build
- **WHEN** the user presses `U` in a local build
- **THEN** no update is offered: the running copy's notes open, and the status line says to rerun tools\install-local.ps1

### Requirement: The update reopens the copy it updated
After an update the fresh tab SHALL run the copy that was updated: in the Cader profile when that profile starts this copy, otherwise by the copy's full path.

#### Scenario: The profile starts another copy
- **WHEN** the Cader profile starts the winget copy and the user updates the script copy with `U`
- **THEN** the fresh tab runs `cader.exe` from `%LOCALAPPDATA%\Programs\Cader`

#### Scenario: The profile starts this copy
- **WHEN** the Cader profile starts the copy that was updated
- **THEN** the fresh tab opens in the Cader profile

### Requirement: The update key asks before it answers
When the check is on, this copy follows releases and no newer release is known, `U` SHALL ask for the newest release unless it was asked in the last five minutes, without stopping the console from being used, and SHALL answer on the status line, behind the running version's notes, never in a dialogue of its own. It SHALL say there is nothing newer only with the running version and when the source was asked.

#### Scenario: Published since the last check
- **WHEN** the last check, 20 hours ago, found the running 0.22.0-preview.73, 0.22.0 has been published since, and the user presses `U`
- **THEN** Cader asks for the newest release, no dialogue opens, and the status line says 0.22.0 is available and to press U to see what changed

#### Scenario: Nothing newer
- **WHEN** the user presses `U` on 0.22.0 and the source's newest release is 0.22.0
- **THEN** the status line says 0.22.0 is the newest release and that it was checked just now

#### Scenario: Pressed again at once
- **WHEN** no newer release is known and the user presses `U` three minutes after the source was asked, by this console or another
- **THEN** no request is made and the answer says it was checked 3 minutes ago

#### Scenario: Pressed while a check runs
- **WHEN** no newer release is known and the user presses `U` while Cader's own check is asking
- **THEN** one request is made and both use its answer

#### Scenario: The source cannot be reached
- **WHEN** the user presses `U`, no newer release is recorded and the request fails
- **THEN** the status line says GitHub could not be asked, and not that this is the newest release

#### Scenario: The source cannot be reached and a release is recorded
- **WHEN** the user presses `U` and 0.22.0 is recorded as newer
- **THEN** no request is made and the What's new dialogue offers 0.22.0

#### Scenario: The answer arrives under a dialogue
- **WHEN** no newer release is known, the user presses `U` and then opens another dialogue or shows another tab, and the answer finds 0.22.0
- **THEN** no dialogue opens over it, and the status line says 0.22.0 is available and to press U

#### Scenario: The check is off
- **WHEN** the user presses `U` with `checkForUpdates` false, `CADER_NO_UPDATE_CHECK` set or in a local build
- **THEN** no request is made

### Requirement: The update key opens at once when an update is known
When a newer release is already known, `U` SHALL make no request and SHALL open the What's new dialogue at once from the recorded release and its notes.

#### Scenario: A release already known
- **WHEN** the header names 0.25.0 as available and the user presses `U`
- **THEN** no request is made and the What's new dialogue offers 0.25.0 at once

### Requirement: The update tab says what it is doing
The update tab SHALL clear what the shell's profile printed and then say, before it waits for the console to close, which version it updates to which, and that it is waiting for Cader to close. Every version in it SHALL be a quoted value.

#### Scenario: Waiting for the console
- **WHEN** the user chooses Update now on Cader 0.24.3 with 0.25.0 offered
- **THEN** the update tab shows no profile output, and its first lines say it is updating Cader 0.24.3 to 0.25.0 and waiting for Cader to close

#### Scenario: A failed update keeps its words
- **WHEN** the update in that tab fails
- **THEN** the opening lines, the installer's output and the hint stay on screen

### Requirement: A release found is offered when its record cannot be written
When the update check finds a release but cannot write its record, Cader SHALL still offer the release found, and SHALL ask again at the next check because nothing was recorded.

#### Scenario: A held record file
- **WHEN** the daily check finds 0.10.0 while the update check record file is held by another program
- **THEN** the settings row and the update key offer 0.10.0

### Requirement: The daily check runs after the clock moved back
When the last update check is recorded later than the clock now reads, the daily check SHALL be due, as the update key's ask already is.

#### Scenario: The clock was two hours ahead
- **WHEN** the last check was recorded while the clock was two hours ahead and the clock has since been corrected
- **THEN** the next start checks for a newer release
