---
paths:
  - "**/WorktreeRemover*.cs"
  - "**/LeftoverFiles*.cs"
  - "**/RemoveWorktreeHandler*.cs"
  - "**/DeleteSessionHandler*.cs"
  - "**/TidyUpHandler*.cs"
  - "**/GitPointer*.cs"
  - "**/WorktreeHealth*.cs"
  - "**/WorktreeInventory*.cs"
  - "**/IFolderDeleter*.cs"
  - "**/FolderDeletion*.cs"
  - "**/GitWorktreeRemoveShould.cs"
---

# Removing worktrees

What may be deleted, and what Windows and git do while a folder is in use.

## Deleting folders

- **Only through `IFolderDeleter`,** which only `WorktreeRemover` holds (`LayeringShould.HandTheFolderDeleterOnlyToWorktreeRemover`), only strictly inside a repository root or the worktree root (`RemovalReason.OutsideTheRoots`, never forced). `RemoveWorktreeHandler` and `DeleteSessionHandler` read a leftover's existence and files (`Application\LeftoverFiles`) from the disc as the key is pressed.
- **Live checkouts are never leftovers:** a worktree whose `.git` file points at a live registration of a repository outside the roots is `WorktreeHealthKind.Elsewhere` (`HealthReason.RepositoryOutsideRoots`), a real worktree to the keys but refused removal (`RemovalReason.RepositoryOutsideRoots`).
- So is any `.git` file whose target exists (a bare repository's worktree, a `--separate-git-dir` checkout), its repository read from the gitdir's shape and a relative gitdir from the `.git` file's folder.
- **The tidy-up's doors:** `TidyUpHandler` sends a leftover through `RemoveWorktreeHandler` and a worktree through `WorktreeRemover` with `RemovalDecision.RemoveWorktree(Forced: false)`, after listing the sessions afresh (a running one keeps it) and removing its stopped ones; git's own refusal guards changes, and the branch the remover keeps is deleted with force, as the line's verdict (`Domain\TidyVerdicts`) found nothing at risk.

## Removing a worktree in use (13 November 2026, git 2.56.0.windows.4)

- Git's "Permission denied" on `git worktree remove` is `GitException.InUse`, read only in `GitCli`.
- Git deletes the worktree's contents, its `.git` file and its registration before failing on a folder a process has as its working directory, and exits 255 (`GitWorktreeRemoveShould` keeps it).
- So `WorktreeRemover` tries to delete the emptied folder for about five seconds, then finishes the removal and its branch either way, and the worktrees view lists any empty folder under the worktree root as empty.
