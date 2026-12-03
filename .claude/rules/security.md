---
paths:
  - "src/Source191.Cader.Infrastructure/Processes/**"
  - "src/Source191.Cader.Infrastructure/PullRequests/**"
  - "src/Source191.Cader.Infrastructure/Terminal/WindowsTerminal*.cs"
  - "src/Source191.Cader.Infrastructure/Terminal/EncodedCommand.cs"
  - "src/Source191.Cader.Infrastructure/Claude/ClaudeExecutable.cs"
  - "**/TabScripts*.cs"
  - "**/PowerShellScript*.cs"
  - "**/BatchFileArgument*.cs"
  - "**/RemoteRepository*.cs"
  - "**/Editor*.cs"
  - "**/SessionId*.cs"
  - "**/ConfirmedProcess*.cs"
  - "**/ProgramLabel*.cs"
  - "**/PathFolders*.cs"
  - "**/ProgramLocat*.cs"
  - "**/*Executable*.cs"
  - "**/SettingsProblem.cs"
  - "**/LaunchPlanBuilder*.cs"
  - "**/HereCommand*.cs"
  - "**/TerminalTab*.cs"
  - "**/TabRegistration*.cs"
  - "**/CloseEmptyTerminals*.cs"
  - "**/AdoptSessionHandler*.cs"
  - "**/ReleaseNotes*.cs"
---

# Security

The detail behind the security and privacy invariants in `CLAUDE.md`. Diagnostics are in `diagnostics.md`, Terminal's settings in `terminal-settings.md`, deleting folders in `removing-worktrees.md`.

## Programs and arguments

- **Markers:** Cader drops NO_COLOR, CLAUDECODE, CLAUDE_PID and CLAUDE_CODE_* from its children (`InheritedEnvironment`), not from itself.
- **Full paths only:** every program Cader starts is found once as it starts and run by its full path. `Adapters\Processes\ProgramLocator` searches the PATH's full-path folders only (`PathFolders.Searchable`, the one filter every PATH search applies, az.cmd's and the VS Code shim's included) for the `.exe` only.
- **Why:** CreateProcess looks in the parent's current directory before the PATH for a bare name, so a planted `git.exe` would run (`ProgramLocatorShould`; security review of 2026-10-29).
- **Claude and git:** `ClaudeExecutable.Locate` answers a `ClaudeLocation` (`Found`, `BatchFileOnly`, `Missing`); `Application\RequiredPrograms.Check` turns it and git's location into both paths or `Wording.ClaudeIsABatchFile`, `ClaudeNotFound` or `GitNotFound` (Claude Code's first), and `Composition\LaunchParts` prints it and exits 1.
- **Other programs:** `ProgramLocator.Locate` answers a `Ports\ProgramLocation` (`Found`, `Missing`). `GitHubPullRequests`, `AzureDevOpsPullRequests` (through `AzureCliExecutable.Locate`), `WindowsTerminal` (wt.exe and the tab's pwsh.exe, named by full path in `WindowsTerminalArguments`) and `Desktop` take one and report a `Missing` one where it is needed.
- **Editors:** a folder reaches an editor as one element of an argument list built by `EditorCommand`, never through a command line or cmd.exe, and the locator never answers a `.cmd` shim. `IEditorLocator` finds a preset's real executable as a `ProgramLocation` (Visual Studio's through `vswhere -latest -property productPath`, run by its full path).
- **Starting programs:** `IDesktop.StartAsync` starts a program detached through ShellExecute from the same cleaned `pwsh` child, executable and arguments as Base64 (`StartProgramScript`), so it inherits none of the console's handles or Claude Code markers; a refusal is reported by Windows' sentence for its native error code alone.
- **No batch file is given outside text:** never text from a person, a repository or a listing. A custom editor's executable must be a full path (`SettingsProblem.ExecutableNotFullPath`).
- **`Domain\BatchFileArgument.IsSafe`** (letters, digits, space, dot, underscore, hyphen, slash) is the one rule for what `az.cmd` gets: remote names (`RemoteRepository`) and a branch looked up alone (`PullRequestCatalogue`, `AzureDevOpsPullRequests`, `BranchNotGivenToAz`); a repository listing gives none.
- **Pull request heads:** a head commit comes from the host's listing and reaches git only through `Domain\CommitId.TryParse` (40 or 64 hex digits). `GitHubPullRequests` reads `headRefOid` from `gh pr list --json`; a missing, blank or unreadable one is `HeadCommit.NotRecorded` and the pull request is still listed.
- **Azure DevOps heads:** `AzureDevOpsPullRequests` reads `lastMergeSourceCommit.commitId`, the source branch's head at the last merge as [GitPullRequest](https://learn.microsoft.com/javascript/api/azure-devops-extension-api/gitpullrequest) documents it (15 November 2026), not yet seen on a real repository (track-branches task 6.3).
- **PowerShell source:** user text is never interpolated into it. A tab's script reaches `wt.exe` Base64-encoded for [`pwsh -EncodedCommand`](https://learn.microsoft.com/powershell/module/microsoft.powershell.core/about/about_pwsh), and every value inside (paths, ids, folder names, messages) is built by `TabScripts` through `PowerShellScript.Quote`.
- **Quoting:** `Quote` doubles all five characters [PowerShell reads as a single quote](https://learn.microsoft.com/powershell/module/microsoft.powershell.core/about/about_quoting_rules) (`'` and U+2018 to U+201B); `PowerShellQuotingShould` checks it against real `pwsh`. Every semicolon reaching `wt.exe` is escaped by `WindowsTerminalArguments` (`windows.md`).
- **Release notes** come from outside the program (the changelog at a release's tag, the one beside the program): `Domain\ReleaseNotes.TryParse` drops every control character and keeps only headings and one-line entries, shown as text; the release page's URL is built from the version alone (`Application\ReleasePage`). Versions are winget-pkgs' folder names or GitHub release tags that pass `ReleaseVersion.TryParse`.
- **Updates run no downloaded code:** a script install's tab runs the `install.ps1` installed beside the program, by pwsh's full path (`updating.md`).

## Processes and identities

- **Ending a process:** only as a `Domain\ConfirmedProcess`, which `IProcessRegistry.Terminate` and `EndCleanly` require and only three doors make.
- **The doors:** `TryConfirm` for a listed id (started no later than the session's listed start plus five seconds; close-empty lists the others in `Gone` and adopt answers `ProcessGone`); `TryConfirmClaim` for a tab's shell (the recorded start exactly, as `TabRegistration.TryConfirmShell` and `IsLive` check); `TryConfirmParent` for a step up to Windows Terminal (a parent started no later than its confirmed child).
- **Finding it:** `ProcessRegistry.WithProcess` uses .NET 11's `Process.TryGetProcessById` (false for a gone id); a protected process's `Win32Exception` stays caught. An id of 0 or less never reaches it, as each door needs a start time the registry read.
- **Tab owners:** a registration is a session's (`TabOwner.ForSession`), the wizard's new job's until a listing names its session and the tab has claimed it (`ForJob`, filed as `job:<id>`), or the console's. `TabRegistrations.For(Session)` finds a session's by either id; the owner never confirms a shell, only the claim does (`TryConfirmShell`).
- **No `KillOnParentExit`:** its job would end, with the console, the programs Cader starts to outlive it (`windows-processes.md`, 14 November 2026).
- **Command lines carry secrets,** so `ProcessRegistry.UsageOf` reduces one with `ProgramLabel` to a package or executable name and answers only that `ProcessUsage.Label`; the command line never leaves the method.
- **Session ids:** a `SessionId` is ASCII letters, digits and hyphens with a letter or digit first, so no listed id can be read as an option or hold a path separator. `TerminalTab` walks up only through parents `TryConfirmParent` accepts, so a reused parent id never names another tab's shell.
- **The trust tab** (`TabScripts.Trust`) runs plain `claude` in the repository and starts no session; its script holds only the folder's name, quoted.

## Claude Code's files

- **Trust flags only:** `Adapters\Claude\ClaudeTrustRecords` opens `.claude.json` read-only, sharing it with Claude Code's writes, and keeps only the `projects` keys whose `hasTrustDialogAccepted` is true; the account details beside them are skipped by the streaming reader and never held. A failure is recorded by `TrustRecords` as `Failed(TrustRecords)` with its `ExceptionSummary` alone, and nothing from the file reaches a log, an outcome or a child.
- **The wizard's trust tab** (`TabScripts.Trust`) runs plain `claude` in the folder, and its script holds only the folder's name, quoted, never anything typed in the wizard.
