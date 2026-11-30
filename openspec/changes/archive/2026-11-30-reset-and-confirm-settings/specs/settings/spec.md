# Spec Delta

## ADDED Requirements

### Requirement: A default is not frozen by a save
A saved file SHALL leave out the worktree base, the default place, the update check, the diagnostic log, Before branching and each refresh interval while it is the default, and SHALL always name the repository roots, the worktree root and the editor.

#### Scenario: Saving something else
- **WHEN** Sessions refresh is the default and the user saves a new root
- **THEN** `config.json` names no `sessionsRefreshSeconds`

#### Scenario: A later default
- **WHEN** a later Cader lists sessions every 60 seconds by default and reads that file
- **THEN** it lists them every 60 seconds

#### Scenario: A file from before
- **WHEN** `config.json` holds `sessionsRefreshSeconds` of 5 from an earlier version and the user saves a new root
- **THEN** `config.json` still holds 5

### Requirement: A changed interval is confirmed
Saving a Sessions refresh or Worktrees refresh that differs from the saved one SHALL ask first, with Save and Keep editing, saying about how many runs an hour it means against now and what each costs when it is shorter, what shows later when it is longer, and what still refreshes when it is off. Keep editing SHALL return to the dialog as typed.

#### Scenario: Faster
- **WHEN** Sessions refresh is 30 and the user types 5 and presses F5
- **THEN** the question says about 720 runs of Claude Code an hour instead of 120, what each costs, and that most changes already show within about two seconds

#### Scenario: Off
- **WHEN** the user types 0 in the Sessions refresh dialog and presses F5
- **THEN** the question says there is no timer, that a change Claude Code records, showing the tab, an action and F5 still list the sessions, and that a change the folder watches miss waits for one of them

#### Scenario: Keep editing
- **WHEN** the user chooses Keep editing
- **THEN** nothing is saved and the dialog still holds what was typed

#### Scenario: Unchanged
- **WHEN** the user presses F5 without changing the interval
- **THEN** nothing is asked and the dialog closes

### Requirement: Settings can be put back to their defaults
Cader SHALL be able to put one setting, or all of them, back to its default after asking, with the value now and the default in the question. The repository roots SHALL be put back together. Nothing but settings SHALL change.

#### Scenario: One setting
- **WHEN** Sessions refresh is 5, the user resets it and answers yes
- **THEN** the sessions are listed every 30 seconds at once and `config.json` names no `sessionsRefreshSeconds`

#### Scenario: Every setting
- **WHEN** the user resets every setting and answers yes
- **THEN** every setting reads as in a new install, and the accounts, recent repositories and created worktrees are as they were

#### Scenario: No
- **WHEN** the user answers no
- **THEN** nothing is saved

## MODIFIED Requirements

### Requirement: The refresh intervals are kept in the settings file
`config.json` SHALL hold the intervals as `sessionsRefreshSeconds` and `worktreesRefreshSeconds`, whole seconds from 0 to 3600, where 0 means that tab has no refresh timer; a file written by Cader SHALL name each only while it is not its default. A missing property, or a whole number outside 0 to 3600, SHALL read as that interval's default and leave every other setting as the file says; a value that is not a whole number SHALL read as a corrupt file does.

#### Scenario: File from an earlier version
- **WHEN** `config.json` holds only `repositoryRoots` of `D:\work`
- **THEN** the sessions are listed every 30 seconds and the shown Worktrees tab rescans every 15 seconds

#### Scenario: A saved five seconds is kept
- **WHEN** `config.json` holds `sessionsRefreshSeconds` of `5`
- **THEN** the sessions are listed every 5 seconds

#### Scenario: Off by hand
- **WHEN** `config.json` holds `worktreesRefreshSeconds` of `0`
- **THEN** the Worktrees tab rescans when it is shown, after an action and on F5, and never on a timer

#### Scenario: Out of range
- **WHEN** `config.json` holds `sessionsRefreshSeconds` of `-1`, `worktreesRefreshSeconds` of `86400` and `repositoryRoots` of `D:\work`
- **THEN** Cader scans `D:\work`, lists the sessions every 30 seconds and rescans the shown Worktrees tab every 15 seconds

#### Scenario: Not a whole number
- **WHEN** `config.json` holds `sessionsRefreshSeconds` of `"fast"` and `repositoryRoots` of `D:\work`
- **THEN** Cader starts with every default, as it does for a corrupt file, and nothing exits

#### Scenario: Written back
- **WHEN** the user saves any setting from the Config tab
- **THEN** `config.json` names `sessionsRefreshSeconds` and `worktreesRefreshSeconds` with the current values, leaving out each that is its default
