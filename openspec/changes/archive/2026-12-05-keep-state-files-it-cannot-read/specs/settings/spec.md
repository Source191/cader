## ADDED Requirements

### Requirement: A save never writes over a settings file Cader could not read
When `config.json` exists but cannot be read (corrupt, holding a value of the wrong type, or denied), saving any setting SHALL be refused and leave the file as it is, and the status line SHALL say that `config.json` could not be read and to fix or remove it, then save again. A missing `config.json` SHALL still be written by a save.

#### Scenario: A toggle after a hand edit with a typo
- **WHEN** `config.json` holds the roots `C:\Users\me\source\repos` and `D:\work` with a missing comma, Cader has started with every default, and the user turns update checks off on the Config tab
- **THEN** `config.json` is left exactly as it was, and the status line says it could not be read and to fix or remove it, then save again

#### Scenario: A file Cader may not read
- **WHEN** `config.json` exists but the user's account is denied reading its contents and the user saves the settings dialog
- **THEN** nothing is written and the status line says `config.json` could not be read

#### Scenario: No settings file yet
- **WHEN** there is no `config.json` and the user saves a worktree root
- **THEN** `config.json` is written holding it
