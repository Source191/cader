# session-attach Specification

## Purpose
Lets the user work inside a session from the console, in a Windows Terminal tab of its own that Enter opens or switches to, and stop, delete or bring back sessions, including after a reboot.

## Requirements

### Requirement: Open a session in its own Windows Terminal tab
Enter on a background session is the open-in-tab key. It SHALL open a new tab in the current Windows Terminal window that runs the attach command for the session, starting in the session's working directory and coloured from the palette.

#### Scenario: Tab opened
- **WHEN** the user presses Enter on a background session
- **THEN** a new tab appears with the session's name as its title and the attach command running inside it, and the console stays on screen

#### Scenario: Tab already live
- **WHEN** a Cader-opened tab for that session is still alive and the user presses Enter on it
- **THEN** no second tab is opened, the Windows Terminal tab titled with the session name is selected in the window that owns it, and the status line says Cader switched to it

#### Scenario: Tab already live while the session works
- **WHEN** a Cader-opened tab for the working session fix-123 is still alive, Claude Code has titled it ◐ fix-123, and the user presses Enter on the session
- **THEN** no second tab is opened, that tab is selected, and the status line says Cader switched to it

#### Scenario: Another tab merely containing the name
- **WHEN** a Cader-opened tab for fix-123 is recorded as alive but the only tabs in its window are titled fix-1234, notes on fix-123 and ◐◑ fix-123
- **THEN** none of them is selected, no tab is opened, and the status line says the tab is open but could not be found

#### Scenario: Live tab cannot be found
- **WHEN** a Cader-opened tab for that session is recorded as alive but no tab in its Windows Terminal window is titled with the session's name, alone or after one status glyph and a space
- **THEN** no tab is opened and the status line says the tab is open but could not be found

#### Scenario: Tab closed by hand
- **WHEN** the user closes the session's tab with the terminal's close button and, once the tab's shell has gone, presses Enter on the session before the next refresh
- **THEN** the stale record is dropped, a new tab opens, and the status line says a tab was opened, not switched to

#### Scenario: Earlier record dropped
- **WHEN** a record for the session remains from a tab that has gone and the user presses Enter on the session
- **THEN** the new tab's record is the only one for the session and the old record's colour is free again

#### Scenario: Empty session
- **WHEN** the user presses Enter on a running background session that has never been sent a message
- **THEN** its tab shows that session's own prompt, not an agent list, and Ctrl+Z in it closes the tab as for any session

#### Scenario: o is not a key
- **WHEN** the user presses o on a background session
- **THEN** nothing happens and no tab is opened

### Requirement: The tab is titled with the session name
The tab SHALL be titled with the session name, with application title changes suppressed and Claude Code's own terminal title updates turned off in it, so the title stays the session name while the session works.

#### Scenario: Title stays the name while the session works
- **WHEN** the session fix-123, open in its Cader tab, starts working on a prompt
- **THEN** the tab's title stays fix-123, with no status glyph before it

### Requirement: The tab uses the Cader session profile when it is installed
The tab SHALL open in the "Cader session" profile when Cader's Windows Terminal fragment is installed, otherwise in the default profile.

#### Scenario: Tab opened with the setup profile
- **WHEN** `cader setup-terminal` has installed the fragment and the user presses Enter on a background session
- **THEN** the new tab uses the "Cader session" profile, so a bell in it plays that profile's sound

#### Scenario: Tab opened without the setup profile
- **WHEN** the fragment is not installed and the user presses Enter on a background session
- **THEN** the new tab uses Windows Terminal's default profile, as before

### Requirement: The console never attaches in its own tab
The console SHALL never run the attach command in Cader's own tab; a session is worked in through its own tab, and only `cader here` attaches in the tab it was run from.

#### Scenario: Enter leaves the console on screen
- **WHEN** the user presses Enter on a background session
- **THEN** Cader's own tab keeps showing the console, and the attach command runs only in the session's tab

### Requirement: Tab colours avoid colours in use
Cader SHALL choose the first palette colour not used by any live Cader-opened tab, and when every colour is in use SHALL reuse the least used colour and warn.

#### Scenario: First free colour
- **WHEN** the first two palette colours are used by live tabs
- **THEN** the next tab gets the third colour

#### Scenario: Palette exhausted
- **WHEN** every palette colour is in use
- **THEN** the least used colour is reused and the status line shows a warning

### Requirement: Live tabs are tracked by process
Cader SHALL record each tab it opens with the tab shell's process ID and start time, SHALL treat a record as live only while that process exists with the same start time, and SHALL remove stale records whenever it reads them. A tab opened for an attach SHALL close itself when the attach ends because the user detached or the session was stopped or removed, and SHALL stay open, showing the output, when the attach fails.

#### Scenario: Tab closed
- **WHEN** the user closes a Cader-opened tab
- **THEN** on the next read its record is removed and its colour becomes free

#### Scenario: Process ID reused
- **WHEN** a record's process ID now belongs to a process with a different start time
- **THEN** the record is treated as stale and removed

#### Scenario: Detach closes the tab
- **WHEN** the user presses Ctrl+Z inside a tab Cader opened for a session
- **THEN** the tab closes, the TAB column clears within one refresh, and Enter on the row opens a new tab

#### Scenario: Attach fails
- **WHEN** the attach command in a Cader-opened tab exits with a failure, for example because the session was removed before it started
- **THEN** the tab stays open with the attach command's output

### Requirement: Stop and delete resolve the session ID
Stop and delete SHALL act on the session's ID taken from the listing, never on its name, SHALL act on the row that was selected when the key was pressed even if the listing refreshed before the command ran, and SHALL close the session's Cader-opened tab when it has one.

#### Scenario: Stop
- **WHEN** the user presses the stop key on a background session
- **THEN** the CLI stop command runs with that session's ID and the row shows stopped on the next refresh

#### Scenario: Listing refreshes between key and command
- **WHEN** the user presses the stop key and a refresh replaces the rows before the stop command runs
- **THEN** the stop command still runs with the ID of the session that was selected, and nothing fails

#### Scenario: Stop closes the tab
- **WHEN** the user presses the stop key on a session shown in a Cader-opened tab
- **THEN** the session is stopped, the tab closes, and the status line says both

### Requirement: Delete offers to remove the session's worktree
Deleting a session SHALL first end its Cader-opened tab and wait for the tab's shell to exit. When the session's working directory is a worktree Cader created, delete SHALL then offer to remove that worktree under the worktree-management safety rules. When that worktree's repository no longer exists, or git cannot inspect the worktree, the session SHALL still be deleted, the worktree SHALL be kept untouched and the status line SHALL say why, in Cader's words.

#### Scenario: Clean worktree
- **WHEN** the user deletes a session in a Cader-created worktree that has no changes and no unpushed commits
- **THEN** Cader offers removal and, if accepted, removes the worktree and its branch

#### Scenario: Worktree with changes
- **WHEN** the worktree has uncommitted changes
- **THEN** the session is deleted but the worktree is kept and the row explains why

#### Scenario: Tab closed before the worktree goes
- **WHEN** the user deletes a session that was started and opened in its own tab
- **THEN** the tab closes before the worktree is removed, the worktree is removed, and the status line says the session was deleted and its tab closed

#### Scenario: Worktree without its .git
- **WHEN** the user deletes a session whose Cader-created worktree no longer has a `.git` file and whose folder holds no files
- **THEN** the session is deleted, the folder is deleted, the stale registration is pruned from the repository, and the status line says so

#### Scenario: Folder still in use
- **WHEN** the user deletes a session while a PowerShell tab opened from the worktrees view sits in its worktree under the worktree root
- **THEN** the session is deleted, the worktree is removed and its branch dealt with, the status line says the worktree's folder was left because a tab or program still has it open, and pressing remove on its empty row in the worktrees view after closing that tab deletes it

#### Scenario: The worktree's repository has gone
- **WHEN** the user deletes a session in the Cader-created worktree C:\Users\me\source\worktrees\Northwind.Orders-fix-123 and its repository C:\Users\me\source\repos\Northwind.Orders has been deleted since the worktree was created
- **THEN** the session is deleted, git is not asked anything, the folder and its files are kept, and the status line says the worktree was kept because its repository C:\Users\me\source\repos\Northwind.Orders no longer exists and that the Worktrees tab removes it

#### Scenario: Git fails while the worktree is inspected
- **WHEN** the user deletes a session in a Cader-created worktree and git fails while listing the repository's worktrees
- **THEN** the session is deleted, nothing is removed or deleted, and the status line says the worktree was kept because git could not inspect it, giving git's reason, with no "Failed:" line

### Requirement: Rename without attaching
The rename key SHALL ask for a new name in a dialog and then, because the CLI has no rename verb and resuming a listed background job with new flags starts a copy, SHALL remove the job and resume it by session ID under the new name, which keeps the session ID and its conversation.

#### Scenario: Rename an idle session
- **WHEN** the user presses the rename key on an idle background session and types a new name
- **THEN** the job is removed and resumed by session ID with the new name, and the row shows the new name with the same session ID on the next refresh

#### Scenario: Rename a session with an open tab
- **WHEN** the user renames an idle session whose Cader-opened tab is alive
- **THEN** that tab closes, one tab titled with the new name opens in the same colour, and the status line says the session was renamed and its tab moved

#### Scenario: Session is working
- **WHEN** the user presses the rename key on a working session
- **THEN** nothing happens and the status line explains that renaming restarts the session

#### Scenario: New name refused
- **WHEN** the user leaves the new name blank
- **THEN** nothing runs and the status line shows exactly "A session name is required.", with nothing after it

#### Scenario: New name with a semicolon
- **WHEN** the user renames an idle session to `fix a;b`
- **THEN** the job is resumed under the name `fix a;b`, and the row shows that name on the next refresh

### Requirement: Terminal sessions can be adopted
The adopt key on an interactive session that is idle or waiting and has at least one message SHALL end its process and resume its transcript under the supervisor with its name, after which the row is a background session and the old tab is closed; it SHALL be refused while the session is working or before its first message, and a failed resume SHALL leave the old tab's shell at its prompt in the session's folder.

#### Scenario: Adopt an idle terminal session
- **WHEN** the user presses the adopt key on an idle interactive session that has messages
- **THEN** its process ends, the transcript is resumed as a background session with the same name, its old tab closes, and the status line says the session was moved and its tab closed

#### Scenario: Adoption fails
- **WHEN** the resume under the supervisor fails
- **THEN** the old tab stays open at a shell prompt in the session's folder and the status line says why the resume failed

#### Scenario: Process id reused
- **WHEN** the user presses the adopt key on an interactive session whose listed process id now belongs to a process that started after the session did
- **THEN** nothing is ended or resumed, and the status line says the session's process is no longer its own and to refresh

### Requirement: Empty terminal sessions can be closed
For an interactive session that has never been sent a message, the delete key SHALL end its claude process and then end the Windows Terminal tab's shell with exit code 0 so the tab closes; the close-empty key SHALL do the same for every such session after a confirmation naming them; a session not inside a Windows Terminal tab is only ended. When claude is itself the tab's root process, it SHALL be ended with exit code 0 so the tab closes, and SHALL be counted among the tabs closed.

#### Scenario: Close every empty tab
- **WHEN** two interactive sessions have never been sent a message and the user presses the close-empty key and confirms
- **THEN** both claude processes end, both tabs close, and the status line names them

#### Scenario: Nothing to close
- **WHEN** no interactive session is without messages
- **THEN** the status line says so and nothing is ended

#### Scenario: A tab whose process id was reused
- **WHEN** the user confirms close-empty while one of the named sessions' process ids now belongs to a process that started after that session did
- **THEN** that process and its tab are left alone, the other sessions are closed, and the status line names the one left alone

#### Scenario: Claude is the tab's root process
- **WHEN** the user confirms close-empty on an interactive session with no messages whose claude process was started directly by Windows Terminal, as a profile's command line
- **THEN** that claude is ended with exit code 0 and nothing else is ended, its tab closes, and the status line counts it among the tabs closed

### Requirement: Sessions with nothing to resume are refused
Open-in-tab, rename and resume SHALL be refused for a session that has no process and no transcript with a message in it, because Claude writes a session's messages only from its first message, and the status line SHALL say that delete removes it. The transcript SHALL be looked for in the Claude folder Cader is using: the folder `CLAUDE_CONFIG_DIR` named when Cader started, or `%USERPROFILE%\.claude` when it was not set.

#### Scenario: Stub session
- **WHEN** the user presses Enter on a failed session whose transcript does not exist
- **THEN** nothing happens, no tab opens, and the status line says it was never sent a message and that delete removes it

#### Scenario: A transcript with only a title and a name
- **WHEN** the user presses Enter on a failed session whose transcript holds only its title and its name
- **THEN** nothing happens, no tab opens, and the status line says it was never sent a message and that delete removes it

#### Scenario: A session of the account CLAUDE_CONFIG_DIR names
- **WHEN** Cader was started with `CLAUDE_CONFIG_DIR` set to `C:\Users\me\.claude-personal`, and the user presses Enter on a stopped session whose transcript is under `C:\Users\me\.claude-personal\projects` and not under `C:\Users\me\.claude\projects`
- **THEN** the session is resumed in its own tab and nothing is refused

### Requirement: Cader's own tab is recognisable
When the console starts in a Windows Terminal tab, Cader SHALL title that tab "Cader" and colour it green when no live Cader-opened tab is green, otherwise with the first free palette colour; SHALL count its own tab's colour as in use when colouring session tabs; and SHALL clear the title and reset the colour when it quits, so the tab shows its profile's own colour again.

#### Scenario: Green is free
- **WHEN** Cader starts and no live Cader-opened tab is green
- **THEN** the tab is titled Cader and coloured green, and the next session tab opened gets a colour other than green

#### Scenario: Green is in use
- **WHEN** Cader starts while a live Cader-opened tab is green
- **THEN** the tab is titled Cader, and coloured with the first palette colour no live tab uses

#### Scenario: Local build
- **WHEN** the installed tool's version is 0.12.0-local.20261026T101500
- **THEN** the tab is titled Cader, and the version, with its prerelease label, is shown only in the header

#### Scenario: A dialog is open
- **WHEN** the user presses the help key
- **THEN** the tab reads Cader (Keys) while the help is shown, and Cader again once it is closed

#### Scenario: Each dialog has its own word
- **WHEN** the new-session wizard, rename, settings, delete session, delete branch, close empty, force remove, open solution or update dialog is open
- **THEN** the tab reads Cader (New session), Cader (Rename), Cader (Settings), Cader (Delete session), Cader (Delete branch), Cader (Close empty), Cader (Force remove), Cader (Open solution) or Cader (Update) respectively

#### Scenario: Title restored after a hand-off
- **WHEN** the user opens a session's tab with Enter, works in it while Claude sets that tab's title, and selects the Cader tab again
- **THEN** the Cader tab is still titled Cader and coloured as before, because the attach ran in the other tab

#### Scenario: Quit
- **WHEN** the user quits Cader
- **THEN** the tab's title is cleared, the tab shows its profile's colour again because the palette entry Cader coloured is reset rather than only re-pointed, and its registration goes stale with the process

### Requirement: A tab runs its values as literal text
Every value Cader places in the script of a tab it opens (an executable path, a session's job id, a registration id, a folder or repository name) SHALL reach the program as the same text, whatever characters it holds. No value, including one containing a straight or curly single quote, SHALL end the literal it sits in or be run as a command.

#### Scenario: Path with a curly apostrophe
- **WHEN** the Claude executable lives under a profile folder whose name contains a curly apostrophe, such as `C:\Users\O’Neill`
- **THEN** the session's tab runs that executable from that exact path and runs nothing else from the path's text

#### Scenario: Value that looks like a command
- **WHEN** a value in a tab's script holds a quote followed by PowerShell, such as `x'; Remove-Item C:\temp; '`
- **THEN** the tab prints or passes that text unchanged and does not run the command

### Requirement: The open-in-tab key switches to a live tab
When a Cader-opened tab for the session is alive at the moment the open-in-tab key is pressed, the key SHALL switch to that tab instead of opening another; a record whose shell has gone SHALL be dropped and a new tab opened. Opening a tab SHALL drop any earlier record for the same session.

#### Scenario: Pressed twice
- **WHEN** the user presses the open-in-tab key on a background session, and presses it again on the same row while the tab it opened is still alive
- **THEN** the second press opens no tab and selects the tab the first press opened

### Requirement: Delete clears a worktree whose .git has gone
When the session's Cader-created worktree no longer has its `.git`, delete SHALL treat its folder as a leftover: a folder that holds no files SHALL be deleted and its stale registration pruned from the repository, and a folder that still holds files SHALL be kept, with the status line saying how many untracked files would be lost and that force-remove on the Worktrees tab deletes it. A worktree that git does not list SHALL be judged by its folder on disc, never taken to be gone.

#### Scenario: The worktree is no longer listed
- **WHEN** the user deletes a session whose Cader-created worktree has lost its `.git` file and whose folder holds no files
- **THEN** the folder is gone and the repository no longer lists the worktree

#### Scenario: The folder still holds work
- **WHEN** the user deletes a session whose Cader-created worktree has lost its `.git` file and whose folder still holds twelve files
- **THEN** the session is deleted, the folder and its files are kept, and the status line says twelve untracked files would be lost and that force-remove on the Worktrees tab deletes it

#### Scenario: Git spells the worktree's path differently
- **WHEN** the user deletes a session whose Cader-created worktree is listed by git under a different spelling of its path, such as the real folder behind a junction, and the folder holds uncommitted work
- **THEN** the session is deleted and the folder and its work are kept

### Requirement: Delete leaves a folder in use for a later remove
A worktree folder git cannot delete because a tab or program still uses it SHALL be waited for as the worktree-management removal rules say; when it is still held, the session SHALL be deleted, the worktree removed and its branch dealt with, and the folder left for a later remove, which the status line SHALL say.

#### Scenario: A program holds the folder
- **WHEN** the user deletes a session in the Cader-created worktree C:\Users\me\source\worktrees\Northwind.Orders-fix-123 while a program still uses that folder for longer than Cader waits, so it cannot be deleted
- **THEN** the session is deleted, the status line says the worktree's folder was left because a tab or program still has it open, the worktree is no longer registered with its repository, and the worktrees view lists the empty folder Northwind.Orders-fix-123 with health empty

#### Scenario: The program lets go while Cader waits
- **WHEN** the user deletes a session in a Cader-created worktree whose folder the session's own ending process releases a second after git fails to delete it
- **THEN** the session is deleted, the folder is gone, and the status line says the worktree was removed without mentioning a folder in use

### Requirement: Rename moves the session's tab
A session shown in a Cader-opened tab SHALL have that tab closed after the job is removed, and a tab opened under the new name, in the same colour, once the session is resumed.

#### Scenario: A blue tab renamed
- **WHEN** the user renames the idle session fix-123, shown in a live blue Cader-opened tab, to fix-124
- **THEN** the tab titled fix-123 closes and a blue tab titled fix-124 opens

### Requirement: Rename is refused while working or before the first message
Renaming SHALL be refused while the session is working or when its transcript holds no message, including a session just moved to the background whose transcript Claude has so far given only a title and a name.

#### Scenario: No message yet
- **WHEN** the user presses the rename key on a background session that has never been sent a message
- **THEN** nothing runs and the status line says why the session cannot be renamed

#### Scenario: Just moved to the background
- **WHEN** the user renames a background session whose transcript holds only its title and its name, because it was moved to the background with `/bg` and has not had a turn since
- **THEN** no job is removed or resumed, the session keeps running under its old name, and the status line says it has no messages yet and should be sent something first

### Requirement: A failed rename keeps the old name
When the resume under the new name fails, rename SHALL resume the job under its old name.

#### Scenario: Resume under the new name fails
- **WHEN** the job has been removed and the resume under the new name fails
- **THEN** the job is resumed under its old name and the status line says the rename failed and why

### Requirement: A new name is checked before anything runs
A new name the launch rules would refuse SHALL be refused before anything runs, with the same sentence `cader here` gives for that name.

#### Scenario: The same words as cader here
- **WHEN** the user leaves the new name blank in the rename dialog
- **THEN** no job is removed or resumed, and the status line shows the sentence `cader here` gives for a blank name

### Requirement: Adopt ends only the session's own process
The adopt key SHALL end the process only while it is still the session's, that is while the process with the listed id started no later than the session did; when that id now belongs to another process, nothing SHALL be ended or resumed and the status line SHALL say the process is no longer the session's and to refresh.

#### Scenario: The session's own process
- **WHEN** the user presses the adopt key on an idle interactive session with messages whose listed process started before the session's listed start
- **THEN** that process is ended and the transcript is resumed under the supervisor

### Requirement: Closing empty sessions ends only their own processes
The delete and close-empty keys SHALL end a process only while it is still the session's (it started no later than the session did); a session whose listed process id now belongs to another process SHALL be left alone and named in the status line.

#### Scenario: Every process id reused
- **WHEN** the user confirms close-empty while every named session's process id now belongs to a process that started after that session did
- **THEN** no process or tab is ended and the status line names every session left alone

### Requirement: A dialog names itself in Cader's tab
While a dialog is open Cader's tab SHALL read "Cader" followed by the dialog's short name in brackets, and closing the dialog SHALL put "Cader" back; no dialog's own title SHALL reach the tab.

#### Scenario: The folder picker
- **WHEN** the user presses F3 in the repository roots dialog
- **THEN** the tab reads Cader (Browse) while the picker is open, never the picker's own title, and Cader (Settings) again once it closes

### Requirement: Cader's tab title is always the same outside dialogs
Outside a dialog, every title Cader writes for its own tab SHALL be the same text.

#### Scenario: Start and dialog
- **WHEN** Cader writes its tab title as it starts and after a dialog closes
- **THEN** the title is Cader each time

### Requirement: Resume every shown stopped or failed session in its own tab
The resume-all key SHALL, without a dialog, resume every background session in the stopped or failed state that the table shows and whose folder still exists, in the table's order, and SHALL open a Cader tab for each one the CLI resumes. It SHALL remove each job before resuming it by session ID. A resume that fails after the removal SHALL get no tab and be reported with the command that resumes it. With none shown, the status line SHALL say there is nothing to resume.

#### Scenario: Resume after restart
- **WHEN** three sessions show failed after a reboot and the user presses resume-all
- **THEN** each job is removed and resumed by session ID, a tab opens for each, and the same three rows, with the same session IDs, return to idle or working on the next refresh

#### Scenario: Stopped sessions resume too
- **WHEN** two sessions show stopped and one shows failed when the user presses resume-all
- **THEN** no dialog opens, all three are resumed in the order the table shows them, each in its own tab, and the status line says three of three resumed in their own tabs

#### Scenario: The filter narrows the resume
- **WHEN** four sessions show stopped, a filter shows only two of them, and the user presses resume-all
- **THEN** only the two shown are resumed and given tabs, and the other two stay stopped

#### Scenario: A resume the CLI refuses
- **WHEN** the user presses resume-all on two stopped sessions and the CLI refuses to resume one of them
- **THEN** the other resumes in its own tab, no tab opens for the refused one, and the status line says one of two resumed and names the refused one with the CLI's reason

#### Scenario: No duplicate after a resume
- **WHEN** the user resumes a stopped session named fix-123 with session ID sess-1
- **THEN** the next refresh lists exactly one row named fix-123, with session ID sess-1, and no stopped copy of it

#### Scenario: Resume fails after the job was removed
- **WHEN** the user resumes a failed session named fix-123 with session ID sess-1 and the resume command fails with "Workspace not trusted"
- **THEN** no tab opens for it, and the status line names fix-123, gives the failure, and says to resume it with claude --bg --resume sess-1

#### Scenario: A session never sent a message
- **WHEN** the user presses resume-all while a stopped session named repos-f6 has no transcript
- **THEN** its job is neither removed nor resumed, no tab opens for it, and the status line names repos-f6 and says there is nothing to resume

#### Scenario: A session whose folder has gone
- **WHEN** the user presses resume-all while two sessions show stopped and the folder of one of them, fix-123, has been deleted
- **THEN** only the other is removed, resumed and given a tab, and fix-123's job is left listed as it was

#### Scenario: Nothing to resume
- **WHEN** no shown session is stopped or failed and the user presses resume-all
- **THEN** nothing is resumed, no tab opens, and the status line says there is nothing to resume

### Requirement: The first tab colours stay apart for colour-blind users
The tab palette SHALL be ordered Red, Blue, Green, Teal, Pink, Brown, Purple, Orange, Lime, Grey, Yellow, so that Cader's own green tab and the first five session tabs given the first free colours differ from one another for people with protanopia or deuteranopia as well as for normal colour vision.

#### Scenario: Five session tabs beside Cader's green
- **WHEN** Cader's own tab is green and the user opens five session tabs, none closing
- **THEN** the session tabs are red, blue, teal, pink and brown

#### Scenario: A tab already open keeps its colour
- **WHEN** a session tab was coloured yellow by an earlier version and is still live as Cader starts
- **THEN** it stays yellow, and yellow counts as in use when the next tab's colour is chosen

### Requirement: A tab's shell is found only through the session's real ancestors
When adopt or close-empty looks for the Windows Terminal tab that holds a session's process, it SHALL walk up only through parents that started before their child; a parent that started after its child holds a reused process id, and the walk SHALL stop there and treat the session as not in a tab.

#### Scenario: The launching shell has exited and its id is reused
- **WHEN** the user confirms close-empty on an interactive session whose launching shell has exited and whose recorded parent id now belongs to a PowerShell that started later as the root of another Windows Terminal tab
- **THEN** the session's own process is ended and the other tab and its shell are left open

#### Scenario: A session in its own tab
- **WHEN** the user adopts an interactive session whose process runs under a PowerShell that started before it, directly under Windows Terminal
- **THEN** that PowerShell is ended cleanly and its tab closes, as before

### Requirement: A stop or removal the CLI refuses is reported and nothing follows it
When the CLI's stop or remove command exits with an error, the key that ran it SHALL report the failure with the CLI's own words, SHALL leave the session listed as it was, SHALL close no tab and remove no worktree for it, and SHALL NOT resume it, since resuming a job that is still listed starts a copy. Resume-all SHALL go on to the other sessions.

#### Scenario: Stop refused
- **WHEN** the user presses the stop key on fix-123, shown in a Cader-opened tab, and the stop command exits with an error saying "Session 81cdb0f9 not found"
- **THEN** the tab stays open and the status line, as a failure, reads Could not stop fix-123: Session 81cdb0f9 not found

#### Scenario: Rename cannot remove the job
- **WHEN** the user renames the idle session fix-123 to fix-124 and the remove command exits with an error saying "Session 81cdb0f9 not found"
- **THEN** no resume command runs, the row keeps the name fix-123 and its tab, and the status line, as a failure, says the rename failed with that reason and that the session is still listed under its old name

#### Scenario: Resume-all cannot remove one job
- **WHEN** the user presses resume-all on the stopped sessions fix-123 and fix-124 and the remove command for fix-123's job exits with an error saying "Session 81cdb0f9 not found"
- **THEN** fix-123 is not resumed and gets no tab, fix-124 is resumed in its own tab, and the status line says one of two resumed and names fix-123 with that reason

#### Scenario: Delete cannot remove the job
- **WHEN** the user confirms deleting fix-123, which lives in a Cader-created worktree and is shown in a Cader-opened tab, and the remove command exits with an error saying "Session 81cdb0f9 not found"
- **THEN** the tab stays open, the worktree and its branch are untouched, the session stays listed, and the status line, as a failure, reads Could not delete fix-123: Session 81cdb0f9 not found

### Requirement: A session whose folder has gone is not resumed
A key that would resume a session whose working directory no longer exists SHALL be refused: the open-in-tab key for such a session without a process, on the Sessions tab and through a worktree's row alike, and the rename key for any such session. No tab SHALL be opened, nothing SHALL be removed or resumed, and the status line SHALL say that the session's folder no longer exists and that delete removes it. The key bar SHALL offer only delete for such a session without a process.

#### Scenario: Enter on a stopped session whose folder has gone
- **WHEN** the user presses Enter on the stopped session fix-123, whose folder C:\Users\me\source\worktrees\Northwind.Orders-fix-123 has been deleted
- **THEN** no tab opens, the job is neither removed nor resumed, and the status line says fix-123's folder no longer exists and that d deletes it

#### Scenario: Enter on a running session whose folder reads as gone
- **WHEN** the session fix-123 is running with a live Cader tab and its folder, on a network drive that has gone offline, reads as gone
- **THEN** Enter switches to its tab as for any running session

#### Scenario: Rename a session whose folder has gone
- **WHEN** the user presses r on the session fix-123, whose folder has been deleted
- **THEN** no dialog opens, the job is neither removed nor resumed, and the status line says fix-123's folder no longer exists and that d deletes it

#### Scenario: The key bar of a stopped session whose folder has gone
- **WHEN** the selected row is the stopped session fix-123, whose folder has been deleted
- **THEN** the key bar offers d Delete for the row, and neither Enter nor r

### Requirement: Enter opens one tab per session
Enter on a session SHALL open at most one Windows Terminal tab for it however often it is pressed: while its tab is being opened, or once it is open but before the next listing shows it, Enter SHALL switch to that tab or say the opening is still running, and SHALL NOT open another.

#### Scenario: Enter pressed twice
- **WHEN** the user presses Enter twice on fix-123, which has no tab
- **THEN** one tab opens for fix-123, and stop and delete later close it

#### Scenario: Enter again before the next listing
- **WHEN** fix-123's tab has just opened and the user presses Enter on fix-123 before the sessions are listed again
- **THEN** Cader switches to that tab and opens no other

### Requirement: Delete keeps a worktree another session is using
Before deleting a session's Cader-created worktree, delete SHALL list the sessions again and SHALL keep the worktree, untouched, while another live session works in it or in a folder inside it, naming that session in the status line. When the sessions cannot be listed, the worktree SHALL be kept and the status line SHALL say why, in Cader's words. The session itself SHALL be deleted either way.

#### Scenario: Another session works in the worktree
- **WHEN** the user deletes the session fix-123 in its Cader-created worktree C:\Users\me\source\worktrees\Northwind.Orders-fix-123 while the interactive session review-fix runs in that folder
- **THEN** fix-123 is deleted, nothing is removed or deleted from disc, and the status line says the worktree was kept because session review-fix is using it

#### Scenario: The sessions cannot be listed
- **WHEN** the user deletes a session in a clean Cader-created worktree and Claude Code fails to list the sessions afterwards
- **THEN** the session is deleted, nothing is removed or deleted from disc, and the status line says the worktree was kept because the sessions could not be listed to check that none is using it

#### Scenario: Only a stopped session is left in the worktree
- **WHEN** the user deletes a session in a clean Cader-created worktree in which only a stopped background session remains
- **THEN** the worktree is removed as for any clean worktree

### Requirement: A session's tab can skip the PowerShell profile
While Run PowerShell profile is off, every tab Cader opens for a session (a new session, a resume, a rename, an adopt and Enter) and the trust tab SHALL start PowerShell 7 with `-NoProfile`, so the user's profile does not run before Claude Code. While it is on, they SHALL start PowerShell as before. The shell tab and the update tabs SHALL run the profile either way.

#### Scenario: Profile off
- **WHEN** Run PowerShell profile is off and the user presses Enter on a background session with no open tab
- **THEN** the new tab starts PowerShell with `-NoProfile` and attaches to the session

#### Scenario: Profile on
- **WHEN** Run PowerShell profile is on and the user starts a session from the wizard
- **THEN** the session's tab runs the user's PowerShell profile before it attaches

#### Scenario: The trust tab
- **WHEN** Run PowerShell profile is off and the user presses F7 in the wizard on an untrusted repository
- **THEN** the trust tab starts PowerShell with `-NoProfile` before it runs Claude Code

#### Scenario: The shell tab keeps the profile
- **WHEN** Run PowerShell profile is off and the user opens a shell tab on a worktree
- **THEN** the shell tab runs the user's PowerShell profile

### Requirement: A process is ended only while it is the one confirmed
Cader SHALL end a process only after reading, through the handle it ends it with, that the process started at the time confirmed for it; a process with that id that started at another time SHALL be left running.

#### Scenario: An id given to another process
- **WHEN** a session's process has ended and Windows has given its id to another process before Cader ends it
- **THEN** the other process keeps running

### Requirement: A refused tab leaves nothing pending
When Windows Terminal refuses a session's tab, Cader SHALL forget the tab's pending registration, so the next Enter on the row opens a tab at once rather than searching for one that never opened.

#### Scenario: Enter after a refused tab
- **WHEN** Windows Terminal refused a session's tab and the user presses Enter on the row again
- **THEN** Cader opens a new tab for the session

### Requirement: A renamed session whose tab is refused is reported as renamed
When a rename succeeds and Windows Terminal refuses the tab reopened under the new name, the status line SHALL say the session was renamed and that Enter opens a new tab, as a notice.

#### Scenario: The reopened tab is refused
- **WHEN** the user renames a session shown in a tab and Windows Terminal refuses the reopened tab
- **THEN** the status line says the session was renamed and its tab was not reopened
