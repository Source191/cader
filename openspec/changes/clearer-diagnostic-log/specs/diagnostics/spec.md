## MODIFIED Requirements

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

#### Scenario: A branch's reflog is read
- **WHEN** Cader runs `git reflog show --date=unix --format=%gd%x09%gs refs/heads/fix-123`
- **THEN** the counts name git `reflog show` and record no format, date or branch

### Requirement: Refreshes are timed
Cader SHALL count each part of a refresh by part (the sessions listing, the sessions enrichment, the worktrees scan, the pull-request refresh), keeping the number of completed runs, the median and 95th percentile of the latest 1,000, and the longest. A part slower than its slow time SHALL also be recorded as a line naming the part and its duration. A cancelled part SHALL NOT be counted; a failed part is recorded as a failure as today.

#### Scenario: A slow scan
- **WHEN** the worktrees scan takes 3.4 seconds
- **THEN** the refresh counts gain a worktrees scan run and the log has a line naming the worktrees scan and 3400 ms, with no folder, repository or worktree name

#### Scenario: The scan waits for the first listing
- **WHEN** the first worktrees scan waits 9 seconds for the sessions tab's first listing and then scans for 0.8 seconds
- **THEN** the worktrees scan is counted as 800 ms and no slow line is recorded for it

#### Scenario: A refresh is cancelled
- **WHEN** the user leaves the Worktrees tab while a scan is running and the scan is cancelled
- **THEN** the refresh counts do not change and no line is recorded

#### Scenario: A usual pull-request refresh
- **WHEN** a pull-request refresh takes 4.6 seconds
- **THEN** the refresh counts gain a run and the log gains no line for it

#### Scenario: A slow pull-request refresh
- **WHEN** a pull-request refresh takes 16 seconds
- **THEN** the log has a line naming the pull-request refresh and 16000 ms

### Requirement: The Diagnostic log setting writes the same events to a file
While the Diagnostic log setting is on, Cader SHALL append each diagnostic event to `%LOCALAPPDATA%\Cader\cader.log` as one line as it is recorded, with exactly the text the in-memory log holds for that event. Turning the setting on or off SHALL take effect from the next event, without a restart, and turning it on SHALL first write the start facts with the time it was turned on and the terminal's size then.

#### Scenario: Setting on
- **WHEN** the Diagnostic log setting is on and the user opens a session in its tab and quits
- **THEN** `cader.log` gains the line naming the open-in-tab effect with its UTC time, and the counts when Cader exits, each count line with the UTC time it was written

#### Scenario: Turned on while Cader runs
- **WHEN** Cader runs with the setting off, and the user turns it on and then stops a session
- **THEN** `cader.log` gains a line giving Cader's version, Claude Code's version, Windows' and .NET's versions and the terminal's size with the time it was turned on, then the line naming the stop effect, and holds no line for anything recorded before the setting was turned on

#### Scenario: Turned off while Cader runs
- **WHEN** the setting is on, the user turns it off and then stops a session
- **THEN** `cader.log` gains no line for the stop, and the in-memory log still holds it

#### Scenario: A file that cannot be written
- **WHEN** the setting is on and `cader.log` is locked by another program
- **THEN** Cader carries on, the line stays in the in-memory log, and nothing on the screen changes

#### Scenario: CADER_LOG left in the environment
- **WHEN** Cader starts with `CADER_LOG` set to `%TEMP%\old.log` and the setting off
- **THEN** no file is written, neither `%TEMP%\old.log` nor `cader.log`

## ADDED Requirements

### Requirement: Cader records how it stopped
Cader SHALL record a stopped line when it ends normally or when its tab or window is closed, saying which and how long it ran, and SHALL write the counts to the log file before it ends in both cases while the Diagnostic log setting is on. The close SHALL be handled within the five seconds Windows allows.

#### Scenario: Quitting
- **WHEN** the user quits Cader with q after it ran for 58 minutes, with the log on
- **THEN** the log's last lines are the counts and a stopped line saying it quit after 58 minutes

#### Scenario: Closing its tab
- **WHEN** the user closes the Windows Terminal tab Cader runs in, with the log on
- **THEN** the log gains the counts and a stopped line saying it was closed with its tab, before the process ends

#### Scenario: Ended without notice
- **WHEN** Cader is ended from Task Manager
- **THEN** the log has no stopped line for that process, which is how such an end shows

### Requirement: A launch records its steps
After each launch from the console's wizard, Cader SHALL record one line giving how long each of its steps took (fetching, pulling, creating the worktree, starting Claude Code, opening the tab), leaving out the steps it did not take, with no name, folder, branch or prompt.

#### Scenario: A new worktree
- **WHEN** a launch fetches for 785 ms, creates the worktree in 2,274 ms, starts Claude Code in 1,744 ms and opens the tab in 150 ms
- **THEN** the log has one line giving those four steps and their milliseconds, beside the start effect's line

#### Scenario: The current branch
- **WHEN** a launch on the current branch starts Claude Code and opens the tab
- **THEN** the line gives only those two steps

#### Scenario: A failed launch
- **WHEN** creating the worktree fails after the fetch
- **THEN** the line gives the fetch and the worktree step's time until it failed, and the failure is recorded as today

### Requirement: Each refresh part has its own slow time
A refresh part SHALL be slow beyond 10 seconds for the pull-request refresh, which no row waits for, and beyond 3 seconds for the sessions listing, the sessions enrichment and the worktrees scan.

#### Scenario: The pull-request refresh
- **WHEN** a pull-request refresh takes 9.9 seconds and another 10.1 seconds
- **THEN** the log gains a slow line for the second only

#### Scenario: The sessions listing
- **WHEN** the sessions listing takes 3.2 seconds
- **THEN** the log gains a slow line naming the sessions listing and 3200 ms

### Requirement: A mark gives the runs since the mark before
Each count line SHALL also say how many runs fell since the mark before. At a 10-minute mark a count line with no runs since the mark before SHALL be left out; the exit write, the crash file and a problem report SHALL keep every line.

#### Scenario: Counts accumulate
- **WHEN** Cader has run `git status` 40 times by the first 10-minute mark and 30 more times by the second
- **THEN** the second mark's line for git `status` says 70 runs since start and 30 since the mark before

#### Scenario: A program that did not run
- **WHEN** `git worktree add` ran 6 times before the first mark and not at all before the second
- **THEN** the second mark has no line for git `worktree add`, and the exit write has one saying 6 runs since start and none since the mark before

### Requirement: A git failure names git's subcommand and exit code
A failure whose exception is git's SHALL add to its summary git's subcommand, as the counts name it from Cader's fixed list of words, and git's exit code, and nothing else of git's run: no argument off the list, no folder and no message.

#### Scenario: A failed status
- **WHEN** `git status --porcelain` exits 128 in C:\Users\me\source\worktrees\Northwind.Orders-fix-123 during a scan
- **THEN** the summary names `GitException`, git `status` and exit 128, and neither the folder nor git's message

#### Scenario: A failed branch count
- **WHEN** `git rev-list --count refs/heads/fix-123 --not --remotes` exits 128
- **THEN** the summary names git `rev-list` and exit 128, and not fix-123
