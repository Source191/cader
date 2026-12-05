# Tasks

**Implement with:** Sonnet 5.5 at medium effort: one PowerShell function and its Pester tests, with no C# and no change to Cader.

## 1. Check the copy Cader runs

- [x] 1.1 Red: in `test\Scripts\Install.Tests.ps1`, a new `Describe 'The Claude Code check'` with `It 'reads the native copy before the PATH'`: `Get-CaderUserHome` mocked to a `TestDrive` folder holding `.local\bin\claude.exe`, `Find-CaderProgram` answering `C:\Program Files (x86)\WinGet\Links\claude.exe`, and `Invoke-CaderClaudeVersion` answering `2.1.337 (Claude Code)` for the native path and throwing for the other. Verify: it fails because the PATH copy is read first. Commit. (it failed first as `Get-CaderUserHome` did not exist yet, the seam this cycle adds.)
- [x] 1.2 Green: add `Get-CaderUserHome` (answers `$HOME`) and `Invoke-CaderClaudeVersion -Path` (runs `& $Path --version 2>$null | Out-String`), and make `Get-CaderClaudeCodeVersion` take the native copy first, then `Find-CaderProgram 'claude.exe'`. Verify: `Invoke-Pester test\Scripts` passes. Commit. (222 passed.)
- [x] 1.3 Red: `It 'falls back to the PATH when there is no native copy'` and `It 'answers nothing when there is no copy'`. Verify: whichever fails does so for the right reason; if both already pass after 1.2, note it and move on. Commit. (both passed after 1.2, so they guard the fallback rather than drive it.)

## 2. A copy that will not start

- [x] 2.1 Red: `It 'lists a copy that will not start without stopping'`: no native copy, `Find-CaderProgram` answering the WinGet Links path, `Invoke-CaderClaudeVersion` throwing; `Invoke-CaderPrerequisites` lists `Claude Code 2.1.309 or later (C:\Program Files (x86)\WinGet\Links\claude.exe found, but Windows would not start it)`, offers `Install-CaderClaudeCode`, and throws nothing. Verify: it fails on the thrown error. Commit. (failed with "Access is denied.")
- [x] 2.2 Green: `Get-CaderClaudeCodeVersion` catches a failure to start and answers what it found as a value (a version, a copy that would not start with its path, or none); `Get-CaderPrerequisites` sets `Found` to the whole phrase (`2.1.300 found`, or the path and `found, but Windows would not start it`), and the listing prints ` ($($prerequisite.Found))`. Verify: `Invoke-Pester test\Scripts` passes, `counts an old Claude Code as missing, naming the version found` included. Commit. (225 passed; the copy that would not start is answered as an object with `NotStarted`, its path.)
- [x] 2.3 Refactor: one comment above `Get-CaderClaudeCodeVersion` saying it reads the copy Cader runs, in Cader's order (`ClaudeExecutable.Locate`). Verify: `Invoke-Pester test\Scripts` and `install.ps1 under Windows PowerShell 5.1` pass. Commit. (225 passed, the 5.1 run included; the script stays ASCII.)

## 3. Release and checks

- [x] 3.1 `CHANGELOG.md`: a Fixed line under Unreleased saying the install script no longer stops when a copy of Claude Code on the PATH will not start, and checks the copy Cader runs, ending with the pull request number. Verify: `.github\scripts\Assert-ChangelogUpdated.ps1 -Base origin/main -Head HEAD` passes. (pull request #451.)
- [x] 3.2 Run `Invoke-Pester test\Scripts`, `dotnet build -c Debug`, `dotnet format --verify-no-changes`, `.github\scripts\Assert-ClaudeContextBudget.ps1 -Root .` and `openspec validate installer-skips-unrunnable-claude --strict`. Verify: all pass. (all passed.)
- [ ] 3.3 Owner check: on the machine with the broken WinGet copy, run the changed `install.ps1` from the branch (`& .\install.ps1 -Prerelease`, Cader closed). Verify: no Claude Code prerequisite is listed and Cader installs; the owner ticks it in the pull request. (owed: listed in the pull request.)

## Workflow follow-up

- Archive the change in the pull request that completes it.
