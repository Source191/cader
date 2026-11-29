## ADDED Requirements

### Requirement: A scan re-reads only the repositories that changed
A worktrees scan SHALL read a repository's worktrees and branches again only when they may have changed since they were last read, and otherwise SHALL use what the last scan read. Every scan SHALL still read each live worktree's changed files and unpushed commits and everything on disc, and its rows SHALL be the same as a full scan's.

#### Scenario: A timed rescan with nothing changed
- **WHEN** the Worktrees tab is shown, 55 repositories are listed and nothing in their git folders has changed for a minute
- **THEN** the 15-second rescan reads no repository's worktree or branch listing and reads each live worktree's changes and unpushed commits

#### Scenario: A worktree added in one repository
- **WHEN** the user runs `git worktree add` in Northwind.Orders
- **THEN** the rescan that follows reads Northwind.Orders' worktrees and branches again and no other repository's, and lists the new worktree

#### Scenario: A file edited in a worktree
- **WHEN** a session edits a file in fix-123 and the Worktrees tab is shown
- **THEN** fix-123's CHANGES cell counts it at the next timed rescan, as today

#### Scenario: A change heard during a scan
- **WHEN** a commit lands in Northwind.Orders while a scan is reading it
- **THEN** the scan after reads Northwind.Orders again

#### Scenario: Overlapping scans
- **WHEN** the 15-second scan is reading Northwind.Orders, the user removes a worktree there, and the rescan after the removal returns before the earlier scan
- **THEN** the scan after both reuses what the later rescan read, and the removed worktree stays gone

### Requirement: A repository that may have changed is read again
A scan SHALL read a repository's worktrees and branches again when its git folder recorded a change since they were last read, a linked worktree's folder or `.git` file has come or gone since, their last read failed, F5 was pressed, an action was taken from the console, a repository's watch lost changes, or five minutes have passed.

#### Scenario: A worktree's .git file deleted by hand
- **WHEN** the user deletes the `.git` file in fix-123's folder in Explorer
- **THEN** the next scan reads Northwind.Orders' worktrees again and shows fix-123 as broken, though nothing in its git folder changed

#### Scenario: A read that failed
- **WHEN** Northwind.Orders' branch listing fails during a scan
- **THEN** the next scan reads Northwind.Orders' worktrees and branches again rather than keeping what failed

#### Scenario: F5
- **WHEN** the user presses F5 on the Worktrees tab while no scan is running
- **THEN** every repository's worktrees and branches are read again

#### Scenario: The reload after an action
- **WHEN** the user removes a worktree from the Worktrees tab
- **THEN** the rescan after the removal reads every repository's worktrees and branches again, whether or not a watch has yet reported the removal

#### Scenario: The safety net
- **WHEN** a change in Northwind.Billing's git folder was never reported and five minutes have passed since it was last read
- **THEN** the next scan reads Northwind.Billing's worktrees and branches again

#### Scenario: A watch overflows
- **WHEN** a repository's watch reports that it lost changes
- **THEN** the next scan reads every repository's worktrees and branches again

### Requirement: A reference change is read by the next scan
A change to a repository's references (a commit, a fetch, a branch created, renamed or deleted, references packed), its config (a branch's upstream set) or a worktree's lock SHALL mark that repository to be read again by the next scan, and SHALL NOT start a scan.

#### Scenario: A commit in a worktree
- **WHEN** a session commits on fix-123 in Northwind.Orders while the Worktrees tab is shown
- **THEN** no scan starts because of it, and the next timed rescan reads Northwind.Orders again and shows fix-123's new last commit

#### Scenario: A branch deleted in a shell
- **WHEN** the user runs `git branch -D spike` in Northwind.Orders while the Worktrees tab is shown
- **THEN** the next timed rescan drops the spike branch row

#### Scenario: An upstream set in a shell
- **WHEN** the user runs `git branch --set-upstream-to=origin/main spike` in Northwind.Orders
- **THEN** no scan starts because of it, and the next timed rescan reads Northwind.Orders again with spike's new upstream

#### Scenario: A worktree locked in a shell
- **WHEN** the user runs `git worktree lock` on fix-123 in Northwind.Orders
- **THEN** no scan starts because of it, and the next timed rescan shows fix-123 as locked

## MODIFIED Requirements

### Requirement: Git's housekeeping starts no scan
Changes to a repository's index, objects, references, logs or lock files SHALL NOT start a scan, so git's everyday work in a shell and Cader's own git reads never make the worktrees rescan; a reference change SHALL only mark its repository to be read again by the next scan, and Cader's own reads SHALL mark nothing.

#### Scenario: Git's own housekeeping
- **WHEN** the user runs `git status`, `git fetch` or `git commit` in a listed worktree
- **THEN** no scan starts because of it

#### Scenario: Cader's own scan
- **WHEN** a scan reads every listed repository's status
- **THEN** that scan starts no other scan and marks no repository to be read again

#### Scenario: Cader's own prune
- **WHEN** a scan prunes origin's deleted branches in Northwind.Orders
- **THEN** no scan starts because of it, and the next scan reads Northwind.Orders again
