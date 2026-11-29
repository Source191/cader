# Tasks

**Implement with:** Opus 5.5 at medium effort: a short UI-thread delay through Terminal.Gui's timers in `DetailReader`, a one-read-at-a-time rule in `DetailRequests`, and independent reads started together in `DetailLoader`, all inside the existing request-numbering that drops stale answers; contained, but the timer must respect the tab-shown and dispose rules.

Each task is red, green, refactor, with a commit per step.

## 1. Facts together

- [x] 1.1 `DetailLoaderShould.ReadAWorktreesIndependentFactsTogether` (a runner holding each read: all start before any is released) and `KeepAFailedFactUnavailableOnItsOwn`. Commit. (The origin record is held through `InMemoryState.HoldNextCreatedWorktreesRead`, the git reads through the shared `HeldRuns`; `KeepAFailedFactUnavailableOnItsOwn` passed on arrival and was committed as a pin-down.)

## 2. Rest before reading, one read at a time

- [x] 2.1 `DetailRequestsShould` (the pure part: a selection change asks after 150 ms, a newer change replaces it, a refresh or a show asks at once). Commit. (`Moved` answers a `DetailStep.Rest` ticket that `Rested` takes back; the timer's firing is the input, so no `FakeTimeProvider` is needed. Facts: `ReadARowOnceTheSelectionHasRestedOnIt`, `ReadNothingForARestANewerMoveReplaced`, `ReadARefreshAtOnceInPlaceOfTheRest`, `ReadNothingForARestOnceTheTabIsHidden`, `ReadNothingForARestOnceNoRowIsSelected`.)
- [x] 2.2 `DetailRequestsShould.StartTheFirstReadAtOnce`, `HoldARequestWhileAReadRuns`, `StartOnlyTheLatestHeldRequestWhenTheReadEnds` and `StartNothingWhenTheSelectionClearedMeanwhile`: the one-at-a-time rule in `DetailRequests`. Commit. (Also `StartNothingWhenTheReadEndsWithNothingHeld`, `StartNothingWhenTheSelectionMovedOnFromTheHeldRow` and `StartNothingHeldOnceTheTabIsHidden`; `StartTheFirstReadAtOnce` passed on arrival and was committed as a pin-down.)
- [x] 2.3 `DetailReader` applies both: the delay with `app.AddTimeout`, removing a pending timeout when the selection moves again, when the tab is hidden and on `Release`; `Reading` holds a request while a read runs and starts the latest one `DetailRequests` answers when it ends. Commit. (Done; the headless smoke check and holding Down for two seconds on the Worktrees tab with `Get-Process git` sampled are deferred to the owner's timing run.)

## 3. Release

- [x] 3.1 `.claude\rules\console-screen.md`, Detail pane: the 150 ms rest and one read at a time per tab. Raise `Version` in `src\Source191.Cader\Source191.Cader.csproj` one preview step above the previous step of the implementation plan and add a CHANGELOG `Unreleased` entry under Changed (the detail pane fills faster, reads nothing for rows the selection only passes, and holding an arrow key no longer floods git). Verify `.github\scripts\Assert-VersionBumped.ps1`, `dotnet build -c Debug`, `dotnet test -c Debug --no-build`, `dotnet format --verify-no-changes` and `openspec validate detail-pane-reads-less`. Commit.

## Workflow follow-up

- Archive the change in the pull request that completes it.
