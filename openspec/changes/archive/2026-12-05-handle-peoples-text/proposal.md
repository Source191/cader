# Proposal

## Why

Step 11 of `openspec\implementation-plan.md`: eight rows where the 5 December 2026 review found people's text handled badly. Seven were confirmed with a failing test:

- **Emoji cut in half:** `TextFit` and the detail pane cut text at a character count, so an emoji in a session name or commit subject could be split, leaving half a surrogate pair that draws as a replacement mark.
- **Long names:** a worktree slug had no length limit, so a long session name made a folder path that could pass Windows' 260 characters once the repository's own files were added.
- **Device names:** a session named `con`, `aux`, `nul`, `prn`, `com1` to `com9` or `lpt1` to `lpt9` gave a branch git cannot create on Windows (checked: "cannot lock ref ... Invalid argument").
- **A drive root:** `cader here` at `D:\` had no folder name to use, so it refused for want of a session name.
- **An unlabelled more line:** a worktree whose unpushed commits could not be listed showed "… 7 more" with no Unpushed label.
- **A prerelease Claude Code:** a version such as `2.2.0-beta.1` was recorded as unknown in the diagnostic log's start line. Whether Claude Code prints such versions is unverified; the fix costs nothing either way.

The eighth, `ProcessTimedOutException` formatting seconds in the current culture, is not a bug: Cader runs in invariant globalisation mode, so the current culture is always invariant.

**Implement with:** Sonnet 5.5 at medium effort.

## What Changes

- **A surrogate pair is never cut in half;** a cut may leave the text one character short.
- **A worktree slug is at most 40 characters,** cut at a hyphen, and a device name gains `-session`.
- **`cader here` at a drive root** names the session for the drive (`D drive`).
- **The more line takes the label** when no commit is listed.
- **A prerelease Claude Code version** is recorded by its release part.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `console-layout`: cuts never split an emoji; the more line is labelled.
- `session-launch`: slug length and device names; a drive root's name.
- `diagnostics`: a prerelease Claude Code version.

## Out of scope

Every other row of the implementation plan.

## Impact

- **Implement with:** Sonnet 5.5 at medium effort.
- **Code:** `Domain\TextFit`, `Application\Detail\DetailLayout`, `Domain\WorktreeSlug`, `Application\Launch\HereCommand`, `Application\WordingOfDetail`, `Application\Diagnostics\ClaudeVersion`.
- **Release:** `Version` 0.27.0-preview.13 and a CHANGELOG line.
