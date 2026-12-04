# release-notes Specification

## Purpose
Tells a person who installed Cader what each release changes, in words written for them, before they update and once after, from one changelog that also feeds the package and the GitHub Release.

## Requirements

### Requirement: The changelog is the one source of release notes
The repository SHALL keep a `CHANGELOG.md` at its root with an Unreleased section and one section per stable version, newest first, each holding entries under the headings Added, Changed, Fixed, Removed, Security and Internal. Each entry SHALL be one line written for a person using Cader and SHALL end with its pull request number. Internal entries record changes a user cannot see.

#### Scenario: A section for a release
- **WHEN** 0.21.0 adds a key in pull request 171 and fixes a rename in pull request 169
- **THEN** the changelog has a 0.21.0 section with the key under Added ending (#171) and the fix under Fixed ending (#169)

#### Scenario: An internal change
- **WHEN** a pull request only splits files without changing what Cader does
- **THEN** its entry is under Internal, and no notes Cader shows include it

### Requirement: Every pull request to the packaged tool adds a changelog entry
A pull request that changes the packaged tool SHALL change the changelog's Unreleased section, or SHALL add the section for the stable version it raises `Version` to, and the pull request check SHALL fail otherwise. A pull request that raises `Version` to a stable version SHALL leave the changelog with that version's section and an empty Unreleased section.

#### Scenario: A change with no entry
- **WHEN** a pull request changes a file under `src` and leaves `CHANGELOG.md` unchanged
- **THEN** the pull request check fails and says the changelog needs an entry under Unreleased

#### Scenario: A documentation-only change
- **WHEN** a pull request changes only files outside the packaged tool
- **THEN** the changelog check passes without an entry

#### Scenario: A stable release
- **WHEN** a pull request raises `Version` to 0.21.0 and the changelog has no 0.21.0 section
- **THEN** the pull request check fails and says the Unreleased entries need moving to a 0.21.0 section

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

### Requirement: A stable GitHub Release describes everything since the last stable release
The GitHub Release of a stable version SHALL carry that version's changelog section, followed by the generated list of pull requests since the previous stable release rather than since the previous preview, and the version's zip. A prerelease's GitHub Release SHALL keep its generated notes and carry its zip.

#### Scenario: Stable after previews
- **WHEN** 0.21.0 is released after 0.21.0-preview.1 to 0.21.0-preview.9, which followed 0.20.0
- **THEN** the 0.21.0 GitHub Release shows its changelog section, lists every pull request merged since 0.20.0 and carries the 0.21.0 zip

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

### Requirement: Every changelog entry names its pull requests
Each entry the pull request check finds under Unreleased, or in a section the pull request adds, SHALL end with the numbers of the pull requests that made the change, at least one, and the check SHALL fail naming an entry that does not. Entries of earlier releases SHALL be left as they are.

#### Scenario: An entry without a number
- **WHEN** a pull request adds an Unreleased entry that does not end with a number such as (#409)
- **THEN** the pull request check fails and quotes the entry

#### Scenario: Several pull requests
- **WHEN** an entry ends with (#312, #313)
- **THEN** the check passes

#### Scenario: An earlier release
- **WHEN** an entry of 0.21.1 names no pull request
- **THEN** the check passes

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
