# Design

## Context

Claude Code keeps per-folder state in `~\.claude.json`, which also holds account details. CI seeds `projects.<path>.hasTrustDialogAccepted` there on throwaway runners (`claude-code.md`), with forward-slash keys and a capital drive letter. Nothing else about trust is documented, and the project context allows only the documented CLI surface.

## Goals / Non-Goals

**Goals:**
- A mark before typing, right whenever the facts hold, and no mark rather than a wrong one when they do not.

**Non-Goals:**
- Being the authority on trust: the launch's own "Workspace not trusted" is.

## Decisions

- **Facts before code:** the first tasks verify the key's spelling, parent and worktree inheritance and the file's write pattern on the owner's machine with the current CLI, by reading the file by hand with the owner, never from a test or a scripted session. If a parent folder's trust covers the folders under it, the match walks up; if the spelling varies, the match ignores case and separators.
- **Read only the flags:** the adapter streams the JSON with `Utf8JsonReader` and keeps only each project key with `hasTrustDialogAccepted` true, as a set of folder paths; nothing else from the file is held or logged.
- **Off the UI thread, once per wizard:** read as the wizard opens, with the recent repositories, so the dialog never waits on it longer than that read already does.
- **Fail safe:** any read or parse failure answers "unknown", and unknown marks nothing.

## Open Questions

- Does a trusted parent folder (for example `C:\Users\me\source`) trust every repository under it?
- Should the mark be re-read while the wizard stays open (needed by `trust-from-the-wizard`), or only as it opens?

## Risks / Trade-offs

- [Claude Code changes the file's shape] → the mark disappears or goes wrong, but no start is refused; the facts carry a date and version to re-check.
- [The file is large or being written] → a failed read marks nothing.
