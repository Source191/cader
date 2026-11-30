## MODIFIED Requirements

### Requirement: Cader checks for a newer release at most once a day
By itself, at its start and while open, Cader SHALL ask for the newest release at most once in 24 hours, recording when and what it found: a winget install asks the winget community repository, any other install GitHub's releases, the newest including prereleases on the preview channel. For one newer than the running version it SHALL ask GitHub once for its changelog and record its notes. The check SHALL run in the background and SHALL NOT delay the first screen, a key or a refresh.

#### Scenario: First start of the day
- **WHEN** Cader starts and its last recorded check is more than 24 hours old
- **THEN** it requests the newest release once and records the time and the newest release version

#### Scenario: A script install
- **WHEN** a script install of Cader 0.21.1 checks and GitHub's latest stable release is v0.22.0
- **THEN** it records 0.22.0 without asking the winget community repository

#### Scenario: A script install on the preview channel
- **WHEN** a preview-channel script install of Cader 0.22.0-preview.66 checks and GitHub's newest release is the prerelease v0.22.0-preview.67
- **THEN** it records 0.22.0-preview.67 and offers it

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

### Requirement: The update key updates Cader in a new tab
`U` in the sessions and worktrees views SHALL open the What's new dialogue and, when Update now is chosen for a winget or script install, open a Windows Terminal tab that waits for this Cader to exit and updates it as its install kind needs; Cader SHALL then quit. When the update succeeds, the tab SHALL open Cader in a fresh tab that sets its own title and colour, in the Cader profile when it is installed, and close itself. Background sessions SHALL keep running.

#### Scenario: Confirmed update
- **WHEN** an update to 0.10.0 is available to a winget or script install and the user presses `U` and chooses Update now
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
- **THEN** no dialog opens and the status line says that Cader is up to date or that the check is off

## ADDED Requirements

### Requirement: The update key asks before it answers
When the check is on and this copy follows releases, `U` SHALL ask for the newest release unless it was asked in the last five minutes, and SHALL answer from what is then known, without stopping the console from being used. It SHALL say there is nothing newer only with the running version and when the source was asked.

#### Scenario: Published since the last check
- **WHEN** the last check, 20 hours ago, found the running 0.22.0-preview.73, 0.22.0 has been published since, and the user presses `U`
- **THEN** Cader asks for the newest release and the What's new dialogue offers 0.22.0

#### Scenario: Nothing newer
- **WHEN** the user presses `U` on 0.22.0 and the source's newest release is 0.22.0
- **THEN** the status line says 0.22.0 is the newest release and that it was checked just now

#### Scenario: Pressed again at once
- **WHEN** the user presses `U` three minutes after the source was asked, by this console or another
- **THEN** no request is made and the answer says it was checked 3 minutes ago

#### Scenario: Pressed while a check runs
- **WHEN** the user presses `U` while Cader's own check is asking
- **THEN** one request is made and both use its answer

#### Scenario: The source cannot be reached
- **WHEN** the user presses `U`, the request fails and no newer release is recorded
- **THEN** the status line says GitHub could not be asked, and not that this is the newest release

#### Scenario: The source cannot be reached and a release is recorded
- **WHEN** the user presses `U`, the request fails and 0.22.0 is recorded as newer
- **THEN** the What's new dialogue offers 0.22.0

#### Scenario: The answer arrives under a dialogue
- **WHEN** another dialogue is open, or another tab is shown, when the answer finds a newer release
- **THEN** no dialogue opens over it, and the status line says the release is available and to press U

#### Scenario: The check is off
- **WHEN** the user presses `U` with `checkForUpdates` false, `CADER_NO_UPDATE_CHECK` set or in a local build
- **THEN** no request is made
