# Design

## Decisions

- **`TextFit.Start` and `End`** back off one character where the cut would split a surrogate pair; `DetailLayout` cuts through `TextFit.CutEnd`, which also stops a zero-width cell holding an ellipsis. Widths stay counted in UTF-16 characters, so a cut text may be one short and is padded.
- **40 characters for a slug:** with a 40-character repository name and `C:\Users\<name>\source\worktrees\`, the worktree's folder stays under 100 characters, leaving the repository's own paths the rest. Cut at the last hyphen so a word is not halved.
- **`-session` for a device name,** verified against git 2.56.1.windows.2 (`locale.md`, evidence in `docs\verified-facts\windows.md`). Only bare names matter: a slug has no dots.
- **`D drive`** reads as a session name and slugs to `d-drive`.
- **`ProcessTimedOutException` is left as it is:** the tool and its tests run with `InvariantGlobalization`, and a test cannot even make `de-DE` current.

## Risks

- A long session name's new worktree gets a shorter folder and branch than before; existing worktrees are not renamed.
