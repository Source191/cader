## ADDED Requirements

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
