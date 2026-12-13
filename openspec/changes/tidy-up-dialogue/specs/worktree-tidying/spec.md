## ADDED Requirements

### Requirement: T opens the tidy-up dialog from both tabs
On the Sessions and Worktrees tabs, T SHALL open the tidy-up dialog built from the latest Worktrees scan and the latest session listing, whatever the filter. With nothing to list, T SHALL open nothing and the status line SHALL say there is nothing to tidy up; before the first scan has finished, it SHALL say the worktrees are still being scanned.

#### Scenario: From the Sessions tab
- **WHEN** the user presses T on the Sessions tab and the latest scan lists a gone branch
- **THEN** the tidy-up dialog opens listing that branch

#### Scenario: Nothing to tidy up
- **WHEN** the user presses T and nothing listed looks finished
- **THEN** no dialog opens and the status line says there is nothing to tidy up

#### Scenario: A filter set
- **WHEN** the Worktrees tab is filtered by orders and a gone branch in Northwind.Billing is listed
- **THEN** T's dialog still lists the Northwind.Billing branch

### Requirement: T is on the key bar while there is something to tidy up
The key bar of the Sessions and Worktrees tabs SHALL show T Tidy up in its first row, before n New session, while the latest scan has something to list, and SHALL leave it out otherwise; the help SHALL always list T. Both rows SHALL still fit 120 columns.

#### Scenario: Something to tidy up
- **WHEN** the latest scan lists an empty leftover folder and any row is selected on the Worktrees tab
- **THEN** the first bar row shows T Tidy up before n New session

#### Scenario: Nothing to tidy up
- **WHEN** nothing listed looks finished
- **THEN** neither tab's bar shows T, and ? lists T as opening the tidy-up dialog

### Requirement: The dialog lists what looks finished
The dialog SHALL list, under the headings Worktrees, Branches, Leftover folders and Sessions, each leaving out a heading with no lines: worktrees and branches checked out nowhere whose pull request merged or closed or whose upstream is gone, every orphan, broken or empty folder, and every session whose folder no longer exists. It SHALL NOT list origin rows, elsewhere rows or worktrees and branches still in progress.

#### Scenario: Grouped
- **WHEN** the latest scan has a merged worktree, three gone branches and an empty folder, and one listed session's folder has gone
- **THEN** the dialog shows the four headings in that order with one, three, one and one lines under them

#### Scenario: Work in progress
- **WHEN** a worktree's pull request is open and its upstream exists
- **THEN** it is not listed

### Requirement: Each line is ticked only when nothing on it can be lost
Each line SHALL show a tick box, its name, its repository and its reason. A line SHALL start ticked when nothing on it can be lost, whoever created it and however recently it finished; unticked but tickable when ticking it also removes a stopped session, ignored files outside build output, or something merged less than a day ago, saying which; and not tickable when it needs force or can never be removed, saying why and, where force applies, that D on its row forces it.

#### Scenario: A hand-made gone branch
- **WHEN** the branch spike-refunds, made by hand, is gone from origin and every commit on it is inside its merged pull request's head
- **THEN** its line starts ticked

#### Scenario: A stopped session inside
- **WHEN** a merged worktree's only session fix-123 is stopped
- **THEN** its line starts unticked and says the session fix-123 is deleted with it and its conversation stays in Claude Code's history

#### Scenario: A local settings file
- **WHEN** a merged worktree holds the ignored file .env
- **THEN** its line starts unticked and says one ignored file outside build output would be lost

#### Scenario: Changes in a worktree
- **WHEN** a worktree whose pull request merged has three changed files
- **THEN** its line cannot be ticked and says three changed files would be lost and D on its row forces it

#### Scenario: A running session
- **WHEN** a merged worktree has a running session in it
- **THEN** its line cannot be ticked and says the session is running

#### Scenario: A session whose folder has gone
- **WHEN** the stopped session old-spike's folder no longer exists
- **THEN** its line under Sessions starts ticked and says its folder has gone

### Requirement: The dialog removes the ticked lines when asked
Space SHALL tick or untick the selected line when it can be ticked; Enter or the Tidy up button SHALL close the dialog and remove every ticked line, and Esc or Cancel SHALL close it with nothing removed. Nothing more SHALL be asked. A worktree's stopped sessions SHALL be deleted before the worktree, and a ticked worktree's branch SHALL go with it.

#### Scenario: Tidy up
- **WHEN** the dialog lists four ticked lines and the user presses Enter
- **THEN** all four are removed with no further question, and the status line counts what went as automatic tidying up does, with sessions counted too

#### Scenario: Untick one
- **WHEN** the user unticks one of four ticked lines and presses Enter
- **THEN** three are removed and the unticked one stays

#### Scenario: Tick a worktree with a stopped session
- **WHEN** the user ticks the merged worktree whose stopped session is fix-123 and presses Enter
- **THEN** the session fix-123 is deleted, then the worktree and its branch are removed

#### Scenario: Cancel
- **WHEN** the user presses Esc
- **THEN** the dialog closes and nothing is removed

#### Scenario: Nothing ticked
- **WHEN** the user unticks every line and presses Enter
- **THEN** the dialog closes, nothing is removed and the status line says nothing was ticked

### Requirement: The dialog's choices are judged again as they are carried out
Each ticked line SHALL be judged again as it is removed, by the rules that made it tickable, with the user's tick standing in for Cader's ownership, the day's wait and the minor losses the line named. A line whose facts now need force or forbid removal SHALL be kept and counted as kept in the status line.

#### Scenario: A session started meanwhile
- **WHEN** the user ticks a merged worktree and, before Enter, a session starts running in it
- **THEN** the worktree is kept and the status line says one line was kept and why

### Requirement: The dialog fits the smallest supported terminal
On a 120 x 36 terminal the dialog SHALL show its headings, its lines and its buttons, scrolling the lines with the arrow keys, PageUp and PageDown when there are more than fit, and the selection SHALL step over the headings.

#### Scenario: Forty lines
- **WHEN** the dialog lists forty lines on a 120 x 36 terminal
- **THEN** the buttons stay in view, every line can be reached with the arrow keys, and no heading can be selected
