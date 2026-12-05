# Proposal

## Why

Step 9 of `openspec\implementation-plan.md`: five rows where the 5 December 2026 review found the wrong state after a race or a clock change. All five were confirmed with a failing test; four are fixed here:

- **A lost announcement:** `Announcements.Take` read and then cleared in two steps, so a release the update check announced between them was never said. A stress test lost one within its first few hundred announcements.
- **A clock moved back:** a last check recorded in the future (written while the clock was ahead) stopped the daily update check until the clock caught up; the update key already treated it as due.
- **Rider by path:** Rider installs were ranked by the whole path, so any install under `C:\Users` beat a newer one under `C:\Program Files`.
- **A submodule:** the main checkout was taken as the parent of git's common folder, which for a submodule is `.git\modules\<name>` in its superproject, so a session in a submodule was placed in a folder named `modules`.

The fifth, `RunningLoads`, is confirmed but left for the owner: an unreserved reload (after an action) takes over a scan's reservation, and if it ends before the reserved scan starts a second scan can be reserved. The fix needs the reload to reserve too, which reaches into `Tui\TableBody`; the cost of the bug is one extra scan.

**Implement with:** Opus 5.5 at high effort.

## What Changes

- **Taking an announcement is one step,** so none is lost.
- **The daily update check runs when the clock has moved back** past the last check.
- **Rider is ranked by the build its `build.txt` names,** whatever place installed it; installs without a readable one rank below, by path as before.
- **A submodule is its own main checkout.**

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `tool-updates`: the daily check after a clock moved back.
- `folder-actions`: the newest Rider by build.
- `worktree-management`: a submodule's checkout.

## Out of scope

- `RunningLoads` (above).
- Every other row of the implementation plan.

## Impact

- **Implement with:** Opus 5.5 at high effort.
- **Code:** `Application\Announcements`, `Application\SharedSnapshot`, `Domain\UpdateCheckRule`, `Infrastructure\Processes\EditorLocator`, `Infrastructure\Git\GitCli`.
- **Release:** `Version` 0.27.0-preview.11 and a CHANGELOG line.
