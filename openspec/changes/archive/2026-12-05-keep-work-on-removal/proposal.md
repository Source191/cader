# Proposal

## Why

The test quality review of 5 December 2026 found seven places where removing a worktree, or deleting the session in one, decides wrongly whether work is deleted (step 1 of `openspec\implementation-plan.md`). The worst: deleting a session removes its worktree while another session is still working in it, and a live worktree under `.claude\worktrees` that git lists under another repository reads as an orphan, which a forced removal deletes. Work deleted this way cannot be got back, so these come first.

**Implement with:** Opus 5.5 at high effort: deletion rules, where a wrong fix loses data.

## What Changes

- **Delete looks for other sessions:** deleting a session lists the sessions again after the job is removed, and keeps its worktree when another live session works in it, naming that session; a listing that fails keeps the worktree too.
- **A live checkout under .claude\worktrees is never an orphan:** a folder there whose `.git` file points at a registration that exists is judged once every repository is read. A repository outside the roots makes it elsewhere, refused removal; a repository under the roots lists it as its own row, and only a copy its registration does not name stays an orphan.
- **A lock outlives its folder:** a locked worktree whose folder has gone (an unplugged drive) stays locked, so removal is refused and nothing prunes its registration.
- **A failed prune after the folder went:** the removal says the folder was deleted rather than failing, as the deletion has happened; the registration is left for the next prune.
- **A forced removal judges the row as it is now:** confirming the force dialog judges the row the latest scan shows, so a session that appeared while the dialog was open refuses the removal.
- **The fake answers as the port does:** `FakeFolders.IsEmpty` answers false for a missing or refused folder, as `IFolders` says, instead of throwing.
- **A cloud placeholder folder** (OneDrive) is a reparse point that `FolderDeletion` removes as a link, which may fail part-way. No test can make one without a sync provider, so this row is left unverified for the owner to try.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `session-attach`: delete keeps the worktree while another live session works in it, or when the sessions cannot be listed.
- `worktree-management`: a live checkout under `.claude\worktrees` is not an orphan; a locked worktree whose folder is gone stays locked; a failed prune after a leftover's folder went reports the deletion; a forced removal is judged against the row as the latest scan shows it.

## Out of scope

- Telling a cloud placeholder from a link in `FolderDeletion` until the owner has seen one fail.
- Sessions started after the latest scan in the worktrees view: the forced removal is judged against the latest scan, and the next scan shows a newer session.
- Every other row of the implementation plan, which later steps take.
- Multiple Claude accounts beyond naming a session's owner.

## Impact

- **Implement with:** Opus 5.5 at high effort.
- **Code:** `Application\Actions\DeleteSessionHandler`, `Application\Actions\WorktreeRemover`, `Application\WorktreeInventory`, `Application\Views\WorktreesView`, `Application\Wording`, `Domain\WorktreeHealth`, `Domain\RemovalReason`, `TestDoubles\FakeFolders`.
- **Tests:** `DeleteSessionHandlerShould`, `WorktreeInventoryShould` (Infrastructure), `WorktreeHealthShould`, `RemoveWorktreeHandlerShould`, `WorktreesViewShould`, `FakeFoldersShould`.
- **Release:** `Version` 0.27.0-preview.3 and a CHANGELOG line.
