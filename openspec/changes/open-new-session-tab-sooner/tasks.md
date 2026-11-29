# Tasks

**Implement with:** Opus 5.5 at high effort: it changes how tab registrations are owned, which the security rules lean on (a process is ended only as a `ConfirmedProcess`, and stop, rename and delete close a session's tabs through its registrations), so the new owner kind and its hand-over to the session id must be reasoned about for every path that finds a session's tabs.

Each task is red, green, refactor, with a commit per step. Tab facts use `InMemoryState`, `FakeProcessRegistry` and `FakeWindowsTerminal`.

## 1. Domain

- [x] 1.1 `TabRegistrationsShould.FindABackgroundSessionsTabByItsJobId` and `FindNoInteractiveSessionsTabByAJobId`: `TabOwner.ForJob`, `TabRegistrations.For(Session)`; `JsonFileStoreShould.RoundTripAJobOwnedTab` (the owner written as `job:<job id>`); fix every switch the closed hierarchy now fails (`ClosedHierarchiesShould`). Commit. Done: `For(SessionId)` gave way to `For(Session)` and `SessionTabs.CloseAsync` takes the `Session.Background`; `FindNoInteractiveSessionsTabByAJobId` passed on arrival beside the failing fact.
- [x] 1.2 `TabRegistrationsShould.HandAClaimedJobsTabToItsSession` (same id, colour and claim) and `KeepAPendingJobsTabUntilItIsClaimed`. Commit. Done as `TabRegistrations.HandedOver`; the pending fact passed on arrival beside the failing one.

## 2. Launch

- [x] 2.1 `LaunchServiceShould.AnswerStartedWithoutListing` (the scripted CLI sees no `agents` call after `--bg`) and `LaunchStepsShould.HaveNoFindingStep`. The `ClaudeCliException` and `ProcessTimedOutException` catch around the listing that `report-what-removals-and-launches-did` added goes with the listing, and so do its two `LaunchServiceShould` facts; its recent-repository guard and `CarryOnWhenTheRecentRepositoryCannotBeRecorded` stay. Commit. Done: one `LaunchOutcome.Started(JobId, BaseUpdate, LaunchSteps)`, `LaunchStage.FindingSession` gone (four, three or two steps); its red commit came before 2.3's and one green commit made both pass, since the handler could not compile against the new outcome otherwise.
- [x] 2.2 Whether `claude attach <job id>` run straight after `claude --bg` answers attaches before the supervisor lists the job: the hand-off check (task 4.1) runs `cader here`, which attaches that way once 2.1 is in; record the answer with the date and CLI version in `.claude\rules\claude-code.md`. The agent starts no session of its own. If attach refuses, add a short retry to `TabScripts.Attach` with `TabScriptsShould.RetryAnAttachTheSupervisorRefusesAtFirst`. Commit. Done: the hand-off check attached straight after `--bg` answered (29 November 2026, CLI 2.1.332), recorded in the rule and `docs\verified-facts\claude-code.md`; no retry added.
- [x] 2.3 `StartSessionHandlerShould.OpenTheTabFromTheJobId` (a job-owned pending registration, `claude attach <job id>` in the script) and `OpenTheTabWhenTheJobIsNotListedYet`; `OpenTabHandlerShould` keeps its listed-row facts. Wording for the removed "press Enter once it appears" outcome goes with its fact. Commit. Done as `OpenTabHandler.OpenStartedAsync` and `TabScripts.Attach(JobId, ListedName, FolderPath, TabRegistration)`; `TakeAColourNoLiveTabUses` and `OpenTabHandlerShould.SwitchToATabTheWizardOpenedForTheJob` were pinned down after.

## 3. Finding and handing over

- [x] 3.1 `SessionRowEnricherShould.ShowAJobOwnedTabsColour` and `HandAJobOwnedTabToItsSessionOnceListed`. Commit. Done: a claimed one is handed over, a pending one keeps its job and still shows its colour.
- [x] 3.2 `SessionTabsShould.CloseAJobOwnedTab` (stop, rename and delete all close through it) and `StopSessionHandlerShould.CloseTheTabOfASessionStartedMomentsAgo`; run the hand-over and a close in both orders. Commit. Pinned down: they passed on arrival once 1.1 closed tabs through `For(Session)`; the orders are `CloseAJobOwnedTabHandedToItsSessionFirst` and `LeaveOnlyAStaleTabWhenTheHandOverLandsAfterTheClose`.
- [x] 3.3 `.claude\rules\security.md`, Processes and identities: who may own a registration and that the owner never confirms a shell. Commit.

## 4. Checks and release

- [ ] 4.1 The hand-off check (`dotnet build src\Source191.Cader -c Release`, then `dotnet run -- check` from `tools\HeadlessTerminal`, exit 0) by the agent, then the manual checks in `CONTRIBUTING.md` for tabs and attach in a real Windows Terminal by the owner (the implementation plan, checkpoint D): start from the wizard, see the tab open before the row is listed, then Enter, x and d on the new row. Record the results in the pull request. Commit nothing for this task unless a fact was added. The hand-off check passed (exit 0, 26 s); the manual checks are left (owner, checkpoint D).
- [x] 4.2 Raise `Version` in `src\Source191.Cader\Source191.Cader.csproj` one preview step above the previous step of the implementation plan and add a CHANGELOG `Unreleased` entry under Changed (a new session's tab opens about three seconds sooner, and opens even before the session is listed). Verify `.github\scripts\Assert-VersionBumped.ps1`, `dotnet build -c Debug`, `dotnet test -c Debug --no-build`, `dotnet format --verify-no-changes` and `openspec validate open-new-session-tab-sooner`. Commit.

## Workflow follow-up

- Archive the change in the pull request that completes it.
- This is the stack's last step, so the same pull request deletes `openspec\implementation-plan.md`, in a commit of its own.
