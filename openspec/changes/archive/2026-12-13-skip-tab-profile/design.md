# Design

## Context

A tab is a `Ports\TabLaunch` built by `Application\TabScripts` and opened by `Adapters\Terminal\WindowsTerminal`. `WindowsTerminalArguments.ForTab` ends every tab's arguments with `<pwsh> -NoExit -EncodedCommand <script>`, so the profile always runs. Session tabs come from `TabScripts.Attach` (through `OpenTabHandler`, which a start, resume, rename, adopt and Enter all use) and the trust tab from `TabScripts.Trust`; `Shell`, `Update` and `ScriptUpdate` build the others.

Settings flow `config.json` → `Ports\UserConfig` → `Application\SettingsFile.From` → `Domain\Settings`, held by `CurrentSettings`; `SettingsFile.ToConfig` writes back, leaving out each constant default. `last-run.json` is written by `WhatsNewOnStart` on a released version's first start (from 0.20.0) and by the update key, and read back as `LastRun.Ran` or `Never`.

## Goals / Non-Goals

**Goals:** skip the profile in session and trust tabs on request; new installs skip it, existing installs keep it until their owner changes it; the decision is made once and kept.

**Non-Goals:** the shell and update tabs; the Windows Terminal profile's own command line.

## Decisions

- **`-NoProfile` sits in `WindowsTerminalArguments`:** `TabLaunch` gains a `TabProfile` (`Run`, `Skip`, a closed enum in Ports), and `ForTab` puts `-NoProfile` before `-NoExit` for `Skip`. The adapter already owns pwsh's flags; the script itself cannot skip a profile that has run before it. [about_Pwsh](https://learn.microsoft.com/powershell/module/microsoft.powershell.core/about/about_pwsh) documents `-NoProfile`.
- **`TabScripts` decides the profile:** it takes `CurrentSettings` and reads it on each `Attach` and `Trust`, as every tab's shape lives there and a save applies to the next tab. `Shell`, `Update` and `ScriptUpdate` say `Run`.
- **The file always names the setting:** unlike the other booleans, `ToConfig` writes `runPowerShellProfile` whatever its value, so an absent property means only "never decided"; a reset (`Without` drops it, which reads as `false`) is written back as `false` and stays decided. Its default when absent is `false`, the new install's answer.
- **The start decides once:** `Application\TabProfileDecision.DecideAsync`, run by `ConsoleComposition` after the settings load and before `ScreenLoop` (whose `WhatsNewOnStart` writes `last-run.json`), reads the stored config and, when it names no `runPowerShellProfile`, saves `true` if `ILastRunVersion` answers `Ran` and `false` if `Never`, through `CurrentSettings.UpdateAsync`. Alternatives rejected: comparing the last run with a fixed version (a preview never records a run, so a preview user's choice to turn it off would be undone on every start), and deciding without saving (a new install's second start would find a run recorded and flip to on).
- **An unreadable file is never overwritten:** `ReadConfigAsync` answers `UserConfig.Missing` both for no file and for one it cannot read, so `IUserConfig` gains `ConfigUnreadableAsync` (true when the file exists and does not parse); the decision then does nothing and the setting reads `false`, rather than logging the refused save (#455) on every start. `JsonFileStore.WriteConfigAsync`'s refusal uses the same check, and `InMemoryState` gets a switch that reads as missing and refuses a save, as the file store does.
- **A failed save is logged, not fatal:** the decision's write failing is recorded as `Failed(FailureSite.TabProfileDecision, ...)` with its `ExceptionSummary`, and the console starts; the next start tries again.
- **Toggle path copies Diagnostic log:** `ConfigRow.PowerShellProfile(bool On)` after Default place, `ConfigView` Enter → `ToggleTabProfile` → `ToggleTabProfileHandler` → `ToggleTabProfileOutcome(bool On)`, `ResetTarget.PowerShellProfile`, wording in `WordingOfConfig`, `WordingOfReset` and `WordingOfOutcomes`.

## Risks / Trade-offs

- **A start writes `config.json`:** once, on the first start of this version. A real `cader` run headless from a session on a machine whose file lacks the setting would write it too (`headless` memory), with the same answer the owner's own start would give.
- **An existing install with no `last-run.json`** (cleared state folder, or only ever run before 0.20.0) is taken as new and skips the profile; the row shows it and Enter puts it back.
- **Without the profile** a failed attach leaves a plain prompt, and the trust tab's `claude` misses whatever the profile sets (proxy variables, `CLAUDE_CONFIG_DIR`), which then matches the environment Cader starts sessions with.
