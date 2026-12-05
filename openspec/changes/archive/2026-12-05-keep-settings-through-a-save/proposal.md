# Proposal

## Why

Step 3 of `openspec\implementation-plan.md`: three places where the 5 December 2026 review found a save changing a setting it did not touch.

- **Custom editor arguments:** every setting's dialog carries the custom editor's arguments through one line of text and back. An argument holding a double quote loses it, and an empty argument is dropped, so saving the worktree root quietly changes the editor's command.
- **A toggle undone:** a setting's dialog saves every setting as it was when the dialog opened. A toggle or reset still being written when it opened is put back by the dialog's save.
- **A repeated root:** a `config.json` naming one repository root twice opens every setting's dialog with a problem its fields do not show ("already listed"), and none of them can be saved.

**Implement with:** Opus 5.5 at high effort: settings, where a wrong fix loses the user's choices.

## What Changes

- **Arguments survive the line:** the dialog's arguments line quotes an argument that is empty or holds a double quote, writing a double quote inside quotes as two, and reads it back as the same argument. A line typed with no doubled quotes reads as now.
- **A dialog saves only its own setting:** the dialog's save applies its one setting (the Open folder with dialog its executable and arguments too) to the settings current when the save runs, so a toggle or reset saved meanwhile is kept.
- **A root is read once:** repeated repository roots in `config.json` are read as one, keeping the first, so every setting's dialog opens with nothing to refuse.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `settings`: custom arguments keep their quotes and empty arguments through a save; a dialog saves only its own setting; a repeated root is read once.

## Out of scope

- Telling the user that a root was listed twice: the next save writes it once.
- Every other row of the implementation plan.

## Impact

- **Implement with:** Opus 5.5 at high effort.
- **Code:** `Domain\CommandArguments`, `Domain\Settings` (`Resolve`), `Application\Views\SaveSettings`, `Application\Views\SettingsScope`, `Application\Actions\SaveSettingsHandler`, `Tui\DialogEffects`.
- **Tests:** `CommandArgumentsShould`, `SaveSettingsHandlerShould`, `SettingsViewShould`, `SettingsShould`.
- **Release:** `Version` 0.27.0-preview.5 and a CHANGELOG line.
