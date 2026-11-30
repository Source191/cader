---
paths:
  - "**/ClaudeFolder*.cs"
  - "**/ClaudeSettings*.cs"
  - "**/ClaudeTranscripts*.cs"
  - "**/ChangeFilter*.cs"
  - "**/WatchPlan*.cs"
  - "**/FolderChanges*.cs"
---

# The Claude folder

What Cader watches there and how the folder is found. The evidence is in `docs\verified-facts\claude-code.md`.

## Files Cader watches but never reads (seen 18 November 2026, CLI 2.1.327)

- `<Claude folder>\sessions\<pid>.json` is one file per running session, background ones included, rewritten when its status changes; `<pid>.<hash>.key` files are written beside it at start.
- `<Claude folder>\jobs\<id>\state.json` is one per background job, written as `state.json.tmp.<hex>` then renamed over it, so a watcher sees Created and Changed on the temporary name and Deleted and Renamed on `state.json`. A listing writes nothing for any job but its own.
- Both formats are undocumented, so Cader never opens these files: `Application\ChangeFilter` takes a changed name only as a hint to run the documented listing, and the timers stay as the safety net.

## CLAUDE_CONFIG_DIR (checked 2026-11-14, CLI 2.1.325)

- A full path is used as given (a trailing `\` makes no difference) and a missing folder is created; a relative value is read against the CLI's own working directory; `~` is NOT expanded.
- So Cader treats a value as usable only when it is a full path: no one folder holds every session's files otherwise.
