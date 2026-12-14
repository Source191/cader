## ADDED Requirements

### Requirement: A worktree or branch removed during a scan is gone, not failed
When git cannot read a worktree because its folder has gone, or a branch because git no longer knows it, during a scan that listed it before, the scan SHALL treat it as gone and SHALL NOT record a failure for it. The worktree's row SHALL read its folder as gone and the branch SHALL have no row. Any other git failure SHALL be recorded as today.

#### Scenario: A session's worktree deleted during a scan
- **WHEN** the Worktrees tab's scan has listed Northwind.Orders' worktrees and the user deletes the fix-123 session with its worktree before the scan reads fix-123's changes
- **THEN** the log has no failed line for the scan, and the rescan after the deletion lists no fix-123 row

#### Scenario: A branch deleted during a scan
- **WHEN** a scan has listed Northwind.Orders' branches and the user deletes branch old-spike before the scan counts its commits at risk
- **THEN** the log has no failed line for the scan, and old-spike has no row

#### Scenario: A real failure
- **WHEN** `git status` fails in fix-123's folder, which still exists, because its index is corrupt
- **THEN** the failure is recorded once, as today
