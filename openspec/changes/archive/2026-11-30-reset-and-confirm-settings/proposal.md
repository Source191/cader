# Proposal

## Why

Every save writes every setting, so saving one freezes the others at the defaults of that day. A `config.json` saved before the default changed keeps listing sessions every 5 seconds although the default is now 30, and nothing in Cader puts a setting back. The refresh dialogs also take any interval without saying what it costs: at 1 second Claude Code is started about as fast as it can finish. And the tooltip is wrong: with the timer off a waiting session's bell still rings within about two seconds, since a change Claude Code records refreshes the tab.

**Implement with:** Opus 5.5 at high effort: the settings file's shape, read by older and newer versions, and a question inside a dialog.

## What Changes

- **Reset:** on the Config tab `r` puts the selected setting back to its default and `R` every setting, each after asking, with the value now and the default in the question. Roots are reset together. Setup and account rows are not reset and say so.
- **Defaults are not frozen:** a saved file leaves out the worktree base, place, update check, diagnostic log, Before branching and both intervals while they are the default. Roots, worktree root and editor are always written.
- **A changed interval is confirmed:** Save on a refresh dialog asks, with Save and Keep editing, saying what the new interval means against the saved one: how many more or fewer runs an hour and what each costs when faster, what shows later when slower, and what still refreshes when off. An unchanged interval just closes.
- **The tooltip and the stale words** say what off really does.
- **The user guide** says how to reset, from the tab and by hand.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `settings`: what a saved file leaves out; a changed interval is confirmed; resetting.
- `config-tab`: the reset keys; the refresh rows' tooltip.

## Out of scope

- Telling a value chosen at the old default from one frozen there: an existing 5 stays until it is reset.
- A warning for the other settings.
- Resetting Cader's history, accounts or state.
- Multiple Claude accounts beyond naming a session's owner, a later change.

## Impact

- `SettingsFile`, `UserConfig` (left out when null), `Settings` (the defaults and reset), `SettingsView`, `SettingsEffect`, `SettingsInput`, `SettingsDialog`, `ConfigView`, `DialogEffects`, `DialogName`, `SettingsReset`, the effects `AskToReset` and `ResetSettings` with its handler, `Wording`.
- The user guide, `console-refreshing.md`, `CHANGELOG.md` and `Version`.
