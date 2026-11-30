# Spec Delta

## ADDED Requirements

### Requirement: r and R reset settings
On the Config tab r SHALL reset the selected setting and R every setting, each after asking. On a setting already at its default, on a setup row and on an account row r SHALL change nothing and the status line SHALL say why, as R SHALL when every setting is at its default.

#### Scenario: r on a root
- **WHEN** there are two roots and the user presses r on either
- **THEN** the question names both and the default root

#### Scenario: r on a setup row
- **WHEN** the user presses r on Claude bell
- **THEN** nothing is asked and the status line says only settings are reset

#### Scenario: Already the default
- **WHEN** Worktrees refresh is every 15 seconds and the user presses r on it
- **THEN** nothing is asked and the status line says it is already the default

## MODIFIED Requirements

### Requirement: The Config tab's counts and keys
Beside the tab titles the Config tab SHALL count its settings and, when any is missing, the setup to do, the latter in amber. Its key bar's first row SHALL name the edit and reset keys, its second the folder and view keys. c SHALL copy a path value whole; f SHALL open a folder value in the editor, the file itself for the Settings file and both diagnostic log file rows, and the folder holding any other file value; on a value that is not a path both SHALL say so.

#### Scenario: Counts
- **WHEN** there are two roots and the Windows Terminal profiles are not set up
- **THEN** the counts read 11 settings · 1 to set up, the second part in amber

#### Scenario: Copy a long root
- **WHEN** a repository root row's value is elided and the user presses c
- **THEN** the clipboard holds the full path

#### Scenario: Open the settings file's folder
- **WHEN** the user presses f on Settings file
- **THEN** `config.json` itself opens in the editor chosen in settings, where it used to open the folder holding it

#### Scenario: Open the diagnostic log
- **WHEN** `cader.log` exists and the user presses f on Diagnostic log file
- **THEN** `cader.log` opens in the editor chosen in settings, whether or not the Diagnostic log setting is on

#### Scenario: Copy the log file's path
- **WHEN** the user presses c on Diagnostic log file
- **THEN** the clipboard holds the full path of `cader.log` and the status line says it was copied

#### Scenario: The log file does not exist
- **WHEN** `cader.log` does not exist and the user presses f on Diagnostic log file
- **THEN** no editor is started and the status line says the log file does not exist yet and that Diagnostic log turns it on

#### Scenario: The editor cannot be found
- **WHEN** the chosen editor cannot be found and the user presses f on Settings file
- **THEN** nothing is started and the status line says which editor could not be found and that Open folder with chooses another, as it does for a folder

#### Scenario: Another file value keeps opening its folder
- **WHEN** the user presses f on Windows Terminal profiles while it reads installed
- **THEN** the folder holding the fragment opens in the editor

#### Scenario: The key bar names the clear
- **WHEN** the user shows the Config tab
- **THEN** the key bar's first row reads Enter Edit, r Reset and R Reset all, and its second c Copy, f Open folder, d Clear log, / Filter, ? Help, ! Report and q Quit

#### Scenario: c on an interval
- **WHEN** the user presses c on Sessions refresh
- **THEN** nothing is copied and the status line says the value is not a path, as for Default base

### Requirement: The refresh rows read as intervals
The Sessions refresh and Worktrees refresh rows SHALL read every second, every N seconds, or off for 0. Each row's tooltip SHALL say what the tab refreshes and when, that 0 turns the timer off while showing the tab, an action and F5 still refresh it, and that Enter changes it. The Sessions refresh tooltip SHALL also say that, while it is off, a change Claude Code records still lists them, so the bell for a session that starts waiting still rings.

#### Scenario: One second
- **WHEN** `sessionsRefreshSeconds` is 1
- **THEN** the Sessions refresh row reads every second

#### Scenario: Off
- **WHEN** `worktreesRefreshSeconds` is 0
- **THEN** the Worktrees refresh row reads off

#### Scenario: Hover on Sessions refresh
- **WHEN** the mouse rests on the Sessions refresh row
- **THEN** the tooltip says how often the sessions are listed, that 0 turns the timer off, that a change Claude Code records still lists them, the bell with it, and that Enter changes it
