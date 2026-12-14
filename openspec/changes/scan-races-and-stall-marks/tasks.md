# Tasks

**Implement with:** Opus at medium effort; git's words are matched in the adapter beside the existing ones, and the marking is plumbing a convention test holds.

## 1. Gone, in the git adapter

- [ ] 1.1 `GitCliShould` (real git, temporary repository): `CountCommitsOnNoRemoteAsync` for a branch that does not exist throws `GitException` with `Gone` true; `CountChangedFilesAsync` in a folder deleted after the repository was made throws with `Gone` true; a failure for another reason (an unreadable index made by writing junk to `.git\index`) has `Gone` false.
- [ ] 1.2 Record the git 2.56.1 wording as a dated bullet in `.claude\rules\windows-processes.md` beside its other git facts, add it to `locale.md`'s list of `GitCli`'s English matches, and put the evidence in `docs\verified-facts`.

## 2. The scan treats gone as gone

- [ ] 2.1 `OncePerFolderShould`: an exception the expected predicate accepts answers the fallback and records nothing; a later unexpected failure in the same folder is still recorded.
- [ ] 2.2 `WorktreeInventoryShould`: a worktree whose counts throw `Gone` gives a row with `FolderExists` false and no failed event; a free branch whose count throws `Gone` has no row and no failed event; a non-gone `GitException` is recorded once as today.

## 3. Every UI-thread callback marked

- [ ] 3.1 Spike (no shipped code): read Terminal.Gui 2.6.0's API for the focused view from an `IApplication` with ilspycmd, and record it as a dated bullet in `terminal-gui.md` with its evidence; if there is none, stop and propose dropping decision 4.
- [ ] 3.2 `UiWorkShould` (Tui tests with the fake application): `Invoke` and `Every` run their action inside `Heartbeat.Mark` with the given code name (a slow fake action shows in the stall line as that name).
- [ ] 3.3 Move `ConsoleScreen.Every` and `ClearLater`, `TableBody.TriggerLoad`'s callbacks, `DetailReader`'s rest timeout, `LaunchWizardDialog`'s and `SettingsDialog`'s callbacks onto the helper; `SourceConventionsShould.MarkEveryUiCallback` fails for a direct `app.Invoke(` or `AddTimeout(` in the Tui project outside the helper and the heartbeat's own timer.
- [ ] 3.4 `HeartbeatShould` / the existing stall facts: a ticker that runs 1,700 ms in a 1,800 ms late beat names the ticker; the allocation budget for the ticker still passes.

## 4. The focused view

- [ ] 4.1 `TerminalGuiBridgeShould`: a warning records the focused view's code name from the given function, and "none" when it answers null; a function that throws still records the warning without a focus; no message words, as today.
- [ ] 4.2 `DiagnosticLineShould`: "terminal.gui Warning from View.InvokeCommands, focus TableView" and the no-focus wording; composition wires the function over the application from 3.1.
- [ ] 4.3 Update `.claude\rules\diagnostics.md` (marked work, the warning's focus).

## 5. Release

- [ ] 5.1 Raise `Version` to the next free 0.27.0 preview and add the `CHANGELOG.md` line ending with the pull request's number; `dotnet build -c Debug`, `dotnet test -c Debug --no-build` and `dotnet format --verify-no-changes` pass.

## Workflow follow-up

- Owner check: the next freeze or Terminal.Gui warning in the log names its work or its view; deleting a session's worktree while the Worktrees tab rescans leaves no failed line.
- Archive the change in the pull request that completes it.
