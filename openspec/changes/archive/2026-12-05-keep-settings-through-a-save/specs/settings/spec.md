## ADDED Requirements

### Requirement: Custom editor arguments survive any save
The custom editor's arguments SHALL read back from the dialog's arguments line exactly as saved: an argument that is empty, holds a space or holds a double quote is shown in double quotes, with a double quote inside written as two. Saving any setting SHALL leave the arguments unchanged.

#### Scenario: A quote in an argument
- **WHEN** the custom editor's arguments are `--title`, `say "hi"` and `{folder}`, and the user saves a new worktree root
- **THEN** the arguments are still `--title`, `say "hi"` and `{folder}`

#### Scenario: An empty argument
- **WHEN** the custom editor's arguments are `-n`, an empty argument and `{folder}`
- **THEN** the arguments line reads `-n "" {folder}` and saving it keeps all three

### Requirement: A setting's dialog saves only its own setting
A setting's dialog SHALL save only the setting it edits (the Open folder with dialog its executable and arguments too), applied to the settings current when the save runs, so a toggle or reset saved while it opened is kept.

#### Scenario: A toggle still being written
- **WHEN** the user turns Check for updates off, and before that is written opens the Worktree root dialog and saves a new worktree root
- **THEN** both are saved: the update check is off and the worktree root is the new one

### Requirement: A repository root listed twice is read once
A repository root that `config.json` lists more than once SHALL be read once, in the place it first appears, so that no setting's dialog is refused for it.

#### Scenario: A root repeated by hand
- **WHEN** `config.json` lists `D:\work` twice and the user saves a new worktree root
- **THEN** the save succeeds and `config.json` lists `D:\work` once
