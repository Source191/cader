# Design

## Decisions

- **`SharedSnapshot.Exchange`** (`Interlocked.Exchange` on its volatile field) takes and clears in one step; `Volatile` stays banned.
- **The race test is a bounded stress test:** an announcer waits up to 500 ms for each of 2,000 messages to be taken while the test thread takes in a tight loop, stopping at the first lost. Before the fix it failed within a second; after it, nothing waits. It is the one `Core.Tests` fact that waits a fixed time, because no seam can pause `Take` between its read and its clear.
- **Rider's `build.txt`:** every IntelliJ-platform install keeps `build.txt` (`RD-261.22158.277`) in its root. No Rider is installed on the machine this was written on, so the owner checks it on his.
- **The submodule rule** is the common folder's name: `.git` means its parent is the main checkout; anything else (a submodule's `.git\modules\<name>`) means the top level is. A linked worktree of a submodule would be placed as its own main checkout, which is rare and no worse than before. Checked against git 2.x in `GitCliWorktreesShould.LocateTheCheckoutOfASubmodule`.
- **`RunningLoads` is deferred** (`proposal.md`); the failing test was not committed.

## Risks

- A Rider with no `build.txt` ranks by path, as all did before.
