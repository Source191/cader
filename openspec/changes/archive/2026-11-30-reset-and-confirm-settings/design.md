# Design

## Context

See proposal.md, Why. Settings are read once at start and replaced whole on a save (`CurrentSettings.UpdateAsync`, one change after another). `RefreshTimes` (step 5) holds the default intervals.

## Goals / Non-Goals

**Goals:** a changed default reaches whoever never chose a value. **Non-Goals:** a settings version number or a migration.

## Decisions

- **Left out when equal to the default:** `SettingsFile.ToConfig` answers null for such a member and the JSON leaves nulls out (`JsonIgnoreCondition.WhenWritingNull` for that file alone, so a preset editor's empty command is left out too). Recording "chosen" beside each value was rejected: it doubles the file for one case, choosing exactly today's default. The owner chose this (30 November 2026).
- **Only constant defaults:** a root, the worktree root (which follows the first root) and the editor are always written, so a new home folder or root never moves worktrees silently.
- **Older versions** read a missing member as their own default, as they always have.
- **Confirm is an effect of the reducer:** `SettingsView` answers `SettingsEffect.Confirm(settings, change)` when the one interval in scope differs from the saved one; `SettingsDialog` asks through `Confirm.Ask` over itself and sends `SettingsInput.Confirmed` or stays open. `change` is a closed `RefreshChange` (`Faster`, `Slower`, `TurnedOff`, `TurnedOn`) with both intervals and the `RefreshedTab`; `Wording` makes the sentences.
- **The numbers** are runs an hour, 3600 over the interval, and the measured cost (a listing about 2 seconds and 190 MB of Claude Code, `docs\performance-monitoring.md`), worded as about.
- **One effect, `ResetSettings` over a `ResetTarget`** (a setting, or everything), with `AskToReset` before it: two effects would differ only in their target. `SettingsReset` takes a value out of the file's record and reads it back, so a default is exactly what a missing value gives.
- **Reset goes through `CurrentSettings.UpdateAsync`,** so it composes with a toggle being saved. The diagnostic log and update check take effect as their toggles do. A setting already at its default says so and asks nothing. A refresh row's question carries the same sentences as the confirmation.

## Risks / Trade-offs

- [`R` is destructive] → it asks, lists what changes, and the previous file is not kept elsewhere; the user guide says to copy it first.
- [A person reads `config.json` to learn the settings] → the Config tab shows all; the user guide lists what is left out.
