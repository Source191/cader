## ADDED Requirements

### Requirement: A live worktree under .claude\worktrees is never an orphan
A folder under a repository's .claude\worktrees whose .git file points at a registration that exists SHALL be judged against every repository under the roots: listed by one, it SHALL be shown only as that repository's worktree; belonging to a repository outside the roots, it SHALL be shown as elsewhere; only a copy of a worktree folder, whose registration git lists at another folder, SHALL be an orphan.

#### Scenario: A worktree of a repository outside the roots under .claude\worktrees
- **WHEN** C:\Users\me\source\repos\Northwind.Orders\.claude\worktrees\spike has a .git file naming the existing registration D:\other\Northwind.Ledger\.git\worktrees\spike, and D:\other is not a root
- **THEN** the view shows it with health elsewhere and its repository as Northwind.Ledger, and force-remove is refused

#### Scenario: A worktree of a later repository under .claude\worktrees
- **WHEN** C:\Users\me\source\repos\Northwind.Orders\.claude\worktrees\pay is a worktree of C:\Users\me\source\repos\Northwind.Payments, which lists it
- **THEN** the view shows it once, as a worktree of Northwind.Payments with health ok, and not as an orphan of Northwind.Orders

#### Scenario: A copied worktree folder under .claude\worktrees
- **WHEN** a folder under Northwind.Orders\.claude\worktrees is a copy of another worktree's folder, so its .git file names that worktree's registration, which git lists at the other folder
- **THEN** the view shows the copy with health orphan

### Requirement: A locked worktree whose folder is gone stays locked
A worktree that git reports as locked SHALL show health locked even when its folder is gone or its .git file is missing, as git keeps a locked worktree's registration until it is unlocked, so removal SHALL be refused and nothing SHALL prune its registration.

#### Scenario: Locked worktree on a drive that is not plugged in
- **WHEN** git reports E:\work\Northwind.Orders-fix-123 as locked with the reason "on the travel drive" and the drive E: is not plugged in
- **THEN** the row reads ◆ locked, the pane shows "on the travel drive", and the remove and force-remove keys refuse because the worktree is locked

### Requirement: A deleted leftover is reported when the prune fails
When a broken folder has been deleted and git then fails to prune its repository's registrations, the removal SHALL report the folder as deleted, not as failed, and the registration SHALL be left for a later prune.

#### Scenario: Prune fails after the folder went
- **WHEN** the user removes the broken folder C:\Users\me\source\repos\Northwind.Orders-stale and git worktree prune fails with "fatal: unable to read index"
- **THEN** the folder is gone, the status line says Northwind.Orders-stale was deleted, and no "Failed:" line is shown

### Requirement: A forced removal is judged as the row is when confirmed
Confirming the force-remove dialog SHALL judge the row as the latest scan shows it, not as it was when the dialog opened, so a live session or a lock that appeared meanwhile refuses the removal and the status line names it.

#### Scenario: A session starts while the dialog is open
- **WHEN** the user presses force-remove on the worktree Northwind.Orders-fix-123, a scan then shows the session review-fix working in it, and the user types Northwind.Orders-fix-123 and confirms
- **THEN** nothing is removed and the status line says session review-fix is using it, without suggesting force-remove
