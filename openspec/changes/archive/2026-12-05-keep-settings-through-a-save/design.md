# Design

## Context

Step 3 of `openspec\implementation-plan.md`: three possible bugs where a save changes a setting it did not touch. Each is confirmed with a red test first; a row whose test passes is dropped.

## Decisions

- **Doubled quotes, not backslashes, for a literal quote.** `CommandArguments.Join` quotes an argument that is empty or holds a space or a double quote, and writes a quote inside as `""`; `Split` reads `""` inside quotes as one quote. Backslash escaping, as Windows' own command line parsing uses, would change how a typed `C:\Tools\` followed by a quote reads, and paths are what this line mostly holds. A line with no doubled quote inside quotes reads exactly as before.
- **The scope travels with the save.** `SaveSettings` carries the dialog's `SettingsScope` beside its settings, and the handler applies that scope's members of the dialog's settings to the current ones inside `CurrentSettings.UpdateAsync`, so it runs after any change already being written and over what that change saved. The merge is on `UserConfig`, as `SettingsReset` works, so a setting at its default stays unnamed in the file ("A default is not frozen by a save") and the scope says which members it owns in one closed switch.
- **Repeated roots are dropped in `Settings.Resolve`,** the one door every `Settings` from a file goes through, keeping the first. The dialog still refuses a root typed twice, so the user is told when they are the one repeating it; a file's repeat has nobody to tell and is simply written once on the next save. Refusing only out-of-scope problems differently in the dialog was weighed: the repeated root is the only out-of-scope refusal a file can reach (the rest are already settled when the file is read), so fixing it where it enters is smaller and keeps `Settings.Validate` whole.

## Risks

- **A typed `""` inside quotes now means a quote:** a line such as `"a""b"` read as `ab` and now reads as `a"b`. Nobody would type that meaning `ab`.
