# diagnostics Specification

## Purpose
Records what Cader itself did, so a maintainer can diagnose a problem, while guaranteeing that nothing about the user, their machine or the code in their repositories is ever recorded.

## Requirements

### Requirement: Nothing personal is ever recorded
Every diagnostic record, in memory, in the log file and in the crash file, SHALL hold only facts defined in Cader's own code (kinds, code names, fixed program and subcommand names, exit codes, Windows error numbers, durations, counts, versions, exception summaries) and its own process id. No record SHALL hold a path, a repository, branch, worktree or session name, any other id, a prompt, pull-request detail, a file name, any program's output, a user or machine name, or anything typed.

#### Scenario: A session is attached
- **WHEN** the user opens the session "Fix flaky tests" (job 81cdb0f9) running in C:\Users\me\source\worktrees\Northwind.Orders-fix-123 in its own tab
- **THEN** the log records that the open-in-tab effect ran with its outcome kind, and neither "Fix flaky tests", "81cdb0f9", "Northwind.Orders" nor "C:\Users\me" appears in it

#### Scenario: git fails with a message naming the repository
- **WHEN** `git worktree remove` fails in C:\Users\me\source\repos\Northwind.Orders with "fatal: 'C:\Users\me\source\worktrees\Northwind.Orders-fix-123' contains modified or untracked files"
- **THEN** the counts hold git `worktree remove` exit 128, the log records that the remove effect failed with a `GitException`, and no part of git's message, the folder or the repository's name appears in either

#### Scenario: Text typed in a dialog
- **WHEN** the user types a session name and a description in the new session wizard and starts the session
- **THEN** the log records that the wizard opened and that a start effect ran with its outcome kind, and neither the name nor the description appears in it

#### Scenario: Terminal.Gui reports input it could not parse
- **WHEN** Terminal.Gui logs a warning that quotes an unrecognised input sequence "Northwind.Orders"
- **THEN** the log records a Terminal.Gui warning naming the Terminal.Gui method that raised it, and no text from Terminal.Gui's message, "Northwind.Orders" included

#### Scenario: A program cannot be started in a missing folder
- **WHEN** git cannot be started in C:\Users\me\source\worktrees\Northwind.Orders-fix-123 because the folder has gone
- **THEN** the log records git's subcommand, Windows' error number 267 and the summary, and neither "C:\Users\me" nor "Northwind.Orders" appears in it

### Requirement: Cader records its own behaviour
Cader SHALL record a diagnostic event when it starts (its version, the Claude Code version, the Windows version, the .NET runtime and the terminal's size), when the user switches view or opens a dialog, and when an effect runs (its kind, the kind of outcome and how long it took). A refresh that succeeds within 3 seconds SHALL NOT be recorded as an event; it is only counted.

#### Scenario: An effect runs
- **WHEN** the user stops a session with `x`
- **THEN** the log has a line naming the stop effect, the kind of its outcome and its duration

#### Scenario: The sessions view refreshes
- **WHEN** the sessions view refreshes every 5 seconds for an hour without a failure and each part of each refresh takes under 3 seconds
- **THEN** the log gains no event for those refreshes, and the refresh counts hold about 720 runs of the sessions listing and of the sessions enrichment

### Requirement: Child programs are counted
Cader SHALL count every child program it runs by program (git, claude, gh, az, pwsh, wt, vswhere, dotnet, or another program), its subcommand when the leading arguments are words on Cader's fixed list for that program, and its exit code, keeping the number of runs, the median and 95th percentile duration of the latest 1,000 runs, and the longest. A run that fails to start (once per command and folder), takes longer than 5 seconds or is ended at its time limit SHALL also be recorded as a line.

#### Scenario: Worktree lists are read
- **WHEN** a scan runs `git worktree list --porcelain` in three repositories and each exits 0
- **THEN** the counts hold git `worktree list` exit 0 three times with the median, the 95th percentile and the longest duration in milliseconds, and the log gains no line for them

#### Scenario: Typical and worst runs differ
- **WHEN** `claude agents --json` exits 0 one hundred times, ninety-nine of them in 1,600 ms and one in 4,900 ms
- **THEN** the counts hold claude `agents` exit 0 with 100 runs, median 1600 ms, 95th percentile 1600 ms and longest 4900 ms

#### Scenario: More runs than the sample holds
- **WHEN** git `status` exits 0 for the 1,001st time
- **THEN** its count says 1001 runs, its longest is the longest of all 1,001, and its median and 95th percentile are taken over the latest 1,000

#### Scenario: A slow child
- **WHEN** `claude agents --json` takes 6.2 seconds
- **THEN** the log has a line naming claude, `agents`, exit code 0 and 6200 ms

#### Scenario: A child ended at its limit
- **WHEN** `claude agents --json` is ended after 60 seconds without exiting
- **THEN** the log has a line saying claude `agents` timed out after 60000 ms, with no exit code and nothing of its output, it is not recorded as a program that failed to start, and the counts gain no run for it

#### Scenario: A program Cader has no word for
- **WHEN** Cader runs C:\Users\me\tools\MyTool.exe with the argument C:\Users\me\source\repos\Northwind.Orders
- **THEN** the counts name it as another program with no subcommand, and no part of its path or arguments is recorded

#### Scenario: An argument that is not on the list
- **WHEN** Cader runs `git branch -d fix-123`
- **THEN** the counts name git `branch` and record neither `-d` nor `fix-123`

### Requirement: Failures are recorded with a summary
When an effect, a view's load, a dialog flow, the update check or a background task fails, Cader SHALL record the failure with an exception summary: the type of the exception and of each inner exception, Windows' error number for a Windows error, and the stack frames as method names with the source file's name and line where known, without the exception's message, any folder in a file path or any value. The screen SHALL show the failure as it does today.

#### Scenario: A load fails
- **WHEN** the sessions view's load throws an `InvalidOperationException` whose message names a folder
- **THEN** the status line shows the message as before, and the log records a load failure of the sessions view with `InvalidOperationException` and its frames, without the message

#### Scenario: Stack frames of a local build
- **WHEN** a Cader built in C:\Users\me\source\repos\cader fails inside `GitCli.RunOrThrowAsync`
- **THEN** the frame reads with the method name and `GitCli.cs` and its line, and "C:\Users\me" does not appear

#### Scenario: A Windows error
- **WHEN** a failure is a `Win32Exception` with error number 2, inside an `InvalidOperationException`
- **THEN** the summary names both types and the number 2 beside `Win32Exception`, and none of Windows' message for the error

### Requirement: The log is always on and bounded
Cader SHALL keep the most recent 500 diagnostic events in memory from start to exit, whether or not the Diagnostic log setting is on, dropping the oldest first. Each event SHALL carry its UTC time. The in-memory log SHALL never be written to disc except as the crash file or as the log file while the Diagnostic log setting is on.

#### Scenario: More events than the log holds
- **WHEN** Cader records its 501st event
- **THEN** the in-memory log holds the latest 500 and the first is gone

#### Scenario: Setting off
- **WHEN** Cader runs with the Diagnostic log setting off
- **THEN** it writes no log file and still keeps the in-memory log

### Requirement: A crash leaves a crash file
When an exception ends Cader, it SHALL write the in-memory log followed by the crash's exception summary to `%LOCALAPPDATA%\Cader\last-crash.log`, replacing any earlier crash file, before it exits. A failure to write the crash file SHALL NOT hide the original exception.

#### Scenario: Unhandled exception
- **WHEN** an exception escapes the console and ends Cader
- **THEN** `last-crash.log` holds the events recorded before it, the child program, refresh and stall counts, and the crash's summary, and the exception is still reported as today

#### Scenario: Normal exit
- **WHEN** the user quits Cader with `q`
- **THEN** no crash file is written and an existing one is left as it was

### Requirement: Refreshes are timed
Cader SHALL count each part of a refresh by part (the sessions listing, the sessions enrichment, the worktrees scan, the pull-request refresh), keeping the number of completed runs, the median and 95th percentile of the latest 1,000, and the longest. A part that takes longer than 3 seconds SHALL also be recorded as a line naming the part and its duration. A cancelled part SHALL NOT be counted; a failed part is recorded as a failure as today.

#### Scenario: A slow scan
- **WHEN** the worktrees scan takes 3.4 seconds
- **THEN** the refresh counts gain a worktrees scan run and the log has a line naming the worktrees scan and 3400 ms, with no folder, repository or worktree name

#### Scenario: The scan waits for the first listing
- **WHEN** the first worktrees scan waits 9 seconds for the sessions tab's first listing and then scans for 0.8 seconds
- **THEN** the worktrees scan is counted as 800 ms and no slow line is recorded for it

#### Scenario: A refresh is cancelled
- **WHEN** the user leaves the Worktrees tab while a scan is running and the scan is cancelled
- **THEN** the refresh counts do not change and no line is recorded

### Requirement: The UI thread is watched
Cader SHALL measure how late the UI thread runs a regular heartbeat. A beat more than 100 ms late SHALL be counted as a stall, keeping the number, the median and 95th percentile of the latest 1,000 and the longest; a beat more than 500 ms late SHALL also be recorded as a line with its lateness. A gap longer than 30 seconds SHALL be taken as the machine sleeping and neither counted nor recorded.

#### Scenario: A short stall
- **WHEN** the UI thread runs a beat 180 ms late
- **THEN** the stall counts gain one stall of 180 ms and the log gains no line

#### Scenario: A freeze the user feels
- **WHEN** the UI thread runs a beat 820 ms late
- **THEN** the stall counts gain one stall of 820 ms and the log has a line saying the UI thread stalled for 820 ms

#### Scenario: The laptop sleeps
- **WHEN** the machine sleeps for 40 minutes and the next beat runs on waking
- **THEN** no stall is counted and no line is recorded

### Requirement: Counts are written while Cader runs
While the Diagnostic log setting is on, Cader SHALL write the child program, refresh and stall counts to the log file every 10 minutes, and when it exits, each count line carrying the UTC time it was written and saying that its figures are since the process started. The counts SHALL NOT be kept as events in the in-memory log, and nothing SHALL be written while the setting is off.

#### Scenario: Ten minutes pass
- **WHEN** Cader has run for 10 minutes with the Diagnostic log setting on
- **THEN** the file gains every count line with that moment's UTC time, and the in-memory log holds no count line

#### Scenario: Counts accumulate
- **WHEN** Cader has run `git status` 40 times by the first 10-minute mark and 30 more times by the second
- **THEN** the second mark's line for git `status` says 70 runs since start

#### Scenario: Setting off
- **WHEN** Cader runs for an hour with the Diagnostic log setting off
- **THEN** no file is written and the counts are still kept for the crash file

#### Scenario: Turned on part way
- **WHEN** Cader has run for 25 minutes with the setting off and the user then turns it on
- **THEN** the next count lines are written at the next 10-minute mark, and none of the earlier marks is written late

### Requirement: The Diagnostic log setting writes the same events to a file
While the Diagnostic log setting is on, Cader SHALL append each diagnostic event to `%LOCALAPPDATA%\Cader\cader.log` as one line as it is recorded, with exactly the text the in-memory log holds for that event. Turning the setting on or off SHALL take effect from the next event, without a restart.

#### Scenario: Setting on
- **WHEN** the Diagnostic log setting is on and the user opens a session in its tab and quits
- **THEN** `cader.log` gains the line naming the open-in-tab effect with its UTC time, and the counts when Cader exits, each count line with the UTC time it was written

#### Scenario: Turned on while Cader runs
- **WHEN** Cader runs with the setting off, and the user turns it on and then stops a session
- **THEN** `cader.log` gains the line naming the stop effect, and holds no line for anything recorded before the setting was turned on

#### Scenario: Turned off while Cader runs
- **WHEN** the setting is on, the user turns it off and then stops a session
- **THEN** `cader.log` gains no line for the stop, and the in-memory log still holds it

#### Scenario: A file that cannot be written
- **WHEN** the setting is on and `cader.log` is locked by another program
- **THEN** Cader carries on, the line stays in the in-memory log, and nothing on the screen changes

#### Scenario: CADER_LOG left in the environment
- **WHEN** Cader starts with `CADER_LOG` set to `%TEMP%\old.log` and the setting off
- **THEN** no file is written, neither `%TEMP%\old.log` nor `cader.log`

### Requirement: The log file is capped
When appending a line would take `cader.log` past 10 MB (10,485,760 bytes), Cader SHALL first rename it to `cader.log.1`, replacing any earlier `cader.log.1`, and write the line to a new `cader.log`, so that no more than the two files are ever kept.

#### Scenario: The file reaches its size
- **WHEN** `cader.log` holds 10,485,700 bytes and the next line is 100 bytes long
- **THEN** the old file is `cader.log.1` and `cader.log` holds only the new line

#### Scenario: An older rollover exists
- **WHEN** `cader.log.1` already exists and `cader.log` reaches its size again
- **THEN** the earlier `cader.log.1` is replaced, and only `cader.log` and one `cader.log.1` remain

### Requirement: Each line names its process
Every diagnostic line, in the log file, the crash file and a problem report, SHALL carry the id of the Cader process that recorded it, after the UTC time and before the event, so the lines of several Cader processes writing to the same file can be told apart. The line recorded when Cader starts SHALL keep its version, so a process id leads to its version.

#### Scenario: Two consoles share the log
- **WHEN** a console with process id 4120 and another with process id 9388 both write to `cader.log` with the Diagnostic log setting on
- **THEN** every line from the first carries 4120 and every line from the second 9388, each process's `started` line names its own version, and no line carries both

#### Scenario: Count lines
- **WHEN** the console with process id 4120 writes its counts at a 10-minute mark
- **THEN** every count line carries 4120 after its UTC time

### Requirement: A failed start is recorded once per command and folder
A run that fails to start SHALL be recorded as a line, with Windows' error number when there is one, the first time its command fails to start in its folder, and again only after that command has started in that folder since. The folder SHALL be held only in memory to tell failures apart and SHALL never be recorded.

#### Scenario: The same start keeps failing
- **WHEN** `git rev-parse` cannot be started in the missing folder C:\Users\me\source\worktrees\Northwind.Orders-fix-123 on every 30-second scan for an hour
- **THEN** the log has one line saying git `rev-parse` was not started, with error number 267, and no more for that command in that folder

#### Scenario: Another folder or another command
- **WHEN** `git rev-parse` has already failed to start in one missing folder, and then fails to start in a second missing folder, and `git status` fails to start in the first
- **THEN** the log gains a line for each of the two new failures

#### Scenario: The folder comes back and goes again
- **WHEN** `git rev-parse` failed to start in a folder, then started there after the folder was restored, and then failed to start there again after it was deleted again
- **THEN** the log has a line for the first failure and another for the last

### Requirement: A stall line names the work that ran
A stall recorded as a line SHALL also name the longest piece of marked UI-thread work since the beat before (a refresh's or a detail's result being shown, a key, an action's outcome, the console's layout or its drawing) by its code name and duration, or say that no marked work ran, and SHALL give how long the garbage collector paused the process since the beat before.

#### Scenario: A freeze after rows were shown
- **WHEN** the UI thread runs a beat 820 ms late after showing a worktrees scan's rows, which took 610 ms, and a key, which took 5 ms
- **THEN** the stall line says the UI thread stalled for 820 ms and names the worktree rows being shown and 610 ms

#### Scenario: A freeze with no marked work
- **WHEN** the UI thread runs a beat 700 ms late and no marked work ran since the beat before
- **THEN** the stall line says the UI thread stalled for 700 ms and that no marked work ran

#### Scenario: A freeze while drawing
- **WHEN** the UI thread runs a beat 900 ms late and the console's drawing took 840 ms of it
- **THEN** the stall line says the UI thread stalled for 900 ms and names drawing and 840 ms

#### Scenario: A freeze the collector caused
- **WHEN** the UI thread runs a beat 600 ms late and the garbage collector paused the process for 550 ms since the beat before
- **THEN** the stall line says the UI thread stalled for 600 ms and gives the collector's pause as 550 ms

#### Scenario: Work before the previous beat
- **WHEN** the rows were shown before one beat that ran on time, and the next beat runs 600 ms late with no marked work between them
- **THEN** the stall line says no marked work ran and does not name the rows

#### Scenario: A key that opens a dialog
- **WHEN** a key opens a dialog that stays open for 30 seconds, during which the heartbeat runs on time, and the beat after the dialog closes runs 600 ms late
- **THEN** the stall line names the key with at most the time it ran since the beat before, never the 30 seconds the dialog was open

### Requirement: The log files can be cleared
Clearing the diagnostic log SHALL delete `cader.log` and then `cader.log.1`, and nothing else: not the in-memory log, not the crash file, and no other file. A file another program has open SHALL be kept and reported, never fail the console. A line written after the clear, by this Cader or another, SHALL start a new `cader.log`.

#### Scenario: The in-memory log survives
- **WHEN** Cader holds 120 events in memory and the user clears the log
- **THEN** the in-memory log still holds those 120 events, followed by the clear's own events

#### Scenario: The crash file is left alone
- **WHEN** `last-crash.log` exists and the user clears the log
- **THEN** `last-crash.log` is unchanged

#### Scenario: Another Cader is writing
- **WHEN** a second Cader with the setting on records an event just after the clear
- **THEN** `cader.log` exists again holding that event's line, and neither Cader fails

#### Scenario: A rollover at the same moment
- **WHEN** another Cader finds `cader.log` full and moves it to `cader.log.1` while the clear runs
- **THEN** no more than the two files exist afterwards, any file the move left behind is shown on its row and cleared by the next d, and neither Cader fails

#### Scenario: A file held open
- **WHEN** another program holds `cader.log` open without sharing deletion and the user clears the log
- **THEN** `cader.log` is kept, `cader.log.1` is still deleted, and the clear reports one file kept

### Requirement: A clear is recorded
A clear SHALL be recorded as a diagnostic event holding only the number of files deleted, the number of bytes deleted and the number of files kept, with no path or file name. While the Diagnostic log setting is on, it SHALL be written to the new `cader.log` ahead of the line for the clear's own effect.

#### Scenario: Two files cleared with the log on
- **WHEN** the setting is on, nothing else is recorded while the clear runs, and the clear deletes `cader.log` of 2,516,582 bytes and `cader.log.1` of 10,485,700 bytes
- **THEN** the new `cader.log` starts with a line saying the diagnostic log was cleared, 2 files, 13002282 bytes, 0 kept, and no part of C:\Users\me appears in it

#### Scenario: Nothing to clear
- **WHEN** the dialog's Delete finds neither file
- **THEN** the event says 0 files, 0 bytes, 0 kept

### Requirement: The new-session wizard records what it offered
When the new-session wizard opens from the overview, Cader SHALL record how many repositories it offers. A wizard opened on a fixed folder SHALL record nothing extra.

#### Scenario: The wizard opens with repositories
- **WHEN** the user presses `n` and the wizard offers Northwind.Orders, Northwind.Billing and Northwind.Stock
- **THEN** the log records that the wizard opened offering 3 repositories, and none of their names appears in it

#### Scenario: The wizard opens with none
- **WHEN** the user presses `n` and no repository is found under the roots
- **THEN** the log records that the wizard opened offering 0 repositories

### Requirement: The new-session wizard records its first filter change
Cader SHALL record the first change to the wizard's repository filter, once per wizard: the time since the dialog opened, the kind of the filter's first character (letter or digit, whitespace, control, format or other), how many characters the filter then holds, and whether the dialog had filled its list before it. No character of the filter SHALL be recorded.

#### Scenario: A stray space on opening
- **WHEN** a space reaches the filter 12 ms after the wizard opens, after the list was filled
- **THEN** the log records a first filter change after 12 ms, of kind whitespace, holding 1 character, with the list filled, and no later change is recorded for that wizard

#### Scenario: The user types a name
- **WHEN** the user types "Northwind.Orders" into the filter, starting 1.8 seconds after the wizard opens
- **THEN** the log records one first filter change after 1800 ms, of kind letter or digit, holding 1 character, and neither "Northwind" nor "Orders" appears in the log

#### Scenario: The filter is never changed
- **WHEN** the user opens the wizard and closes it with Esc without typing
- **THEN** the log records the wizard opening and no filter change

#### Scenario: Shared in a problem report
- **WHEN** the user closes the wizard and presses `!`
- **THEN** the report's log lines include the wizard's opening and its first filter change

### Requirement: The counts say what Cader holds now
Whenever Cader writes its counts, to the log file, the crash file or a problem report, it SHALL also write one line giving its own handle count and private memory at that moment, carrying the UTC time and saying that the figures are now rather than since start. The line SHALL hold only those two numbers, and a figure Cader cannot read SHALL be written as unknown rather than leaving the line out.

#### Scenario: A mark shows what Cader holds
- **WHEN** Cader writes its counts at a 10-minute mark while it holds 1,240 handles and 96 MB of private memory
- **THEN** the file gains a line with that moment's UTC time saying Cader now holds 1,240 handles and 96 MB private memory

#### Scenario: Growth shows between marks
- **WHEN** Cader holds 1,240 handles at one mark and 3,040 at the next
- **THEN** the two lines read 1,240 and 3,040, so the growth is visible without other tools

#### Scenario: Written with the other counts only
- **WHEN** the Diagnostic log setting is off for an hour
- **THEN** no line is written to the log file, and the crash file, if Cader crashes, still carries the reading with the other counts

#### Scenario: A problem report carries it
- **WHEN** the user opens a problem report from a console holding 116,475 handles
- **THEN** the report's diagnostics show that reading beside the other counts

#### Scenario: A figure cannot be read
- **WHEN** Windows refuses the handle count at a mark
- **THEN** the line says the handle count is unknown and still gives the private memory

### Requirement: Drawing is counted
Cader SHALL count each pass in which the console draws, keeping the number of passes, the median and 95th percentile of the latest 1,000 and the longest, and SHALL write them with the other counts.

#### Scenario: Counts written
- **WHEN** the counts are written after the console has drawn 2,000 times
- **THEN** a line says draws since start with 2,000 runs and their median, 95th percentile and longest

### Requirement: A prerelease Claude Code version is recorded by its release part
The start line SHALL record a Claude Code version with a prerelease label or build metadata by its release part.

#### Scenario: A beta Claude Code
- **WHEN** `claude --version` prints 2.2.0-beta.1
- **THEN** the start line records Claude Code 2.2.0

### Requirement: A method from an async lambda is named by the method it was written in
A diagnostic name for a method inside an async lambda's or async local function's state machine SHALL be the type and the method the lambda or local function was written in, with no generated characters.

#### Scenario: A failure raised from an async lambda
- **WHEN** a failure is raised from an async lambda written in `DetailLoader.OriginAsync`
- **THEN** the diagnostic log names it `DetailLoader.OriginAsync`
