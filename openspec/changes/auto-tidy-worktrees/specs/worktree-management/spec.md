## ADDED Requirements

### Requirement: Cader remembers a branch it created after its worktree goes
When Cader removes a worktree it created and keeps its branch, it SHALL go on recording that it created the branch, by repository and branch name, until the branch is deleted, so the branch row left behind is still Cader's own to the branch rules and to tidying up. A branch whose record was dropped before this version SHALL count as not created by Cader.

#### Scenario: Branch kept after a removal
- **WHEN** the user removes the clean Cader-created worktree Northwind.Orders-fix-123, whose squash-merged branch fix-123 git does not count as merged, and answers Keep
- **THEN** the branch row fix-123 counts as created by Cader

#### Scenario: Branch deleted later
- **WHEN** the user then deletes the branch row fix-123
- **THEN** Cader no longer records fix-123 as its own, and a branch later made by hand with that name counts as not created by Cader

#### Scenario: Branch deleted with its worktree
- **WHEN** the user removes a Cader-created worktree and its merged branch is deleted with it
- **THEN** Cader records neither the worktree nor the branch as its own
