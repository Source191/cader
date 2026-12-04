# Spec Delta

## MODIFIED Requirements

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

## ADDED Requirements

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
