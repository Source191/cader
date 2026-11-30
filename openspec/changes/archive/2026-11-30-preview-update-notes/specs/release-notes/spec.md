## MODIFIED Requirements

### Requirement: The package carries the release notes
Every release's zip SHALL hold the changelog as a file beside the executable, and Cader SHALL read its own release notes from it. Notes for a newer release SHALL be read from the changelog at that release's tag on GitHub. Cader SHALL never show Internal entries from either, and SHALL show Unreleased entries only before an update to a prerelease.

#### Scenario: Notes for the newest release
- **WHEN** 0.21.0 is the newest release
- **THEN** the notes Cader records for it are read from the changelog at tag v0.21.0, with the 0.21.0 section and the sections before it

#### Scenario: Internal entries stay hidden
- **WHEN** the 0.21.0 section has two Fixed entries and three Internal entries
- **THEN** Cader's notes for 0.21.0 show the two Fixed entries and none of the Internal ones

#### Scenario: Notes inside the tool
- **WHEN** 0.21.0 is installed
- **THEN** the installed folder holds the same notes for Cader to read without a network request

#### Scenario: Unreleased entries of a prerelease
- **WHEN** 0.22.0-preview.73 is the newest release and its changelog's Unreleased section has entries
- **THEN** the notes Cader records for it keep those entries, and they read back from the record

## ADDED Requirements

### Requirement: The What's new dialogue lists a preview's new entries
When the newest release offered is a prerelease, the What's new dialogue before an update SHALL start with a section headed with its version and "(preview)", holding the Unreleased entries of the changelog at its tag that the running copy's own changelog does not already hold under the same heading with the same text, Internal entries left out. Any stable releases between the two versions SHALL follow it, as for a stable update.

#### Scenario: From one preview to the next
- **WHEN** Cader 0.22.0-preview.72 runs, the changelog at v0.22.0-preview.73 has three Unreleased entries outside Internal, two of which are in 0.22.0-preview.72's own changelog with the same heading and text, and the user presses U
- **THEN** the dialogue lists a section headed 0.22.0-preview.73 (preview) holding only the third entry under its heading

#### Scenario: From a stable release to a preview
- **WHEN** Cader 0.21.0 runs on the preview channel, 0.21.1 is released and an update to 0.22.0-preview.5 is offered with its notes recorded
- **THEN** the dialogue lists the 0.22.0-preview.5 (preview) section, then the 0.21.1 entries

#### Scenario: The running copy's notes cannot be read
- **WHEN** an update to 0.22.0-preview.73 is available with its notes recorded, and the changelog beside the running program is missing
- **THEN** the dialogue says some of the changes may already be in this copy and lists every Unreleased entry of 0.22.0-preview.73 outside Internal

#### Scenario: The start-up dialogue is unchanged
- **WHEN** Cader 0.22.0-preview.73 starts for the first time after 0.22.0-preview.72 ran
- **THEN** no What's new dialogue opens

### Requirement: Unread notes are told apart from notes with nothing new
The What's new dialogue before an update SHALL say the notes could not be read only when no notes were recorded for the newest release. Notes that were read but name no change shown between the two versions SHALL be said to hold no changes you would notice.

#### Scenario: Nothing new in a preview
- **WHEN** every Unreleased entry of the newest preview outside Internal is already in the running copy's own changelog
- **THEN** the dialogue says there are no changes you would notice, not that the notes could not be read

#### Scenario: Notes with nothing in the range
- **WHEN** an update to 0.21.1 is available and its recorded notes were read but hold no section after the running version
- **THEN** the dialogue says there are no changes you would notice, not that the notes could not be read
