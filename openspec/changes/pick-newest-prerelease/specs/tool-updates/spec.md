## MODIFIED Requirements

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
