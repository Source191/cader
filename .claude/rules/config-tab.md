---
paths:
  - "**/Config*.cs"
  - "**/WordingOfConfig*.cs"
  - "**/SetupFacts*.cs"
  - "**/SetupItem*.cs"
  - "**/SetupState*.cs"
---

# The Config tab

Its rows and what their keys do. The settings dialogs are in `console-dialogs.md`.

## Rows and keys

- **Rows:** `ConfigView` over `ConfigRow`s (`ConfigRows.For(settings, SetupFacts)`), a case per setting; then one `Heading` the selection steps over (`ListPolicy.Selectable`) and any filter hides (`ConfigSection.Setup`); then one `Setup` case per piece of setup, its key stable across a save.
- **Settings rows:** shown at once. `CheckForUpdates`, `DiagnosticLog` and `PowerShellProfile` are toggled in place by Enter. Sessions refresh and Worktrees refresh each open a one-box dialog (`SettingsScope.SessionsRefresh`, `WorktreesRefresh`) that asks before saving a changed interval (`SettingsEffect.Confirm`, `RefreshChange`). `r` and `R` reset (`AskToReset`, `SettingsReset`); `SettingsFile` writes no constant default.
- **PowerShell profile:** a `config.json` without `runPowerShellProfile` is decided once at start by `TabProfileDecision` (on if a run is recorded) and always written after; `TabScripts` reads it for each session and trust tab.
- **Accounts:** a second heading, `ConfigSection.Accounts`, heads the `Account` rows `AccountCatalogue` remembers, shown only when there is one; Enter renames a label through `AskForAccountLabel` and `NameDialog`.
- **The Cader row** heads the setup: `SetupState.ThisCopy`, amber with another copy (`installing.md`).
- **The Claude folder row** (after Settings file) is `SetupState.Folder` over `Domain\ClaudeFolder`, read once at start by `SharedParts` from `CLAUDE_CONFIG_DIR`; `c` and `f` act on the folder itself.
- **The log rows:** the Diagnostic log file row is `SetupState.LogFile` while the setting is on and `SetupState.LogOff` while off, both carrying the `LogFiles` (`cader.log` and `cader.log.1`, each `Written` with its size or `Absent`) that `SetupFactsReader` reads through `IDiagnosticLogFiles`.
- **The older log:** `ConfigRows` adds a `SetupItem.OlderDiagnosticLogFile` row (`SetupState.OlderLog`) only once the files are read and `cader.log.1` is `Written`.
- **Keys on those rows:** `f` on either log row and on Settings file raises `OpenFileInEditor` (every other path row `OpenFolderInEditor`); `d` on either log row raises `ClearDiagnosticLog` (a dialog effect, confirmed in `DialogEffects`) or explains `NoLogToClear` or `LogFilesNotRead`, and on any other row `ClearsOnlyTheLog`.
- **Reading setup:** `SetupFactsReader` reads off the UI thread each time the tab is shown, after every action its keys dispatch (`TableBody` reloads a tab when an effect settles, so a save or a clear shows at once) and on F5. It has no refresh timer.
