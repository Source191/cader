# Proposal

## Why

Step 4 of `openspec\implementation-plan.md`: five places where the 5 December 2026 review found Cader could act on the wrong process, copy a secret, or give a child the wrong settings. All five were confirmed with a failing test:

- **A reused process id:** `ProcessRegistry` ends a confirmed process by its id alone, so if the process has gone and Windows has given its id to another, that one is ended.
- **A negated pattern:** `.worktreeinclude`'s `!pattern` lines are read as patterns to include, so a file the user excluded (a production secret) is copied into every new worktree.
- **A link out of the worktree:** a folder of the new worktree that is a junction or symbolic link has an included file copied through it, outside the worktree.
- **The account's own settings:** every `CLAUDE_CODE_*` variable is dropped from a child, including one the user set for their account on purpose, such as `CLAUDE_CODE_GIT_BASH_PATH`.
- **A trailing dot:** `C:\Tools\edit.cmd.` passes as a custom editor that is not a batch file, but Windows runs it through cmd.exe, which parses the folder's path, so `&` in a folder name runs a command.

**Implement with:** Opus 5.5 at high effort: processes and secrets.

## What Changes

- **A process is ended only while it is the confirmed one:** its start time is read through the handle that ends it, and a process that started at another time is left running.
- **Negated patterns exclude:** a `!` line in `.worktreeinclude` keeps the files it matches out, whatever line includes them.
- **Nothing is copied through a link:** a file whose folder in the new worktree is a link is left out.
- **The account's own variables stay:** a variable Cader would drop is kept when the user's or the machine's environment sets it to the same value.
- **A trailing dot or space is no disguise:** a custom executable whose name ends in `.cmd` or `.bat` once trailing dots and spaces are dropped is refused as a batch file.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `session-attach`: a process is ended only while its start time is the confirmed one.
- `session-launch`: `.worktreeinclude` honours negated patterns and copies nothing through a link; a child keeps the account's own variables.
- `settings`: a batch file named with a trailing dot or space is refused.

## Out of scope

- A later `.worktreeinclude` line re-including what a negation excluded: an exclusion always wins.
- Every other row of the implementation plan.

## Impact

- **Implement with:** Opus 5.5 at high effort.
- **Code:** `Infrastructure\Processes\ProcessRegistry`, `Infrastructure\Processes\ProcessRunner`, `Infrastructure\Git\WorktreeIncludeCopier`, `Domain\InheritedEnvironment`, `Domain\EditorChoice`.
- **Tests:** `ProcessRegistryIntegrationShould`, `WorktreeIncludeCopierShould`, `InheritedEnvironmentShould`, `EditorChoiceShould`.
- **Release:** `Version` 0.27.0-preview.6 and a CHANGELOG line.
