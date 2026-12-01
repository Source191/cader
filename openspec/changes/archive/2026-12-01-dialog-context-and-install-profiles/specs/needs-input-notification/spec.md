# needs-input-notification Delta

## MODIFIED Requirements

### Requirement: Claude Code's own bell covers attached tabs
The user guide SHALL have one short notifications section that names `cader setup-terminal`, which sets Claude Code's `preferredNotifChannel` to `terminal_bell` and so makes Claude ring the bell in the tab a session is attached in when it finishes a task or pauses for a permission prompt while the user appears away, and says the install script offers it on a first install. The README's getting started SHALL have one step that says how to use the Cader profiles, without the command.

#### Scenario: Attached session needs permission
- **WHEN** a session attached in a Cader-opened tab pauses for a permission prompt while the user is in another tab
- **THEN** Claude Code rings the bell in that tab and Windows Terminal flags it

#### Scenario: Choosing a sound by hand
- **WHEN** the user picks `C:\Windows\Media\Windows Message Nudge.wav` as the Cader profile's bell sound in Windows Terminal's settings
- **THEN** a bell in the Cader tab plays that sound and bells in other profiles keep theirs

#### Scenario: Reading the notifications section
- **WHEN** the user reads the user guide's notifications section
- **THEN** it names `cader setup-terminal` as the one step that sets up both bells, and says the install script offers it

#### Scenario: Reading the getting started
- **WHEN** the user reads the README's getting started
- **THEN** one step says how to open Cader from its profile and what the session profile's bell is for, names no command, and links to the user guide's notifications section
