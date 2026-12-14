# Proposal

## Why

The owner's diagnostic log of 13 December 2026 (0.27.0-previews, one hour of everyday use) shows Cader running about 57 to 84 child processes a minute while nothing is happening, and every launch from the wizard being followed by a pile-up: the worktrees scan takes 11 to 14 seconds instead of its usual 0.7 to 1.5, `az repos pr list` takes 5 to 10 seconds instead of 2, and pull-request refreshes take 10 to 16 seconds. Each child is a process start on Windows (about 100 to 200 ms of git, about 2 s of Python for `az`), so the console makes the machine busier than its work needs, and slowest just after a launch, when a new Claude Code session is also starting.

Where the processes go, from the log's counts:

- **After a launch,** the hold on refreshes ends and the sessions listing, a scan reading every changed repository eight reads at a time, and up to four `az` processes start together, beside the new session and the fresh checkout.
- **Each scan** counts every live worktree's unpushed commits with `git rev-list` even when the repository's layout, and so every head and every remote ref, is unchanged (dozens of `rev-list` runs a scan, 2,430 in the hour).
- **Each pull-request lookup** first reads, one after another, the reflog of every on-screen branch, branches that exist only on origin included; those have no local reflog, so the read fails every minute (136 failed runs in the hour) and the lookup's host listing waits behind them.
- **Each sessions refresh** asks git again about a session folder outside any repository every 30 seconds (about six failed `git rev-parse` runs a minute), though such a folder rarely becomes a repository.

## What Changes

- **Pull-request lookups run at most two at once,** not four: `az` is a Python start each time, and two keep up with a minute's window for every repository on screen.
- **Pull-request lookups wait while a worktrees scan reads git,** and start when it ends, so the scan after a launch no longer competes with `az`. The rows still never wait for a lookup.
- **A lookup reads the creation only of branches that exist locally,** and reads them alongside the host's listing rather than before it. An origin-only branch has no local creation to read; what its row shows is unchanged.
- **A worktree's unpushed commits are kept with its repository's layout:** while the layout is reused (nothing under the repository's `refs`, `packed-refs` or a worktree's `HEAD` has changed, and five minutes have not passed), the scan reuses the count taken at the same head, and counts again whenever the layout is read again. Changed files are still read every scan.
- **A session folder git says is outside any repository is asked about again after five minutes,** not 30 seconds; a folder git locates, and a failed read, keep today's behaviour.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `pull-requests`: lookups run two at once, wait while a scan reads git, and read only local branches' creation.
- `worktree-management`: a scan reuses a worktree's unpushed commit count while its repository's layout is reused.
- `session-listing`: a folder outside any repository is kept for five minutes.

## Impact

- **Implement with:** Opus at high effort; it changes when concurrent reads start (a gate shared by the scan and the catalogue) and what a scan may reuse, where a mistake shows stale counts rather than failing a test loudly.
- **Code:** `PullRequestCatalogue` (slots, the gate, creation reads), a scan gate held by `WorktreeInventory.ScanAsync`, `RepositoryLayout` and `WorktreeInspector` (the kept count), `SessionRowEnricher.LocateAsync`, `Domain\RefreshTimes` (a new `SessionFolderOutside`), their tests and `.claude\rules\console-refreshing.md`, `worktree-scanning.md`.
- **Release:** `Version` to the next free 0.27.0 preview and a `CHANGELOG.md` line.
- **Owner check:** with the log on, start three sessions from the wizard and compare the scan, pull-request refresh and `az` lines after each with the 13 December log; compare one idle ten minutes' counts too.
- **Out of scope:** the sessions listing's cadence and `claude agents` (memory was judged not worth optimising on 29 October 2026); the detail pane's reads of the selected row; the pull-request window itself (60 seconds); one `az` call per Azure DevOps project; multiple Claude accounts beyond naming a session's owner.
