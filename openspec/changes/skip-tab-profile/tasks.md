# Tasks

**Implement with:** Opus at medium effort; a toggled setting copies the Diagnostic log row's path end to end, and the one new rule is the start's decision.

## 1. The setting

- [ ] 1.1 `SettingsFileShould`: a file naming `runPowerShellProfile` of `true` reads on, a file without it reads off, and `ToConfig` names it whether on or off; add `RunPowerShellProfile` to `UserConfig` (and its `Equals`), `Settings` (`TabProfileWhenUnset = false`, `WithTabProfileToggled`, `WithTabProfile`), `SettingsText` and `SettingsFile`.
- [ ] 1.2 `SettingsResetShould`: resetting the PowerShell profile asks when it is on and leaves it off, written as `false`; add `ResetTarget.PowerShellProfile`, its `Differs` and `Without` arms and `WordingOfReset`'s name and value.
- [ ] 1.3 `JsonFileStoreShould`: `runPowerShellProfile` round-trips through `config.json`, and `"yes"` reads as a corrupt file.

## 2. Tabs

- [ ] 2.1 `WindowsTerminalArgumentsShould`: a `TabProfile.Skip` launch puts `-NoProfile` between pwsh's path and `-NoExit`, and a `Run` launch has none; add `Ports\TabProfile` and the `TabLaunch` member.
- [ ] 2.2 `TabScriptsShould`: `Attach` and `Trust` say `Skip` while the setting is off and `Run` while on, read at each call; `Shell`, `Update` and `ScriptUpdate` say `Run`; `TabScripts` takes `CurrentSettings`.
- [ ] 2.3 `OpenTabHandlerShould` and `OpenTrustTabHandlerShould`: a tab opened with the setting off carries `Skip` to the terminal.

## 3. The start's decision

- [ ] 3.1 `JsonFileStoreShould`: `ConfigUnreadableAsync` is false with no file and with a good one, and true for a file that is not JSON; add it to `IUserConfig`, `JsonFileStore` and `InMemoryState` (a switch).
- [ ] 3.2 `TabProfileDecisionShould`: no setting with a run recorded saves on, with none saves off, keeping every other setting; a named setting writes nothing; an unreadable file writes nothing and reads off; a failed write is logged as `Failed(FailureSite.TabProfileDecision, ...)` and does not throw.
- [ ] 3.3 Wire `TabProfileDecision` in `ConsoleComposition` after `CurrentSettings.LoadAsync` (composition, untested).

## 4. The Config row

- [ ] 4.1 `ConfigRowsShould`: a PowerShell profile row after Default place reads on or off; add `ConfigRow.PowerShellProfile` and its `SettingsScope` arm (no dialog).
- [ ] 4.2 `WordingOfConfigShould`: its label, value and tooltip.
- [ ] 4.3 `ToggleTabProfileHandlerShould`: Enter's effect turns it the other way, saves and answers `ToggleTabProfileOutcome`; `WordingOfOutcomesShould` and `StatusTonesShould` for the outcome's sentence and Success tone; register it in `Composition`.
- [ ] 4.4 `ConfigViewShould`: Enter on the row raises `ToggleTabProfile` and `r` asks to reset it.

## 5. Release and docs

- [ ] 5.1 `Version` to 0.27.0-preview.3, a `CHANGELOG.md` line, the user guide's Config section and `config-tab.md`'s settings rows bullet.
- [ ] 5.2 `dotnet build -c Debug`, the full test suite, `dotnet format --verify-no-changes`, `Assert-ClaudeContextBudget.ps1` and `openspec validate skip-tab-profile` pass.
- [ ] 5.3 Owner checks, in the pull request: the hand-off check; a session tab opens without the profile's output while the setting is off, and Claude's screen draws as before.
