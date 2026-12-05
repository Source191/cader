# Design

## Context

`Get-CaderClaudeCodeVersion` in `install.ps1` takes `Find-CaderProgram 'claude.exe'` (the first PATH match), falls back to `$HOME\.local\bin\claude.exe` only when the PATH has none, and runs `& $claude --version`. A copy Windows refuses to start makes that call throw a terminating error, so the script ends before `Install-Cader`. Cader's own `ClaudeExecutable.Locate` looks the other way round: the native `.local\bin` copy first, then the PATH.

The prerequisites listing prints each one's `Found` as ` (<Found> found)`; for Claude Code, `Found` is the version read.

## Goals / Non-Goals

**Goals:**
- The script checks the copy Cader will run, in Cader's order.
- Nothing in the Claude Code check can end the script.

**Non-Goals:**
- Trying every `claude.exe` until one starts: Cader runs one copy, and a working copy Cader would not run proves nothing.
- Telling apart why a copy would not start (permissions, a policy, a broken link): the remedy offered is the same.

## Decisions

- **Cader's order, not every candidate:** look at `.local\bin\claude.exe` first, then the first PATH match, as `ClaudeExecutable.Locate` does. Trying each candidate until one starts was the first idea, but it could pass a PATH copy while Cader runs a broken native one, or the reverse. Following Cader's order means the check says something true about the copy Cader runs.
- **The version read as a small function the tests mock:** `Invoke-CaderClaudeVersion -Path` runs `& $Path --version` and answers the printed text; `Get-CaderClaudeCodeVersion` wraps it in `try`/`catch` and answers what it found as a value: a version, a copy that would not start (with its path), or none. The Pester tests mock `Invoke-CaderClaudeVersion` to throw, and a `Get-CaderUserHome` function so the native path points at a `TestDrive` folder, as `installing.md` requires.
- **The listing prints what was found as written:** `Found` becomes the whole phrase (`2.1.300 found`, or `C:\Program Files (x86)\WinGet\Links\claude.exe found, but Windows would not start it`), and the listing prints ` (<Found>)`. The old case's words do not change.
- **Any failure to start counts:** the `catch` takes every exception from starting the copy, not only access denied, so a missing link target or a corrupt file is treated the same way. Text a copy prints that holds no version stays "no version read", listed as missing with nothing found, as today.

## Risks / Trade-offs

- [A native copy that starts but a PATH copy that would be what the user types is broken] → Out of scope; Cader never runs it, and the user's own `claude` command is the PATH's business.
- [A copy that starts but hangs on `--version`] → Not seen; left as today, as a time limit would need a background job in Windows PowerShell 5.1.
- [The fix reaches users only with the next stable release] → The one-liner fetches `install.ps1` from the latest stable release; until then `-SkipPrerequisites` gets past it, as the owner did.
