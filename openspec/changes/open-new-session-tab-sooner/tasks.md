# Tasks

**Implement with:** Opus 5.5 at high effort: it changes how tab registrations are owned, which the security rules lean on (a process is ended only as a `ConfirmedProcess`, and stop, rename and delete close a session's tabs through its registrations), so the new owner kind and its hand-over to the session id must be reasoned about for every path that finds a session's tabs.

Each task is red, green, refactor, with a commit per step. Tab facts use `InMemoryState`, `FakeProcessRegistry` and `FakeWindowsTerminal`.

## 1. Domain

- [ ] 1.1 `TabRegistrationsShould.FindABackgroundSessionsTabByItsJobId` and `FindNoInteractiveSessionsTabByAJobId`: `TabOwner.ForJob`, `TabRegistrations.For(Session)`; `JsonFileStoreShould.RoundTripAJobOwnedTab` (the owner written as `job:<job id>`); fix every switch the closed hierarchy now fails (`ClosedHierarchiesShould`). Commit.
- [ ] 1.2 `TabRegistrationsShould.HandAClaimedJobsTabToItsSession` (same id, colour and claim) and `KeepAPendingJobsTabUntilItIsClaimed`. Commit.

## 2. Launch

- [ ] 2.1 `LaunchServiceShould.AnswerStartedWithoutListing` (the scripted CLI sees no `agents` call after `--bg`) and `LaunchStepsShould.HaveNoFindingStep`. The `ClaudeCliException` and `ProcessTimedOutException` catch around the listing that `report-what-removals-and-launches-did` added goes with the listing, and so do its two `LaunchServiceShould` facts; its recent-repository guard and `CarryOnWhenTheRecentRepositoryCannotBeRecorded` stay. Commit.
- [ ] 2.2 Whether `claude attach <job id>` run straight after `claude --bg` answers attaches before the supervisor lists the job: the hand-off check (task 4.1) runs `cader here`, which attaches that way once 2.1 is in; record the answer with the date and CLI version in `.claude\rules\claude-code.md`. The agent starts no session of its own. If attach refuses, add a short retry to `TabScripts.Attach` with `TabScriptsShould.RetryAnAttachTheSupervisorRefusesAtFirst`. Commit.
- [ ] 2.3 `StartSessionHandlerShould.OpenTheTabFromTheJobId` (a job-owned pending registration, `claude attach <job id>` in the script) and `OpenTheTabWhenTheJobIsNotListedYet`; `OpenTabHandlerShould` keeps its listed-row facts. Wording for the removed "press Enter once it appears" outcome goes with its fact. Commit.

## 3. Finding and handing over

- [ ] 3.1 `SessionRowEnricherShould.ShowAJobOwnedTabsColour` and `HandAJobOwnedTabToItsSessionOnceListed`. Commit.
- [ ] 3.2 `SessionTabsShould.CloseAJobOwnedTab` (stop, rename and delete all close through it) and `StopSessionHandlerShould.CloseTheTabOfASessionStartedMomentsAgo`; run the hand-over and a close in both orders. Commit.
- [ ] 3.3 `.claude\rules\security.md`, Processes and identities: who may own a registration and that the owner never confirms a shell. Commit.

## 4. Checks and release

- [ ] 4.1 The hand-off check (`dotnet build src\Source191.Cader -c Release`, then `dotnet run -- check` from `tools\HeadlessTerminal`, exit 0) by the agent, then the manual checks in `CONTRIBUTING.md` for tabs and attach in a real Windows Terminal by the owner (the implementation plan, checkpoint D): start from the wizard, see the tab open before the row is listed, then Enter, x and d on the new row. Record the results in the pull request. Commit nothing for this task unless a fact was added.
- [ ] 4.2 Raise `Version` in `src\Source191.Cader\Source191.Cader.csproj` one preview step above the previous step of the implementation plan and add a CHANGELOG `Unreleased` entry under Changed (a new session's tab opens about three seconds sooner, and opens even before the session is listed). Verify `.github\scripts\Assert-VersionBumped.ps1`, `dotnet build -c Debug`, `dotnet test -c Debug --no-build`, `dotnet format --verify-no-changes` and `openspec validate open-new-session-tab-sooner`. Commit.

## Workflow follow-up

- Archive the change in the pull request that completes it.
- Tick step 15 in `openspec\implementation-plan.md` and add step 16 under Finishing (closing the mutation gaps across the stack, issue #388), which now deletes the plan file instead of this step.
