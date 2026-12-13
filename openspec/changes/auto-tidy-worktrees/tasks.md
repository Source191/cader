# Tasks

**Implement with:** Opus at high effort; it is the first action Cader takes on the user's work without asking, so every rule needs a test that it refuses, and the judgement is re-read from git and the disc as it acts.

## 1. The judgement (domain)

- [ ] 1.1 `MergeEvidenceShould`: a merged pull request with a recorded head and no commits after it is `InsideMergedHead`; a merged one with commits after, an open or closed one, or none is not; add `Domain\MergeEvidence`.
- [ ] 1.2 `TidyDecisionShould` for branch rows: a Cader-created, merged branch with nothing at risk, last changed 25 hours ago, is `DeleteBranch`; each of not created here, not merged, commits at risk, an origin row and changed 23 hours ago is `Keep` with its reason; add `TidyFacts`, `TidyDecision`, `TidyReason` and `TidyRules.FinishedFor`.
- [ ] 1.3 `TidyDecisionShould` for worktree rows: the finished worktree is `RemoveWorktree`; commits on no remote inside the merged head still qualify; changes, a commit after the merge, a lock, a running, stopped or interactive session, an ignored `.env`, not created here and changed recently each keep with their reason; ignored files only under bin, obj, .vs or TestResults (any case, any depth) qualify; add `TidyRules.BuildOutput`.
- [ ] 1.4 `TidyDecisionShould` for leftovers: an empty, orphan or broken folder with no files is `DeleteFolder` (Prune only for broken); one file keeps; elsewhere rows always keep.
- [ ] 1.5 `TidyDecisionShould`: the last change is the later of the pull request's finish and the last commit; neither known keeps as `NotKnownYet`.

## 2. The setting

- [ ] 2.1 `SettingsFileShould`: `tidyUpAutomatically` of `true` reads on, a file without it reads off, and `ToConfig` names it either way; add it to `UserConfig` (and its `Equals`), `Settings` (`TidyUpWhenUnset = false`, `WithTidyUpToggled`), `SettingsText` and `SettingsFile`.
- [ ] 2.2 `SettingsResetShould`: resetting it asks when on and leaves it off; add `ResetTarget.TidyUp` and its `WordingOfReset` name and value.
- [ ] 2.3 `JsonFileStoreShould`: `tidyUpAutomatically` round-trips through `config.json`, and `"yes"` reads as a corrupt file.

## 3. Remembering created branches

- [ ] 3.1 `JsonFileStoreShould` and `InMemoryStateShould`: a remembered `CreatedBranch` reads back, and forgetting it by repository and branch removes only it; add the three members to `ICreatedWorktrees`, `JsonFileStore` and `InMemoryState`.
- [ ] 3.2 `WorktreeRemoverShould`: a removal whose branch is kept (`BranchKept`, `RemovedBranchNotDeleted`) remembers the branch; one that deletes it, or a detached head, remembers nothing.
- [ ] 3.3 `DeleteBranchHandlerShould`: deleting a branch forgets its record.
- [ ] 3.4 `CreatedHereShould`: a branch row is created here when a `CreatedBranch` or a `CreatedWorktree` names its repository and branch, and not when only another repository's record does; add `Application\CreatedHere`.

## 4. Candidates after a scan

- [ ] 4.1 `ConsoleLoadsShould`: with the setting off the loaded input's plan is `None` and the created records are not read; with it on, the plan holds exactly the rows the scan's facts let through (a hand-made branch, a row with a stopped session and one merged an hour ago are left out); add `TidyPlan` to `WorktreeRowsLoaded`.
- [ ] 4.2 `TidyMemoryShould`: a row kept at act time is left out of the plan until `RefreshTimes.TidyKeptAgain` has passed on a `FakeTimeProvider`, then offered again.

## 5. The tidy-up effect

- [ ] 5.1 `TidyUpHandlerShould` (real git where the in-memory fakes cannot say, in the full suite): a qualifying branch is deleted and forgotten; a finished worktree is removed with its squash-merged branch; an empty leftover is deleted and a broken one pruned; a file written into a leftover, a session started, or an ignored `.env` after the scan each keep the row; the outcome counts worktrees, branches, folders and failures; add `TidyUp`, `TidyUpOutcome` and register the handler in `Composition.Handlers`.
- [ ] 5.2 `TidyUpHandlerShould`: a git failure on one row is logged as `Failed(FailureSite.TidyUp, ...)` with no path or branch in the event, and the others still go.
- [ ] 5.3 `RunningEffectsShould` and `EffectRoutingShould`: every `TidyUp` is equal, a second is refused while one runs, and a refusal of an `IQuietWhenRefused` effect shows no status message; add the marker.
- [ ] 5.4 `WordingOfOutcomesShould` and `StatusTonesShould`: the outcome's sentence leaves out a count of none, as a success; nothing removed is `StatusMessage.None`.

## 6. The Worktrees view and the Config row

- [ ] 6.1 `WorktreesViewShould`: a loaded input with a `Due` plan returns `TidyUp` with those rows, and one with `None` returns no effect.
- [ ] 6.2 `ConfigRowsShould`: a Tidy up automatically row after Worktrees refresh reads on or off; add `ConfigRow.TidyUpAutomatically` and its `SettingsScope` arm.
- [ ] 6.3 `WordingOfConfigShould`: its label, value and tooltip as the config-tab delta says.
- [ ] 6.4 `ToggleTidyUpHandlerShould`: Enter's effect turns it the other way, saves and answers `ToggleTidyUpOutcome`, whose sentence and Success tone have their facts; register it.
- [ ] 6.5 `ConfigViewShould`: Enter on the row raises `ToggleTidyUp` and `r` asks to reset it.

## 7. Wiring, docs and release

- [ ] 7.1 Wire `TidyMemory`, `CreatedHere` and `TidyUpHandler` in `ConsoleComposition` (composition, untested); run the console against a temporary root with made-up Northwind repositories and see a qualifying branch go after one scan.
- [ ] 7.2 User guide: the Config tab's new row, and a Tidying up section under Worktrees listing what qualifies and what never does; the `removing-worktrees.md` rule gains a bullet on the tidy-up's door through `WorktreeRemover`; `config-tab.md`'s toggled rows name it. `Assert-ClaudeContextBudget.ps1` passes.
- [ ] 7.3 `Version` to the next free 0.27.0 preview and a `CHANGELOG.md` line ending with the pull request's number.
- [ ] 7.4 `dotnet build -c Debug`, the full test suite, `dotnet format --verify-no-changes` and `openspec validate auto-tidy-worktrees` pass (strict warns only about the two Config requirements that were already too long).
- [ ] 7.5 Owner checks, in the pull request: with the setting on, a squash-merged Cader worktree older than a day goes with its branch; one with `.env` stays; the status line counts what went.

## Workflow follow-up

- Archive the change in the pull request that completes it.
