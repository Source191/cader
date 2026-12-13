# Spec Delta

## Purpose

Lets Cader remove, on its own and only when the user has turned it on, the worktrees, branches and leftover folders that hold nothing that could be lost and have been finished with for a while.

## ADDED Requirements

### Requirement: Tidying up is off until the user turns it on
Cader SHALL remove nothing on its own while Tidy up automatically is off, which it is by default. While it is on, Cader SHALL tidy up after each Worktrees scan, whether or not the Worktrees tab is shown, and SHALL start no tidy-up while one is still running.

#### Scenario: Off by default
- **WHEN** a new install scans a repository with a merged, Cader-created branch checked out nowhere, last committed to three days ago
- **THEN** the branch is kept and its row stays

#### Scenario: Turned on
- **WHEN** the user turns Tidy up automatically on and the next scan shows that branch
- **THEN** the branch is deleted and the following scan shows no row for it

#### Scenario: Scans while a tidy-up runs
- **WHEN** a tidy-up is still removing a worktree and another scan finishes
- **THEN** no second tidy-up starts until the first has ended

### Requirement: A branch is tidied up only when nothing on it can be lost
Cader SHALL delete a local branch checked out nowhere only when Cader created it, every commit on it is on a remote branch or inside its merged pull request's head, and it is merged: inside its merged pull request's head, or merged into origin's default branch. It SHALL never delete a branch on origin.

#### Scenario: Squash-merged and gone
- **WHEN** Cader created the branch fix-123 in Northwind.Orders, pull request #41 merged it four days ago, its tip is #41's head, and its upstream is gone
- **THEN** the local branch fix-123 is deleted

#### Scenario: Pushed but not merged
- **WHEN** Cader created the branch spike, every commit is on origin/spike, and its pull request is open
- **THEN** spike is kept

#### Scenario: Commits after the merge
- **WHEN** Cader created the branch fix-123, #41 merged it, and it has one commit after #41's head
- **THEN** fix-123 is kept

#### Scenario: A hand-made branch
- **WHEN** the branch spike-refunds was not created by Cader, is merged, and has nothing on no remote
- **THEN** spike-refunds is kept

### Requirement: A worktree is tidied up only when nothing in it can be lost
Cader SHALL remove a worktree only when Cader created it, it has no changed or untracked files, every commit on its branch is on a remote branch or inside its merged pull request's head, it has no lock, no session of any kind working in it (running, stopped or failed), no ignored file outside the build output folders bin, obj, .vs and TestResults, and its branch is merged as a tidied branch must be. Its branch SHALL go with it.

#### Scenario: Finished worktree
- **WHEN** Cader created C:\Users\me\source\worktrees\Northwind.Orders-fix-123, it is clean with nothing unpushed and no session, and fix-123 was squash-merged by #41 two days ago
- **THEN** the worktree, its folder and the branch fix-123 are removed

#### Scenario: Commits only in the merged head
- **WHEN** that worktree's branch fix-123 has three commits on no remote branch because origin deleted it after the squash merge, and #41's head contains all three
- **THEN** the worktree and fix-123 are removed

#### Scenario: A commit after the merge
- **WHEN** that worktree's branch has one commit that #41's head does not contain
- **THEN** the worktree is kept

#### Scenario: A stopped session in it
- **WHEN** that worktree qualifies but the stopped session fix-123 has it as its folder
- **THEN** the worktree is kept, so the session can still be resumed

#### Scenario: A local settings file
- **WHEN** that worktree qualifies but holds the ignored file .env
- **THEN** the worktree is kept

#### Scenario: Build output only
- **WHEN** that worktree qualifies and its only ignored files are under bin and obj
- **THEN** the worktree is removed

#### Scenario: A worktree Cader did not create
- **WHEN** a clean, merged worktree with no session was made with git worktree add by hand
- **THEN** it is kept

### Requirement: Nothing is tidied up within a day of its last change
Cader SHALL NOT tidy up a branch or a worktree until 24 hours have passed since the later of its pull request's merge, as the host recorded it, and its branch's last commit.

#### Scenario: Merged this morning
- **WHEN** a Cader-created worktree qualifies and its pull request merged three hours ago
- **THEN** it is kept, and tidied up by the first scan more than 24 hours after the merge

#### Scenario: No merge time recorded
- **WHEN** a Cader-created branch is merged into origin's default branch, its host recorded no merge time, and its last commit was two days ago
- **THEN** it is deleted

### Requirement: An empty leftover folder is tidied up
Cader SHALL delete an orphan, broken or empty folder that holds no files when it is inside a repository root or the worktree root, whoever made it, pruning a broken folder's registration as the remove key does. A leftover folder holding any file SHALL be kept.

#### Scenario: An empty folder
- **WHEN** the scan shows C:\Users\me\source\worktrees\Northwind.Orders-old with health empty
- **THEN** the folder is deleted

#### Scenario: An orphan with files
- **WHEN** the scan shows an orphan folder holding twelve files
- **THEN** the folder is kept

### Requirement: Tidying up judges again as it acts
Before removing anything, Cader SHALL read again the facts the decision rests on, as the remove key does: a leftover folder's files from the disc, and a worktree's changes, unpushed commits and sessions from git and the latest listing. Anything that no longer qualifies SHALL be kept.

#### Scenario: Files written after the scan
- **WHEN** an empty leftover was scanned and a program has since written a file into it
- **THEN** the folder is kept

#### Scenario: A session started after the scan
- **WHEN** a qualifying worktree was scanned and the user has since started a session in it
- **THEN** the worktree is kept

### Requirement: A tidy-up says what it removed
When a tidy-up removes anything, the Worktrees tab's status line SHALL say how many worktrees (each with its branch), branches checked out nowhere and leftover folders it removed, leaving out a count of none, as a success. A removal that fails SHALL be left for a later scan, recorded in the diagnostic log as a count and a reason, and SHALL NOT be shown as a failure. A tidy-up that removes nothing SHALL show nothing.

#### Scenario: Several removed
- **WHEN** a tidy-up removes two worktrees, with their branches, and four branch rows' branches
- **THEN** the status line says two worktrees and four branches were tidied up, and names no folders

#### Scenario: A folder in use
- **WHEN** a tidy-up removes a worktree whose emptied folder a tab still holds
- **THEN** the status line counts the worktree, the empty folder is listed with health empty, and a later tidy-up deletes it once the tab has closed

#### Scenario: Nothing qualifies
- **WHEN** Tidy up automatically is on and a scan finds nothing to tidy up
- **THEN** the status line is unchanged
