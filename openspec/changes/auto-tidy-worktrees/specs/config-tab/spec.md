## MODIFIED Requirements

### Requirement: The Config tab lists the settings
The console SHALL have a third tab, titled Config, whose table has the columns SETTING and VALUE and a row per setting in this order: one row per repository root, the first labelled Repository roots and the others with SETTING blank, then Worktree root, Open folder with, Default base, Before branching, Default place, PowerShell profile, Sessions refresh, Worktrees refresh, Tidy up automatically, Check for updates and Diagnostic log. Each value SHALL be shown whole where it fits and elided in the middle where it does not.

#### Scenario: Default settings
- **WHEN** `config.json` does not exist, no earlier run is recorded and the user shows the Config tab
- **THEN** the rows read Repository roots C:\Users\me\source\repos, Worktree root C:\Users\me\source\worktrees, Open folder with VS Code, Default base origin's default branch, Before branching Fetch origin, Default place New worktree, PowerShell profile off, Sessions refresh every 30 seconds, Worktrees refresh every 15 seconds, Tidy up automatically off, Check for updates on and Diagnostic log off

#### Scenario: Two roots
- **WHEN** the roots are C:\Users\me\source\repos and D:\work
- **THEN** the first row reads Repository roots C:\Users\me\source\repos and the second has SETTING blank and VALUE D:\work

#### Scenario: A custom editor
- **WHEN** the editor is the executable C:\Tools\subl.exe with arguments -n {folder}
- **THEN** the Open folder with row reads C:\Tools\subl.exe -n {folder}

### Requirement: A setting is edited a row at a time
Enter on a Worktree root, Open folder with, Default base, Sessions refresh or Worktrees refresh row SHALL open a dialog for that one value, and Enter on any repository root row a dialog holding every root, one per line, each showing the setting as saved; F5 or Save SHALL check it, name any problem and keep the dialog open, or write `config.json` and close; Esc SHALL close it unchanged. Enter on PowerShell profile, Tidy up automatically, Check for updates or Diagnostic log SHALL turn it on or off and save at once.

#### Scenario: Change the worktree root
- **WHEN** the user selects Worktree root, presses Enter, types D:\worktrees and presses F5
- **THEN** `config.json` holds D:\worktrees, the row reads it at once, and the status line says it was saved

#### Scenario: Cancel an edit
- **WHEN** the user adds D:\work to the repository roots and presses Esc
- **THEN** `config.json` and the row are unchanged

#### Scenario: Turn the update check off
- **WHEN** Check for updates is on and the user presses Enter on it
- **THEN** it reads off, `config.json` says so, and the Last update check row reads off

#### Scenario: Turn the diagnostic log on
- **WHEN** Diagnostic log is off and the user presses Enter on it
- **THEN** it reads on, `config.json` says so, and the status line says the log is now written to the full path of `cader.log`

#### Scenario: Turn the PowerShell profile off
- **WHEN** PowerShell profile is on and the user presses Enter on it
- **THEN** it reads off, `config.json` says so, and the status line says new session tabs now start without the PowerShell profile

#### Scenario: Turn tidying up on
- **WHEN** Tidy up automatically is off and the user presses Enter on it
- **THEN** it reads on, `config.json` says so, and the status line says Cader now removes finished worktrees and branches with nothing to lose after each scan

#### Scenario: Change the worktrees refresh
- **WHEN** the user presses Enter on Worktrees refresh, which reads every 15 seconds, types 60 and presses F5
- **THEN** `config.json` holds `worktreesRefreshSeconds` of 60, the row reads every 60 seconds at once, and the status line says it was saved

#### Scenario: The interval dialog opens on the saved value
- **WHEN** Sessions refresh is off and the user presses Enter on it
- **THEN** the dialog's box holds 0

## ADDED Requirements

### Requirement: The Tidy up automatically row says what it removes
The Tidy up automatically row's tooltip SHALL say that, while on, Cader removes after each scan the worktrees and branches it created that are merged, hold nothing that could be lost and have been finished for a day, and empty leftover folders, and that Enter turns it on or off. Its VALUE SHALL read on or off.

#### Scenario: Hover
- **WHEN** the mouse rests on the Tidy up automatically row
- **THEN** a tooltip says that, while on, Cader removes its own merged worktrees and branches with nothing to lose a day after they finish, and empty leftover folders, and that Enter turns it on or off
