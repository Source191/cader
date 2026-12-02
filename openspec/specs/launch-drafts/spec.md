# launch-drafts Specification

## Purpose

What the new-session wizard holds (the name, description, opening prompt and choices) is kept as a launch draft from the moment Start is pressed until its session has started, so a launch that fails or finds the workspace untrusted loses nothing typed; the wizard offers the drafts again, and each can be discarded in one key.

## Requirements

### Requirement: A launch is saved as a draft until its session starts
When the wizard's Start launches a session, Cader SHALL first save a launch draft of what the wizard holds (folder, directory, name, description and opening prompt as typed, Where, base, Before branching) and when it was saved. It SHALL forget the draft once the session has started, and leave it saved when the launch fails, finds the workspace untrusted or never finishes.

#### Scenario: A started session leaves no draft
- **WHEN** the user starts fix-tests with an opening prompt and the session starts
- **THEN** no draft is left for that folder

#### Scenario: A failed launch keeps the draft
- **WHEN** the user starts fix-tests with an opening prompt and a description, and Claude Code refuses the start with an error
- **THEN** a draft holding the name, prompt, description and choices is saved, and the status line reads `Could not start: <the error> Your draft is kept: press n to try again.`

### Requirement: A folder keeps one draft
Saving a draft SHALL forget any other draft for the same folder, and the draft the wizard showed when Start was pressed.

#### Scenario: One draft per folder
- **WHEN** a launch in Northwind.Orders fails twice, first as fix-tests and then as fix-orders
- **THEN** only the fix-orders draft is kept for Northwind.Orders

#### Scenario: Started from another draft
- **WHEN** the wizard shows a draft for Northwind.Orders and the user chooses Northwind.Billing instead and starts
- **THEN** the Northwind.Orders draft is forgotten, whatever becomes of the new launch

### Requirement: A draft that cannot be saved never stops the launch
When the draft cannot be saved, the launch SHALL carry on as it would without drafts.

#### Scenario: The draft cannot be saved
- **WHEN** Cader's state folder refuses the draft's file
- **THEN** the launch carries on as before, the failure is recorded in the diagnostic log with no text from the draft, and no status line says a draft is kept

### Requirement: The wizard opens on the newest draft it can offer
`n` SHALL open the wizard filled in from the newest draft whose folder it can offer: for `n` anywhere, a draft whose folder is among the repository list's choices; for `n` on a Worktrees row, a draft for that row's folder only. Filling in SHALL select the draft's folder, set the name, description, prompt, Where, base and Before branching to the draft's, and put focus in the name. With no draft to offer, the wizard SHALL open as it always has.

#### Scenario: Retry after a failed launch
- **WHEN** a launch of fix-tests in Northwind.Orders failed and the user presses n
- **THEN** the wizard opens with Northwind.Orders selected and the name, description, prompt and choices of fix-tests filled in

#### Scenario: A worktree row's draft
- **WHEN** a launch from n on the Northwind.Orders-fix-tests row failed, and the user presses n on that row again
- **THEN** the wizard for that folder opens with the draft filled in, and n on any other row opens it empty

#### Scenario: A folder no longer listed
- **WHEN** the only draft is for a repository no longer under any repository root
- **THEN** n opens the wizard empty

### Requirement: The wizard's title says a draft is shown
While a draft is shown, the wizard's title SHALL name it and when it was saved, in local time: `New session: draft for <folder>, saved <time>` for `n` anywhere and `New session in <folder>: draft saved <time>` on a Worktrees row, where the time reads `HH:mm today` for today and `d MMMM yyyy HH:mm` otherwise. With more than one draft to offer it SHALL say which: `draft 2 of 3 for <folder>`.

#### Scenario: One draft today
- **WHEN** the wizard shows a draft for Northwind.Orders saved at 17:15 today
- **THEN** its title reads `New session: draft for Northwind.Orders, saved 17:15 today`

#### Scenario: Several drafts
- **WHEN** three drafts can be offered and the second is shown, saved on 1 December 2026 at 09:40
- **THEN** its title reads `New session: draft 2 of 3 for <folder>, saved 1 December 2026 09:40`

### Requirement: A draft is discarded in one key
While a draft is shown, the wizard SHALL show a Discard draft (F8) button that forgets the shown draft and shows the next one, or with none left clears the name, description and prompt and puts Where, the base and Before branching back to the saved settings. With no draft shown the button SHALL not show and F8 SHALL do nothing. Esc and Cancel SHALL never forget a draft.

#### Scenario: Discard the only draft
- **WHEN** the wizard shows the only draft and the user presses F8
- **THEN** the draft is forgotten, the name, description and prompt are empty, the choices are the saved settings' and the title is `New session`

#### Scenario: Discard one of several
- **WHEN** the wizard shows draft 1 of 2 and the user presses F8
- **THEN** that draft is forgotten and the other is shown, titled as the only draft

#### Scenario: Cancel keeps the draft
- **WHEN** the wizard shows a draft and the user presses Esc
- **THEN** the wizard closes and the draft is still offered the next time

### Requirement: Several drafts are stepped through in one key
While more than one draft can be offered, the wizard SHALL show a Next draft (F6) button that shows the next draft, newest first and round again to the first. Otherwise the button SHALL not show and F6 SHALL do nothing.

#### Scenario: Next draft
- **WHEN** the wizard shows draft 2 of 2 and the user presses F6
- **THEN** draft 1 of 2 is shown

### Requirement: A draft unused for 30 days is forgotten
A draft saved more than 30 days ago SHALL be forgotten when the wizard next reads the drafts, and never offered.

#### Scenario: An old draft
- **WHEN** the only draft was saved 31 days ago and the user presses n
- **THEN** the wizard opens empty and the draft's file is gone

### Requirement: A draft holds only what was typed and chosen
A draft SHALL be kept in Cader's own state folder, readable only as the state files are, and nothing from it SHALL reach the diagnostic log.

#### Scenario: Nothing from a draft is logged
- **WHEN** a draft is saved, restored, used or discarded
- **THEN** the diagnostic log holds no name, description, prompt or folder from it
