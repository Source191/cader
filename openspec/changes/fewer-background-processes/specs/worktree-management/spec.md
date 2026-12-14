## MODIFIED Requirements

### Requirement: A scan re-reads only the repositories that changed
A worktrees scan SHALL read a repository's worktrees and branches again only when they may have changed since they were last read, and otherwise SHALL use what the last scan read. Every scan SHALL still read each live worktree's changed files and everything on disc; a live worktree's unpushed commits SHALL be counted again whenever its repository's worktrees and branches are read again, and otherwise reused for the same head. Its rows SHALL be the same as a full scan's.

#### Scenario: A timed rescan with nothing changed
- **WHEN** the Worktrees tab is shown, 55 repositories are listed and nothing in their git folders has changed for a minute
- **THEN** the 15-second rescan reads no repository's worktree or branch listing, reads each live worktree's changes, and counts no worktree's unpushed commits again

#### Scenario: A worktree added in one repository
- **WHEN** the user runs `git worktree add` in Northwind.Orders
- **THEN** the rescan that follows reads Northwind.Orders' worktrees and branches again and no other repository's, and lists the new worktree

#### Scenario: A file edited in a worktree
- **WHEN** a session edits a file in fix-123 and the Worktrees tab is shown
- **THEN** fix-123's CHANGES cell counts it at the next timed rescan, as today

#### Scenario: A commit in a worktree
- **WHEN** a session commits on branch fix-123 in its worktree
- **THEN** the next scan reads Northwind.Orders again and fix-123's unpushed commits are counted again, one more than before

#### Scenario: A commit on a detached head
- **WHEN** a session commits in the spike worktree, whose head is detached
- **THEN** the next scan reads Northwind.Orders again and counts spike's unpushed commits again

#### Scenario: A push
- **WHEN** the user pushes fix-123 to origin
- **THEN** the next scan reads Northwind.Orders again and fix-123's unpushed commits read none

#### Scenario: A change heard during a scan
- **WHEN** a commit lands in Northwind.Orders while a scan is reading it
- **THEN** the scan after reads Northwind.Orders again

#### Scenario: Overlapping scans
- **WHEN** the 15-second scan is reading Northwind.Orders, the user removes a worktree there, and the rescan after the removal returns before the earlier scan
- **THEN** the scan after both reuses what the later rescan read, and the removed worktree stays gone
