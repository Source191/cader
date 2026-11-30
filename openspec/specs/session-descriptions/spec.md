# session-descriptions Specification

## Purpose

Lets a person give a session a short text that says what it is for, see it where the session is listed, and change or remove it, without it ever leaving their machine.

## Requirements

### Requirement: A new session can be given a description
The new-session wizard SHALL offer an optional one-line description beside the name, of at most 200 characters, in both its forms. A description that is refused SHALL keep the wizard open on its box and say why. A description that cannot be saved SHALL NOT fail the launch.

#### Scenario: Started with one
- **WHEN** the user names a session fix-123, types Chase the flaky stock import as its description and presses F5
- **THEN** the session starts and its row shows that description once it is listed

#### Scenario: Left blank
- **WHEN** the user leaves the description blank
- **THEN** the session starts and nothing is saved for it

#### Scenario: Too long
- **WHEN** the user pastes 201 characters and presses F5
- **THEN** nothing starts, focus is in the description and the wizard says it is at most 200 characters

#### Scenario: Several lines pasted
- **WHEN** the user pastes two lines
- **THEN** the description holds them on one line, a space between

#### Scenario: The state folder refuses it
- **WHEN** the description cannot be written
- **THEN** the session is started and reported as started

### Requirement: A description shows on hover
A Sessions row with a description SHALL show the whole of it as its tooltip, wrapped, after any sentence that its folder has gone. A row without one SHALL have no tooltip for it.

#### Scenario: Hover
- **WHEN** the mouse rests on the row of a session described as Chase the flaky stock import
- **THEN** the tooltip reads Chase the flaky stock import

#### Scenario: A long one
- **WHEN** the description is 200 characters
- **THEN** the tooltip shows all of it over several lines

### Requirement: i changes a description
On the Sessions tab i SHALL open a box holding the selected session's description; saving it SHALL replace it, and saving it blank SHALL remove it. It SHALL restart nothing.

#### Scenario: Added later
- **WHEN** the user presses i on a session without a description, types one and presses Enter
- **THEN** the row shows it at once and the session carries on undisturbed

#### Scenario: Removed
- **WHEN** the user clears the box and presses Enter
- **THEN** the session has no description

#### Scenario: Cancelled
- **WHEN** the user presses Esc in the box
- **THEN** the description is as it was

### Requirement: A description stays with its session
A description SHALL stay with its session through a stop, a rename, a resume and a move to the background with b, SHALL be removed when the session is deleted with d, and SHALL be forgotten when its session has not been listed for 30 days.

#### Scenario: Renamed
- **WHEN** a described session is renamed with r
- **THEN** it has the same description under its new name

#### Scenario: Deleted
- **WHEN** a described session is deleted with d
- **THEN** its description is gone from the state folder

#### Scenario: Not listed for a month
- **WHEN** Cader starts and lists its sessions, and a description saved 31 days ago belongs to none of them
- **THEN** that description is forgotten

#### Scenario: Not listed for a day
- **WHEN** a description's session is missing from the listing and it was saved a day ago
- **THEN** the description is kept

### Requirement: A description stays on the machine
A description SHALL be kept only in Cader's state folder, and SHALL NOT be given to Claude Code, written to the diagnostic log or the crash file, or put in a problem report.

#### Scenario: A problem report
- **WHEN** the user opens Report a problem with a described session listed
- **THEN** no line of the report holds any part of the description
