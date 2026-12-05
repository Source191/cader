# Design

## Context

Step 4 of `openspec\implementation-plan.md`: five rows, each confirmed with a failing test before its fix.

## Decisions

- **The start time is read through the ending handle.** `ProcessRegistry` takes the `Process`'s own handle, reads its start time with the same `GetProcessTimes` call the confirmations used, and ends it only when the two match exactly. While Cader holds that handle Windows cannot give the id to another process, so the check and the end act on one process.
- **An exclusion always wins.** `.worktreeinclude` follows .gitignore syntax, where a later line can re-include what a negation excluded; the globbing matcher applies excludes after includes, so a negated line excludes whatever its order. Copying less than asked is the safe side for secrets.
- **Links are found by walking the target's folders.** Before a file is copied, each folder from the worktree down to the file's own is checked for a reparse point; one found means the file is left out and not listed as copied. The worktree's own folder is not checked: the user chose where it is.
- **The account's value, not a list of names.** Claude Code sets a growing set of `CLAUDE_CODE_*` markers, some of them secrets (a messaging token), so dropping by prefix stays; a variable is kept only when the user's (or else the machine's) persistent environment holds it with the same value, read by `ProcessRunner` and decided by `InheritedEnvironment`. A value a session changed is still dropped.
- **Trailing dots and spaces are trimmed before the extension is read,** as Windows trims them when it opens the file (checked 5 December 2026: `edit.cmd.` started cmd.exe, which ran `whoami` from a folder argument `C:\a&whoami`).

## Risks

- **Reading the account's environment for each dropped variable:** a registry read or two per dropped name per child; children are started a few times a minute.
