# Proposal

## Why

The install script checks Claude Code by running `claude --version` on the first `claude.exe` on the PATH. On a machine where that copy is a machine-wide winget install that Windows refuses to start ("Access is denied"), the call throws and the whole script stops before Cader is installed. The working copy that native Claude Code installed in `~\.local\bin` is never looked at, although it is the copy Cader itself runs, because Cader looks there first.

**Implement with:** Sonnet 5.5 at medium effort: one PowerShell function and its Pester tests, with no C# and no change to Cader.

## What Changes

- **The copy Cader runs:** the script checks the same `claude.exe` Cader will run: the native `~\.local\bin\claude.exe` first, then the first `claude.exe` on the PATH. A broken copy elsewhere on the PATH no longer matters to the install, as it does not matter to Cader.
- **A copy that will not start:** when the copy checked cannot be started, the script carries on and lists Claude Code with that copy's path and that Windows would not start it, then offers Claude Code's own installer as it does for a missing or old one. Accepting puts a working native copy where Cader looks first.
- **Never stops the install:** reading Claude Code's version can no longer end the script. Cader is installed whatever the check finds, as the requirement already says.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `installation`: a new requirement that the prerequisites check reads the Claude Code copy Cader runs, and lists a copy that cannot be started like a missing one instead of stopping the script.

## Out of scope

- Warning that a `claude` typed in a terminal reaches a broken copy earlier on the PATH: that is the PATH's order, not Cader's, and Cader never runs it.
- Removing or repairing another Claude Code install, or changing the PATH's order.
- How Cader finds Claude Code (`ClaudeExecutable.Locate`), which already prefers the native copy.
- The other prerequisites' checks, which only look for a file and run nothing.
- Multiple Claude accounts beyond naming a session's owner.

## Impact

- **Implement with:** Sonnet 5.5 at medium effort.
- **Code:** `install.ps1` (`Get-CaderClaudeCodeVersion` and the prerequisites listing), `test\Scripts\Install.Tests.ps1`.
- **Release:** `install.ps1` is not part of the packaged tool, so no version is raised; users get the fix from the next stable release, whose assets the one-liner downloads. A Fixed line goes under Unreleased in `CHANGELOG.md`.
- **Docs:** none needed; the README already says the script checks for Claude Code 2.1.309 or later.
