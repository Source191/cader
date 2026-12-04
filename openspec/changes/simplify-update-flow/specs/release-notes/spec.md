# Spec Delta

## MODIFIED Requirements

### Requirement: The What's new dialogue lists the changes before an update
When an update is available, the update key SHALL open a What's new dialogue listing, newest first, every stable release after the running version up to the newest, each with its Added, Changed, Fixed, Removed and Security entries and their pull request numbers. Its buttons SHALL be Update now and Later, with Update now focused, so Enter updates and Esc does not.

#### Scenario: Two releases behind
- **WHEN** Cader 0.19.0 runs, 0.20.0 and 0.21.0 are recorded with their notes, and the user presses U
- **THEN** the dialogue is titled for an update from 0.19.0 to 0.21.0 and lists the 0.21.0 entries, then the 0.20.0 entries, and nothing from 0.19.0 or earlier

#### Scenario: Update now
- **WHEN** the user chooses Update now, or presses Enter as the dialogue opens
- **THEN** Cader opens the update tab and quits, as the update key did before

#### Scenario: Later
- **WHEN** the user presses Esc or chooses Later
- **THEN** the dialogue closes, nothing is opened and Cader stays on the same view and selection

#### Scenario: Release page
- **WHEN** the dialogue opens before an update
- **THEN** it has no Release page button, only Update now and Later

#### Scenario: The notes could not be read
- **WHEN** an update to 0.21.0 is available but no notes were recorded for it
- **THEN** the dialogue says the notes could not be read, gives `https://github.com/Source191/cader/releases/tag/v0.21.0` as text, and still offers Update now and Later

### Requirement: Cader says what changed once after an update
On the first start of a stable version higher than the stable version that last ran, Cader SHALL open the console at once and say on the status line that it was updated to the running version and to press U to see what's new. The message SHALL stay until it is closed or replaced. Cader SHALL then record the running version, and SHALL say nothing on a later start of the same version. No dialogue SHALL open before the console.

#### Scenario: First start after an update
- **WHEN** 0.19.0 last ran and Cader 0.21.0 starts
- **THEN** the console opens and lists the sessions, and the status line says Cader was updated to 0.21.0 and to press U to see what's new

#### Scenario: Updated with the update key
- **WHEN** Cader 0.19.0 offered 0.21.0, the user chose Update now, and Cader 0.21.0 starts from the update tab
- **THEN** the status line says nothing about the update, because the notes were shown before it

#### Scenario: A newer release installed than the one offered
- **WHEN** Cader 0.19.0 offered 0.21.0, the user chose Update now, the update installed 0.22.0 and Cader 0.22.0 starts
- **THEN** the status line says Cader was updated to 0.22.0, and with nothing newer known U lists 0.22.0 first

#### Scenario: The same version again
- **WHEN** 0.21.0 last ran and Cader 0.21.0 starts
- **THEN** the status line says nothing about an update

#### Scenario: First ever start
- **WHEN** no version is recorded as having run
- **THEN** the status line says nothing about an update and the running version is recorded

#### Scenario: A development build
- **WHEN** Cader `0.21.0-local` starts
- **THEN** the status line says nothing about an update and nothing is recorded

#### Scenario: A version without notes
- **WHEN** 0.19.0 last ran and the notes inside 0.21.0 cannot be read
- **THEN** the status line says nothing about an update, the failure is recorded only in the diagnostic log, and the running version is recorded

### Requirement: Release notes are shown as text only
Cader SHALL treat notes read from GitHub or from the installed folder as text from outside Cader: notes it cannot read SHALL count as no notes, control characters SHALL be removed before they are drawn, and no text from the notes SHALL be opened, run or used to build a URL. The release page's URL SHALL be built from the version alone.

#### Scenario: Escape sequences in the notes
- **WHEN** a note line holds an escape sequence that would change the terminal's title
- **THEN** the dialogue draws the line without the escape character and the terminal's title is unchanged

#### Scenario: A link in the notes
- **WHEN** a note line holds a URL and a hand install chooses Update now
- **THEN** the line is drawn as text, and the release page opened is the GitHub release page built from the version

### Requirement: The whole of each change can be read
The What's new dialogue, before an update or with nothing to update, SHALL be at most 100 columns wide and no wider than the screen, and SHALL wrap each line to its width between words, a change's later lines starting under its text and not under its bullet; a resize SHALL wrap them again. While either is open Up, Down, PageUp, PageDown, Home and End SHALL scroll the text whichever button is focused, as the mouse wheel does, and a scroll bar SHALL show when there is more than fits.

#### Scenario: A long change on a wide screen
- **WHEN** a change is 400 characters long and the screen is 190 columns wide
- **THEN** the dialogue is 100 columns wide and every word of the change is shown, its second line starting under the first line's text

#### Scenario: A narrow screen
- **WHEN** the dialogue opens on a screen 60 columns wide
- **THEN** it is 58 columns wide and no line is cut

#### Scenario: More than fits
- **WHEN** the text has more lines than the dialogue has rows and the user presses PageDown as it opens
- **THEN** the text moves down, a scroll bar shows, and Update now is still focused

#### Scenario: Enter after scrolling
- **WHEN** the user scrolls the dialogue before an update and presses Enter
- **THEN** it closes and Cader updates

#### Scenario: The window is resized
- **WHEN** the window is made narrower while the dialogue is open
- **THEN** the dialogue fits the window and its lines wrap to the new width

## ADDED Requirements

### Requirement: The update key shows what's new when there is nothing to update
When no newer release is known, `U` SHALL open at once a What's new dialogue titled with the running version, listing newest first every release in the notes inside the installed copy up to the running version, with Close alone. On a prerelease or development build the entries its notes hold under Unreleased, Internal ones left out, SHALL come first, headed with the running version and "(preview)". Notes that cannot be read SHALL open no dialogue.

#### Scenario: Reading the history
- **WHEN** Cader 0.25.0 runs, no newer release is known and the user presses U
- **THEN** a dialogue titled What's new in 0.25.0 opens at once and lists 0.25.0, then 0.24.3, and so on to the first release, and Close or Esc returns to the same view and selection

#### Scenario: The check answers behind the notes
- **WHEN** the user presses U on 0.25.0, the check is due, and the source's newest release is 0.25.0
- **THEN** the dialogue opens before the answer, and the status line says 0.25.0 is the newest release and that it was checked just now

#### Scenario: A preview copy
- **WHEN** Cader 0.26.0-preview.2 runs and its notes hold two Unreleased entries outside Internal
- **THEN** the dialogue starts with a section headed 0.26.0-preview.2 (preview) holding those two entries, then 0.25.0

#### Scenario: Notes that cannot be read
- **WHEN** the notes beside the running program are missing and the user presses U with no newer release known
- **THEN** no dialogue opens and the status line gives the check's answer alone
