## MODIFIED Requirements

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
