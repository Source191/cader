## MODIFIED Requirements

### Requirement: A new worktree is the default launch mode
The wizard opened from the overview SHALL start on the default place setting, a new worktree unless the user has chosen the current branch, and SHALL offer the other as the alternative: a new worktree, or the repository's main checkout on whatever branch is checked out. The wizard opened on a fixed folder SHALL offer no choice and start on that folder's current branch, whatever the setting.

#### Scenario: Accepting the defaults
- **WHEN** the default place is New worktree and the user opens the wizard with `n`, chooses Northwind.Orders, names the session "Fix 123" and accepts the other defaults
- **THEN** the session starts in a new worktree Northwind.Orders-fix-123 under the worktree root, on branch fix-123

#### Scenario: Choosing the current branch
- **WHEN** the user opens the wizard with `n`, chooses Northwind.Orders and switches Where to "Current branch"
- **THEN** the session starts in the repository's main checkout and no worktree is created

#### Scenario: Current branch by default
- **WHEN** the default place is Current branch and the user opens the wizard with `n`, chooses Northwind.Orders and names the session
- **THEN** Where reads Current branch and the session starts in the main checkout unless the user switches it

#### Scenario: Default left in place for a folder that is not a repository
- **WHEN** the default place is New worktree and the user chooses C:\Users\me\source\repos, names the session "cross-repo notes" and presses F5 without changing Where
- **THEN** the session starts in C:\Users\me\source\repos and no worktree is created

#### Scenario: Wizard on a fixed folder
- **WHEN** the default place is New worktree and the user starts a session with `n` on a worktree row
- **THEN** the session starts in that worktree on its current branch and no new worktree is created

#### Scenario: Fixed folder without a tab
- **WHEN** the user starts a session with `n` on a worktree row, types a name and presses F5
- **THEN** the session starts in that worktree and opens in its own tab, as on Enter, because the wizard has no way to start without one

#### Scenario: Fixed folder dialog is compact
- **WHEN** the wizard opens from a worktree row
- **THEN** the dialog shows the directory, the name and description, and the preview from its left edge, with no empty repository column and no opening prompt, and its hint line says Enter or F5 starts and opens in a tab

### Requirement: The wizard chooses what happens before branching
The wizard opened with `n` SHALL offer Before branching, with the choices Fetch origin, Pull default branch and Nothing, under Worktree base and last in Tab order, starting on the saved setting. A choice made there SHALL apply to that launch only and SHALL NOT change `config.json`. The wizard opened on a fixed folder SHALL NOT show it.

#### Scenario: Starts on the setting
- **WHEN** Before branching is saved as Pull default branch and the user opens the wizard with `n`
- **THEN** Before branching reads Pull default branch

#### Scenario: One launch only
- **WHEN** the setting is Fetch origin, the user chooses Nothing in the wizard and starts the session, then opens the wizard again
- **THEN** that launch makes no fetch, `config.json` still says Fetch, and the new wizard reads Fetch origin

#### Scenario: Fixed folder
- **WHEN** the user presses `n` on a worktree row
- **THEN** the wizard shows no Before branching choice

#### Scenario: The base choice no longer says it is stale
- **WHEN** the user opens the wizard with `n`
- **THEN** the Worktree base choice reads origin's default branch, without "as last fetched"

### Requirement: The wizard fits a smaller terminal or says it is too small
The new-session wizard SHALL fit the terminal it opens in, its repository list taking the rows its form leaves, with no control drawn over another. When the terminal is too small for every control and one repository row, the wizard SHALL NOT open, and the status line SHALL name the size the wizard needs and the size the terminal is.

#### Scenario: Windows Terminal's default size
- **WHEN** the user presses n on a 120 by 30 terminal with twelve repositories under the roots
- **THEN** the filter, at least one repository row, every form control and the buttons are on screen, and no control is drawn over another

#### Scenario: Four repositories at 120 by 36
- **WHEN** the user presses n on a 120 by 36 terminal with twelve repositories under the roots
- **THEN** at least four repository rows are listed whole, none of them under the Session name caption

#### Scenario: A narrow pane
- **WHEN** the user presses n on a 70 by 24 terminal
- **THEN** no dialog opens and the status line says the new-session window needs at least 80 columns and its rows, and that this terminal is 70 x 24

#### Scenario: The fixed-folder wizard on a narrow pane
- **WHEN** the user presses n on a worktree row on a 70 by 24 terminal
- **THEN** no dialog opens and the status line says the window needs at least 84 x 17 and this terminal is 70 x 24

## ADDED Requirements

### Requirement: An untrusted workspace is reported, not opened
When starting the session fails because the directory's workspace is not trusted, Cader SHALL open no tab and start nothing, and the status line SHALL say the folder is not trusted yet and how to trust it: open a tab there, run `claude` and accept the trust prompt, then press `n` to start again.

#### Scenario: Workspace not trusted
- **WHEN** the user starts fix-tests with a description in Northwind.Orders, which Claude Code does not trust yet
- **THEN** no tab opens, no session starts, and the status line reads `Could not start: Northwind.Orders is not trusted yet. Open a tab there, run claude and accept the trust prompt, then press n.` in red

#### Scenario: A new worktree made before the refusal
- **WHEN** the untrusted start was for a new worktree fix-tests, which git had already created
- **THEN** the worktree stays, and once the repository is trusted the next start of fix-tests from the wizard reuses it

### Requirement: The session starts under the supervisor with no prompt
Cader SHALL start the session as a named background session in the chosen directory with no opening prompt, so the session waits at its own prompt until it is attached and given one.

#### Scenario: A new session waits for its first prompt
- **WHEN** the user starts fix-tests from the wizard
- **THEN** the session starts idle and waits for input under the given name

#### Scenario: Nothing typed reaches Claude Code but the name
- **WHEN** the user starts fix-tests with the description "Flaky orders suite"
- **THEN** Claude Code is given the name fix-tests and no prompt, and the description is kept by Cader alone

### Requirement: The wizard's keys move through the form to its last field
Tab and Enter SHALL move focus through the wizard in its reading order: from the repository list to the name, from the name to the description, from the description to Where when it is shown, from Where to the base, and from the base to Before branching. Enter in the last field SHALL keep focus there. Enter SHALL never close the wizard or start a session, except in a fixed folder's name field, and only F5 and the Start button SHALL start one.

#### Scenario: Tab from the list
- **WHEN** the user presses Tab on the repository list
- **THEN** focus moves to the name field, as it does on Enter

#### Scenario: Enter on Where
- **WHEN** the user presses Enter on the Where selector
- **THEN** focus moves to the worktree base and the wizard stays open

#### Scenario: Enter on the base
- **WHEN** the user presses Enter on the worktree base selector
- **THEN** focus moves to Before branching and the wizard stays open

#### Scenario: Enter on the last field
- **WHEN** the user presses Enter on Before branching
- **THEN** focus stays there, nothing starts and the wizard stays open

#### Scenario: The hint names F5
- **WHEN** the user opens the wizard with n
- **THEN** the hint line names F5 as starting the session and opening it in a tab, and does not name F6

#### Scenario: Enter in the name
- **WHEN** the user presses Enter in the name of the wizard opened with n
- **THEN** focus moves to the description and the wizard stays open

### Requirement: The wizard reads as one form with no prompt
The wizard opened from the overview SHALL lay its controls out in one column in reading order: the repository filter with its list beneath, the session name with the description beside it, Where, the worktree base, Before branching, the preview, the problem line, the hint, and the buttons Start (F5) and Cancel. The dialog SHALL fit a 120 by 36 terminal with at least four repository rows visible, and Enter SHALL never start a session in it.

#### Scenario: Reading order
- **WHEN** the user opens the wizard with n
- **THEN** the filter is above the repository list, which is above the name and, on the same row, the description, then Where, the base, Before branching and the preview, in one column, with no opening prompt

#### Scenario: Fits the laptop screen
- **WHEN** the wizard opens on a 120 by 36 terminal with twelve repositories under the roots
- **THEN** every control and the buttons are on screen and at least four repositories are listed

#### Scenario: One start button
- **WHEN** the user opens the wizard with n
- **THEN** the buttons are Start (F5) and Cancel, and no button starts a session without opening its tab

#### Scenario: Enter in the last field
- **WHEN** the user presses Enter on Before branching
- **THEN** nothing starts

#### Scenario: The compact form is unchanged
- **WHEN** the user presses n on a worktree row
- **THEN** the compact fixed-folder dialog opens as before, and Enter in its name starts the session and opens its tab

### Requirement: A session can be started from the shell in the current folder
`cader here [name] [-d description]` SHALL start a supervised session in the current folder on its current branch, named after the folder unless a name is given, with the description when given, record the recent repository and the description, attach in the same tab, and exit 0 after a detach, 1 when the start failed or the command line could not be parsed, and 2 when the name or the description is refused.

#### Scenario: Start here
- **WHEN** the user runs cader here fix-tests in a trusted repository
- **THEN** a background session named fix-tests starts there waiting at its own prompt, and the shell is attached to it until Ctrl+Z

#### Scenario: Start here with a description
- **WHEN** the user runs cader here fix-tests -d "Flaky orders suite" in a trusted repository
- **THEN** a background session named fix-tests starts there, and the console shows Flaky orders suite as its description

#### Scenario: A refused name
- **WHEN** the user runs cader here "a;b"
- **THEN** it exits 2 with the sentence for the refused name, and starts nothing

#### Scenario: No prompt option
- **WHEN** the user runs cader here fix-tests -p "Fix the tests"
- **THEN** it is a parse error naming -p, no session starts, and the exit code is 1

#### Scenario: A refused description
- **WHEN** the user runs cader here fix-tests -d with a description the wizard would refuse
- **THEN** it exits 2 with the wizard's sentence for that description, and starts nothing

## REMOVED Requirements

### Requirement: The trust tab starts the session from its draft
**Reason**: There are no launch drafts and no trust tab: an untrusted start says how to trust the folder instead (An untrusted workspace is reported, not opened).
**Migration**: Trust the repository by running `claude` in it once, then start the session from the wizard again.

### Requirement: Untrusted workspaces are handled
**Reason**: Its opening-prompt, draft or trust-tab scenarios no longer hold; replaced by An untrusted workspace is reported, not opened.
**Migration**: None needed beyond the replacement requirement.

### Requirement: The session starts under the supervisor
**Reason**: Its opening-prompt, draft or trust-tab scenarios no longer hold; replaced by The session starts under the supervisor with no prompt.
**Migration**: None needed beyond the replacement requirement.

### Requirement: The wizard's keys move through the form in order
**Reason**: Its opening-prompt, draft or trust-tab scenarios no longer hold; replaced by The wizard's keys move through the form to its last field.
**Migration**: None needed beyond the replacement requirement.

### Requirement: The wizard reads as one form
**Reason**: Its opening-prompt, draft or trust-tab scenarios no longer hold; replaced by The wizard reads as one form with no prompt.
**Migration**: None needed beyond the replacement requirement.

### Requirement: A session can be started from the shell in the current folder, with a description
**Reason**: Its opening-prompt, draft or trust-tab scenarios no longer hold; replaced by A session can be started from the shell in the current folder.
**Migration**: None needed beyond the replacement requirement.
