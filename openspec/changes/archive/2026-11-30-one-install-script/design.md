# Design

## Context

See proposal.md, Why. The script is run three ways: piped through `iex`, as a scriptblock with switches, and with `-File` by the update tab (`TabScripts.ScriptUpdate`). Tests dot-source it and replace its functions.

## Goals / Non-Goals

**Goals:** one copy of every shared function; the update tab's call unchanged.

**Non-Goals:** changing what an install or an uninstall does, beyond the proposal's two fixes.

## Decisions

- **Parameter sets, `Install` (default) and `Uninstall`:** `-Uninstall` is mandatory in its set and `-RemoveSettings` belongs to it alone, so `-Uninstall -Prerelease` fails as a parameter error before anything runs. A mode string was rejected: switches read better in a one-liner.
- **No `uninstall.ps1` shim:** a script that downloads another to run it would keep the short one-liner at the cost of a second asset to attest and explain. The owner chose the longer one-liner (30 November 2026).
- **The script may delete the folder it runs from:** PowerShell reads a script whole before running it, so an uninstall started from the installed copy works.
- **`Assert-CaderFullLanguage` takes what to do by hand,** the one difference between the two copies.
- **Here-strings** end lines with the file's own line ending. `.gitattributes` decides it, so a test compares text with line endings normalised, and Markdown written to GitHub joins with LF as now.
- **The state file list** stays in the script, since it must work with no Cader to ask. `SourceConventionsShould` (Infrastructure tests) reads the `Path.Combine(folder, "...")` names in `JsonFileStore` and fails when the script lacks one.

## Risks / Trade-offs

- [A preview user's bookmarked `uninstall.ps1` one-liner] → `releases/latest` never carried it, so it answered 404 already.
- [A restored digest bug at GitHub would block installs] → GitHub has given every asset a digest since June 2025, and the error names the release page for installing by hand.
