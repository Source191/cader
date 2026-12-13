# settings Specification

## Purpose
Lets the user see and change where Cader looks for repositories, where it puts new worktrees, which editor opens a folder and how new worktrees branch, from inside Cader or by editing one file.

## Requirements

### Requirement: Settings live in one file with defaults
Cader SHALL keep its settings in `config.json` in its state folder: the repository roots, the worktree root, the editor, the default worktree base, the default place for a new session, whether the diagnostic log is written to a file, whether session tabs run the PowerShell profile, and the Sessions and Worktrees refresh intervals.

#### Scenario: The default place by hand
- **WHEN** `config.json` holds `defaultPlace` of `CurrentBranch`
- **THEN** the wizard opened with n starts on Current branch

#### Scenario: The diagnostic log by hand
- **WHEN** `config.json` holds `diagnosticLog` of `true`
- **THEN** Cader writes its diagnostic log to `%LOCALAPPDATA%\Cader\cader.log` from its first event, and the Config tab's Diagnostic log row reads on

### Requirement: A setting that cannot be read falls back to its default
A missing, corrupt or unreadable file, a number where a base or place name belongs, or a missing property SHALL read as the default.

#### Scenario: File from an earlier version
- **WHEN** `config.json` holds only `repositoryRoots` of `D:\work` and `defaultBase` of `Head`
- **THEN** Cader scans `D:\work`, branches from HEAD, puts new worktrees under `D:\worktrees`, opens folders in VS Code and opens the wizard on New worktree

#### Scenario: Corrupt file
- **WHEN** `config.json` is not valid JSON
- **THEN** Cader starts with every default and does not exit

#### Scenario: A path holding a NUL character
- **WHEN** `config.json` holds `repositoryRoots` of `C:\Users\me\source\repos` and a second root whose text holds a NUL character, and a `worktreeRoot` whose text holds one too
- **THEN** Cader starts, scans `C:\Users\me\source\repos` alone, puts new worktrees under `C:\Users\me\source\worktrees`, and does not exit

#### Scenario: A number where a name belongs
- **WHEN** `config.json` holds `repositoryRoots` of `D:\work` and `defaultBase` of `7`
- **THEN** Cader starts with every default, as it does for a corrupt file, the Config tab draws and the wizard opens, and nothing exits

#### Scenario: A file Cader may not read
- **WHEN** `config.json` exists but the user's account is denied reading its contents
- **THEN** Cader starts with every default and does not exit

#### Scenario: Not a true or false
- **WHEN** `config.json` holds `diagnosticLog` of `"yes"`
- **THEN** Cader starts with every default, as it does for a corrupt file, and writes no log file

### Requirement: The defaults
The defaults SHALL be: roots `<home>\source\repos`, worktree root `worktrees` beside the first repository root, editor VS Code, base the remote default branch, place a new worktree, diagnostic log off, sessions every 30 seconds and worktrees every 15 seconds.

#### Scenario: No settings file
- **WHEN** Cader starts and `config.json` does not exist
- **THEN** it scans `C:\Users\me\source\repos`, puts new worktrees under `C:\Users\me\source\worktrees`, opens folders in VS Code, branches new worktrees from origin's default branch, opens the wizard on New worktree, lists the sessions every 30 seconds and rescans the shown Worktrees tab every 15 seconds

### Requirement: The editor is a preset or a custom command
The editor setting SHALL be one of the presets VS Code, Visual Studio, Rider and Explorer, or a custom executable, named by its full path, with arguments in which `{folder}` stands for the folder to open. Visual Studio SHALL open the folder in the newest installed Visual Studio.

#### Scenario: Custom editor
- **WHEN** the editor is the executable `C:\Tools\subl.exe` with arguments `-n {folder}`
- **THEN** the setting is kept and names that executable and those arguments

#### Scenario: Custom editor without a placeholder in the file
- **WHEN** `config.json` names a custom editor whose arguments are `-n`
- **THEN** the editor reads as VS Code

#### Scenario: Custom editor by bare name in the file
- **WHEN** `config.json` names a custom editor whose executable is `subl` with arguments `{folder}`
- **THEN** the editor reads as VS Code, because a bare name would be searched for in the folder Cader was started from

#### Scenario: Cursor in an old file
- **WHEN** `config.json` names the preset Cursor and the repository root `D:\work`
- **THEN** the editor reads as VS Code, the Open folder with row and its dialog show VS Code, and `D:\work` is still the repository root

#### Scenario: Visual Studio in an old file
- **WHEN** `config.json` names the preset VisualStudio and the repository root `D:\work`
- **THEN** the editor reads as Visual Studio, the Open folder with row shows Visual Studio, and `D:\work` is still the repository root

#### Scenario: Visual Studio opens the folder
- **WHEN** the editor is Visual Studio and the user presses f on a worktree row
- **THEN** the newest installed Visual Studio opens that worktree's folder

#### Scenario: The dialog's words
- **WHEN** the user presses Enter on the Open folder with row
- **THEN** the dialog's choice is captioned "Open folder with", lists VS Code, Visual Studio, Rider, Explorer and Custom, and the f key's bar item reads Open folder

### Requirement: Settings can be edited from either view
The settings SHALL be shown and edited on the Config tab, a row at a time: the repository roots together, one per line, and the worktree root, the editor and the default worktree base each in a dialog for that one value, the update check by Enter on its row. Esc SHALL close a dialog without changing anything. No other key SHALL open a settings dialog.

#### Scenario: Open settings
- **WHEN** the user presses Right from the Worktrees tab, or clicks the Config title
- **THEN** the Config tab shows the current roots, worktree root, editor, default base and update check

#### Scenario: Cancel
- **WHEN** the user changes the worktree root in its dialog and presses Esc
- **THEN** `config.json` is unchanged and the Worktree root row still shows the old worktree root

#### Scenario: The comma key
- **WHEN** the user presses , on any tab
- **THEN** nothing opens and nothing changes

### Requirement: Settings are validated before they are saved
A setting's dialog SHALL refuse to save, name the problem and keep the dialog open when a repository root is not a full path, does not exist or is already a root, or when the worktree root is not a full path. A worktree root that does not exist yet SHALL be accepted. Saving the repository roots dialog with no root left SHALL be refused. Whether a repository root's folder or a custom editor's executable exists SHALL be checked only by the dialog that edits it, so a folder or file that has gone since it was saved never stops another setting being saved. A refusal SHALL keep the focus on a field the dialog shows.

#### Scenario: Batch file editor
- **WHEN** the user enters `C:\Tools\edit.cmd` as a custom editor's executable
- **THEN** nothing is saved and the dialog says a batch file cannot be used as the editor

#### Scenario: Bare-name editor
- **WHEN** the user enters `subl` as a custom editor's executable
- **THEN** nothing is saved and the dialog says the executable must be a full path

#### Scenario: Missing root
- **WHEN** the user enters `D:\nowhere` as a repository root and that folder does not exist
- **THEN** nothing is saved and the dialog says `D:\nowhere` does not exist

#### Scenario: Relative worktree root
- **WHEN** the user enters `worktrees` as the worktree root
- **THEN** nothing is saved and the dialog says the worktree root must be a full path

#### Scenario: New worktree root
- **WHEN** the user enters `D:\worktrees`, which does not exist yet
- **THEN** the settings are saved

#### Scenario: No root left
- **WHEN** the user deletes every line of the repository roots dialog and presses F5
- **THEN** nothing is saved and the dialog asks for a repository root

#### Scenario: A saved root has gone
- **WHEN** the saved repository roots include `D:\work`, which no longer exists, and the user changes Sessions refresh from 5 to 2 and presses F5
- **THEN** the settings are saved with Sessions refresh 2 and the repository roots unchanged

#### Scenario: A saved custom editor has gone
- **WHEN** the saved editor is a custom editor whose executable `E:\Tools\subl.exe` no longer exists, and the user changes Default place and presses F5
- **THEN** the settings are saved with the new place and the custom editor unchanged

#### Scenario: Another setting is refused
- **WHEN** `config.json` lists `D:\work` twice as a repository root and the user changes Worktrees refresh and presses F5
- **THEN** nothing is saved, the dialog stays open and says `D:\work` is already a root, and the cursor stays in the Worktrees refresh box

### Requirement: Saved settings apply without a restart
Saving SHALL write `config.json` and SHALL make every later scan, wizard, worktree creation, editor launch, diagnostic event, refresh timer and the Config tab use the saved values, without restarting Cader. Saving SHALL keep the file readable by hand, with the property names `repositoryRoots`, `worktreeRoot`, `editor`, `defaultBase`, `diagnosticLog`, `sessionsRefreshSeconds` and `worktreesRefreshSeconds`.

#### Scenario: Add a root
- **WHEN** the user adds `D:\work` as a second repository root and saves
- **THEN** the Config tab lists both roots at once, and the next worktree scan and the next wizard include repositories under `D:\work`

#### Scenario: Change the worktree root
- **WHEN** the user sets the worktree root to `D:\worktrees` and saves, then starts a session in a new worktree
- **THEN** the worktree is created under `D:\worktrees`

#### Scenario: Turn the diagnostic log on
- **WHEN** the user turns Diagnostic log on and then stops a session
- **THEN** `config.json` holds `"diagnosticLog": true` and `cader.log` gains the line for the stop, without a restart

#### Scenario: Slow the sessions listing
- **WHEN** the sessions are listed every 5 seconds and the user saves Sessions refresh as 30
- **THEN** `config.json` holds `"sessionsRefreshSeconds": 30`, and from then on the timer lists the sessions every 30 seconds, without a restart

### Requirement: An editor Cader cannot use reads as VS Code
A custom editor whose arguments do not contain `{folder}`, whose executable is not a full path, or whose executable is a `.cmd` or `.bat` file SHALL be refused when saved from its dialog and SHALL read as VS Code when found in the file; a preset name the file holds that Cader no longer offers SHALL read as VS Code with every other setting kept. A custom editor in the file whose executable does not exist SHALL be kept as it is, so the editor key reports it rather than another editor opening.

#### Scenario: A batch file in the file
- **WHEN** `config.json` names a custom editor whose executable is `C:\Tools\edit.bat` with arguments `{folder}`
- **THEN** the editor reads as VS Code and the other settings are kept

#### Scenario: A custom executable gone from the file
- **WHEN** `config.json` names a custom editor whose executable is `E:\Tools\subl.exe` with arguments `{folder}` and drive E: is not attached
- **THEN** the editor reads as that custom editor and the Open folder with row shows it

### Requirement: The editor's words say it opens a folder
The Config tab's row and its dialog SHALL caption the editor choice as what opens a folder, and the folder key's hint SHALL say it opens the folder.

#### Scenario: The Config tab's row
- **WHEN** the Config tab is shown
- **THEN** the editor's row reads Open folder with

### Requirement: A custom editor is checked before it is saved
The Open folder with dialog SHALL refuse to save, name the problem and stay open when a custom editor has no executable, an executable that is not a full path, an executable ending `.cmd` or `.bat` (Windows runs batch files through cmd.exe, which would parse the folder path), an executable that does not exist, or no `{folder}` in its arguments.

#### Scenario: No placeholder
- **WHEN** the user enters `C:\Tools\subl.exe` with the arguments `-n` as a custom editor and presses F5
- **THEN** nothing is saved, the dialog stays open and says the arguments need `{folder}`

#### Scenario: Missing executable
- **WHEN** the user enters `C:\Tools\subl.exe` with the arguments `-n {folder}` as a custom editor, no such file exists, and the user presses F5
- **THEN** nothing is saved, the dialog stays open and says `C:\Tools\subl.exe` does not exist

### Requirement: Rider opens the newest installed Rider
When the editor is Rider, the folder SHALL open in the newest of the installed Riders found under Program Files, in JetBrains Toolbox's apps folder, or in a folder of the user's own Programs folder (`%LOCALAPPDATA%\Programs`, where Toolbox 2.0 and later install), comparing the numbers in their install folders as numbers rather than as text, with the same answer whatever the culture of the machine.

#### Scenario: A two-digit release
- **WHEN** the editor is Rider and both JetBrains Rider 2025.9 and JetBrains Rider 2025.10 are installed under Program Files
- **THEN** pressing f on a worktree row opens it in JetBrains Rider 2025.10

#### Scenario: Toolbox builds
- **WHEN** the editor is Rider and Toolbox holds Rider builds 253.99 and 253.100 in one channel
- **THEN** pressing f on a worktree row opens it in build 253.100

#### Scenario: Toolbox 2 install
- **WHEN** the editor is Rider and the only Rider is `C:\Users\me\AppData\Local\Programs\Rider\bin\rider64.exe`
- **THEN** pressing f on a worktree row opens it in that Rider

### Requirement: The Open folder with dialog marks presets it cannot find
The Open folder with dialog SHALL look for each preset's editor as it opens, without holding up the dialog, and once it has looked SHALL show `(not found)` after each preset it could not find. Explorer and Custom SHALL never be marked. A preset marked not found SHALL still be chosen and saved without a problem.

#### Scenario: Rider not installed
- **WHEN** the user presses Enter on the Open folder with row and no Rider is installed
- **THEN** the dialog lists Rider (not found) and the other presets as they are

#### Scenario: Saving a missing preset
- **WHEN** the user chooses Rider (not found) and presses F5
- **THEN** the setting is saved and the Open folder with row reads Rider

### Requirement: A Custom executable can be browsed for
While Custom is chosen, the Open folder with dialog SHALL offer Browse (F3), which opens a file picker; the file chosen SHALL replace the executable field, and cancelling the picker SHALL leave it unchanged. The chosen file SHALL be checked by F5 like a typed one. Browse SHALL not be offered while a preset is chosen.

#### Scenario: Browse for an executable
- **WHEN** Custom is chosen, the user presses F3 and chooses `C:\Tools\subl.exe`
- **THEN** the executable field reads `C:\Tools\subl.exe` and nothing is saved until F5

#### Scenario: A preset is chosen
- **WHEN** VS Code is chosen in the Open folder with dialog
- **THEN** no Browse button is shown and F3 does nothing

### Requirement: A saved settings file is replaced whole
Saving SHALL write the new `config.json` beside the old one and replace it in one step, so a save that is interrupted leaves the previous settings in place and no partly written file is ever read. Another Cader process reading `config.json` SHALL NOT stop a save, and a save SHALL leave no temporary file behind.

#### Scenario: An interrupted save
- **WHEN** Cader is ended while it is saving the repository roots `C:\Users\me\source\repos` and `D:\work`
- **THEN** the next start reads either the roots as they were before the save or both new roots, never no roots

#### Scenario: Another process is reading the file
- **WHEN** `cader here` is reading `config.json` as the console saves a new worktree root
- **THEN** the save completes, the new worktree root is read by the next reader, and only `config.json` is left in the state folder

### Requirement: A hand-edited settings file is read leniently but not twice
A `config.json` that names the same property twice SHALL read as a corrupt file does, every setting its default. A property Cader does not know SHALL be ignored and every other setting kept, so a file written by a newer or older version still reads. A property's name SHALL be matched whatever its letter case.

#### Scenario: A setting named twice
- **WHEN** `config.json` holds `repositoryRoots` of `D:\work` and then `repositoryRoots` again of `E:\other`
- **THEN** Cader starts with every default, as it does for a corrupt file, and does not exit

#### Scenario: A property Cader does not know
- **WHEN** `config.json` holds `repositoryRoots` of `D:\work` and a `theme` property no version of Cader writes
- **THEN** Cader scans `D:\work` and the other settings read as their defaults

#### Scenario: A file from a newer version
- **WHEN** a newer Cader has written `config.json` with every setting this version knows and one it does not
- **THEN** this version reads every setting it knows, and a save from the Config tab keeps them

#### Scenario: A name in another letter case
- **WHEN** `config.json` holds `RepositoryRoots` of `D:\work`
- **THEN** Cader scans `D:\work`

#### Scenario: A null where a setting belongs
- **WHEN** `config.json` holds `repositoryRoots` of `D:\work` and `worktreeRoot` of `null`
- **THEN** Cader scans `D:\work` and puts new worktrees under `D:\worktrees`, as it does when `worktreeRoot` is missing

### Requirement: Before branching is kept in the settings file
`config.json` SHALL hold Before branching as `beforeBranching`, one of `Fetch`, `Pull` or `None`, and a file written by Cader SHALL always name it. A missing property SHALL read as `Fetch` and leave every other setting as the file says; a name that is not one of those three, or a number, SHALL read as a corrupt file does, every setting its default, as for the default base. A saved change SHALL apply to the next wizard and launch without a restart.

#### Scenario: File from an earlier version
- **WHEN** `config.json` holds only `repositoryRoots` of `D:\work` and `defaultBase` of `Head`
- **THEN** Before branching reads Fetch origin, Cader scans `D:\work` and branches from HEAD

#### Scenario: Pull by hand
- **WHEN** `config.json` holds `beforeBranching` of `Pull`
- **THEN** the Before branching row reads Pull default branch and the wizard opened with n starts on it

#### Scenario: An unknown value
- **WHEN** `config.json` holds `beforeBranching` of `Rebase` and `repositoryRoots` of `D:\work`
- **THEN** Cader starts with every default, as it does for a corrupt file, so Before branching reads Fetch origin, and nothing exits

#### Scenario: Written back
- **WHEN** the user saves any setting from the Config tab
- **THEN** `config.json` names `beforeBranching` with the current value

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

### Requirement: A refresh interval is checked before it is saved
The Sessions refresh and Worktrees refresh dialogs SHALL each hold one box of seconds. F5 or Save SHALL accept a whole number from 0 to 3600, spaces around it ignored, and SHALL otherwise refuse to save, keep the dialog open and say that the interval is a whole number of seconds from 0 to 3600, where 0 turns the timer off.

#### Scenario: A good interval
- **WHEN** the user types 30 in the Worktrees refresh dialog and presses F5
- **THEN** the setting is saved and the dialog closes

#### Scenario: Off
- **WHEN** the user types 0 in the Sessions refresh dialog and presses F5
- **THEN** the setting is saved and the Sessions refresh row reads off

#### Scenario: Not a number
- **WHEN** the user types 2.5 or ten and presses F5
- **THEN** nothing is saved and the dialog says the interval is a whole number of seconds from 0 to 3600, where 0 turns the timer off

#### Scenario: Too long
- **WHEN** the user types 3601 and presses F5
- **THEN** nothing is saved and the dialog says the same

### Requirement: Settings changes never undo one another
Settings changes SHALL be applied one at a time, each to the settings the change before it saved, so that two changes made in quick succession both take effect.

#### Scenario: Two toggles at once
- **WHEN** the user presses Enter on Check for updates and at once on Diagnostic log, both on
- **THEN** both are off, in the settings file and on the Config tab

### Requirement: A default is not frozen by a save
A saved file SHALL leave out the worktree base, the default place, the update check, the diagnostic log, Before branching and each refresh interval while it is the default, and SHALL always name the repository roots, the worktree root, the editor and the PowerShell profile.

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

### Requirement: A save never writes over a settings file Cader could not read
When `config.json` exists but cannot be read (corrupt, holding a value of the wrong type, or denied), saving any setting SHALL be refused and leave the file as it is, and the status line SHALL say that `config.json` could not be read and to fix or remove it, then save again. A missing `config.json` SHALL still be written by a save.

#### Scenario: A toggle after a hand edit with a typo
- **WHEN** `config.json` holds the roots `C:\Users\me\source\repos` and `D:\work` with a missing comma, Cader has started with every default, and the user turns update checks off on the Config tab
- **THEN** `config.json` is left exactly as it was, and the status line says it could not be read and to fix or remove it, then save again

#### Scenario: A file Cader may not read
- **WHEN** `config.json` exists but the user's account is denied reading its contents and the user saves the settings dialog
- **THEN** nothing is written and the status line says `config.json` could not be read

#### Scenario: No settings file yet
- **WHEN** there is no `config.json` and the user saves a worktree root
- **THEN** `config.json` is written holding it

### Requirement: The PowerShell profile setting is kept in the settings file
`config.json` SHALL hold Run PowerShell profile as `runPowerShellProfile`, `true` or `false`, and a file written by Cader SHALL always name it. A missing property in a file Cader reads SHALL read as `false`; a value that is not `true` or `false` SHALL read as a corrupt file does, every setting its default. A saved change SHALL apply to the next tab Cader opens without a restart.

#### Scenario: Off by hand
- **WHEN** `config.json` holds `runPowerShellProfile` of `false`
- **THEN** the PowerShell profile row reads off and a session's next tab starts PowerShell without the profile

#### Scenario: Not a true or false
- **WHEN** `config.json` holds `runPowerShellProfile` of `"yes"`
- **THEN** Cader starts with every default, as it does for a corrupt file, and nothing exits

#### Scenario: Written back
- **WHEN** Run PowerShell profile is off and the user saves any setting from the Config tab
- **THEN** `config.json` names `runPowerShellProfile` of `false`

#### Scenario: Reset
- **WHEN** Run PowerShell profile is on, the user resets it and answers yes
- **THEN** it reads off and `config.json` names `runPowerShellProfile` of `false`

### Requirement: The PowerShell profile setting is decided once
When the console starts and `config.json` does not name `runPowerShellProfile`, Cader SHALL decide it once, before it records this run, and save it: on when `last-run.json` records an earlier run of Cader, so an install used before keeps the profile in its tabs, and off when no run is recorded, as for a new install. A `config.json` that exists but cannot be read SHALL be left as it is, and the setting SHALL read as off until a save. `cader here` SHALL decide nothing.

#### Scenario: A new install
- **WHEN** the console starts for the first time, with no `config.json` and no `last-run.json`
- **THEN** `config.json` names `runPowerShellProfile` of `false` and the PowerShell profile row reads off

#### Scenario: An upgrade
- **WHEN** the console starts with a `config.json` from an earlier version that names no `runPowerShellProfile` and a `last-run.json` recording 0.26.0
- **THEN** `config.json` names `runPowerShellProfile` of `true`, every other setting is as it was, and the PowerShell profile row reads on

#### Scenario: An upgrade that never saved a setting
- **WHEN** the console starts with no `config.json` and a `last-run.json` recording 0.26.0
- **THEN** `config.json` names `runPowerShellProfile` of `true` and every other setting reads as its default

#### Scenario: Already decided
- **WHEN** the console starts with `config.json` naming `runPowerShellProfile` of `false` and a `last-run.json` recording 0.26.0
- **THEN** the setting stays off and `config.json` is not written

#### Scenario: A file that cannot be read
- **WHEN** the console starts with a `config.json` that is not valid JSON and a `last-run.json` recording 0.26.0
- **THEN** `config.json` is left as it is, every setting reads as its default and the PowerShell profile row reads off

### Requirement: Custom editor arguments survive any save
The custom editor's arguments SHALL read back from the dialog's arguments line exactly as saved: an argument that is empty, holds a space or holds a double quote is shown in double quotes, with a double quote inside written as two. Saving any setting SHALL leave the arguments unchanged.

#### Scenario: A quote in an argument
- **WHEN** the custom editor's arguments are `--title`, `say "hi"` and `{folder}`, and the user saves a new worktree root
- **THEN** the arguments are still `--title`, `say "hi"` and `{folder}`

#### Scenario: An empty argument
- **WHEN** the custom editor's arguments are `-n`, an empty argument and `{folder}`
- **THEN** the arguments line reads `-n "" {folder}` and saving it keeps all three

### Requirement: A setting's dialog saves only its own setting
A setting's dialog SHALL save only the setting it edits (the Open folder with dialog its executable and arguments too), applied to the settings current when the save runs, so a toggle or reset saved while it opened is kept.

#### Scenario: A toggle still being written
- **WHEN** the user turns Check for updates off, and before that is written opens the Worktree root dialog and saves a new worktree root
- **THEN** both are saved: the update check is off and the worktree root is the new one

### Requirement: A repository root listed twice is read once
A repository root that `config.json` lists more than once SHALL be read once, in the place it first appears, so that no setting's dialog is refused for it.

#### Scenario: A root repeated by hand
- **WHEN** `config.json` lists `D:\work` twice and the user saves a new worktree root
- **THEN** the save succeeds and `config.json` lists `D:\work` once

### Requirement: A batch file is refused whatever trails its name
A custom executable SHALL be refused as a batch file when its name ends in `.cmd` or `.bat` once trailing dots and spaces are dropped, because Windows drops them too and runs the file through cmd.exe.

#### Scenario: A trailing dot
- **WHEN** the user saves the custom executable `C:\Tools\edit.cmd.`
- **THEN** the save is refused because it is a batch file
