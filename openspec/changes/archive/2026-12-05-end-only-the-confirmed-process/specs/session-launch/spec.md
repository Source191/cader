## ADDED Requirements

### Requirement: A negated include pattern keeps files out
A `.worktreeinclude` line starting with `!` SHALL keep the files its pattern matches out of a new worktree, whichever other line includes them.

#### Scenario: An excluded secret
- **WHEN** `.worktreeinclude` holds `*.local.json` and `!secret.local.json`, and both `app.local.json` and `config\secret.local.json` are gitignored
- **THEN** only `app.local.json` is copied into the new worktree

### Requirement: Nothing is copied through a link
A file whose folder in the new worktree is a junction or a symbolic link SHALL NOT be copied, so that no included file is written outside the worktree.

#### Scenario: A junction in the worktree
- **WHEN** the new worktree's `config` folder is a junction to another folder and `config\app.local.json` is included
- **THEN** nothing is written to the other folder

### Requirement: A child keeps the account's own variables
A variable that Cader drops from a child's environment SHALL be kept when the user's or the machine's environment sets it to the same value, because the user chose it.

#### Scenario: Git Bash's path set for the account
- **WHEN** the user's environment sets `CLAUDE_CODE_GIT_BASH_PATH` and Cader opens a session's tab
- **THEN** the tab's environment holds the same `CLAUDE_CODE_GIT_BASH_PATH`
