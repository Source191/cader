## Context

See proposal.md, Why. `LaunchService.StartedAsync` reports "finding the session", records the repository as recent (a refused write only logged, `report-what-removals-and-launches-did`), then runs `ListSessionsAsync` inside a catch for `ClaudeCliException` and `ProcessTimedOutException` and answers `Listed` (with the `Session.Background`) or `NotListedYet`. `StartSessionHandler` opens a tab only for `Listed`, through `OpenTabHandler.OpenAsync(session)`, which writes a pending `TabRegistration` owned by `TabOwner.ForSession(session.SessionId)` and opens `TabScripts.Attach(session, registration)`: the name, the colour, the folder and `claude attach <job id>`, with `cader claim-tab <registration id>` first. Registrations are found by session id (`TabRegistrations.For(SessionId)`) for the TAB block (`SessionRowEnricher`), Enter (`OpenTabHandler`'s registry re-read, `guard-overlapping-actions`), rename, and the tab closing in stop, rename and delete (`SessionTabs.CloseAsync`). Adopt closes no tab.

`cader here` takes the same `LaunchService` and attaches by job id once it answers `Started`, listed or not, so after this change it attaches straight after `claude --bg` answers.

## Decisions

### 1. A registration owned by the job until the session is known

`TabOwner` gains `ForJob(JobId)`. The wizard's launch writes its pending registration as `ForJob(jobId)` and opens the tab from the plan (name, folder) and the job id; `TabScripts.Attach` takes the job id, name and folder rather than a listed session. `TabRegistrations.For(Session)` answers the registrations owned by the session's id and, for a `Session.Background`, by its job id; an interactive session has no job, so a job-owned registration is never its. Every place that finds a session's tabs (the enricher, Enter, rename, stop, delete) goes through it.

A tab file holds the owner as `job:<job id>`, which no session id can be (a colon is not in the CLI's shape) and which an older Cader reads as a corrupt file and skips.

Why not wait for the session id in parallel: the listing is the 2.7 s the change removes; opening first and re-owning later is the only way to save it. Why the job id is safe as a key: it is the first eight characters of the session id (`claude-code.md`), unique among live jobs, and a stale job-owned registration goes stale with its shell exactly as a session-owned one does (`IsLive`).

Alternative considered: a `TabOwner.ForSession` with an optional session id; rejected because null for meaning is against the house rules and a separate case makes every match say which it handles.

### 2. Handed to the session once claimed and listed

The first refresh whose listing holds a background session with a live, claimed job-owned registration rewrites it as `ForSession(sessionId)` (same id, colour and claim), through `TabRegistrations.HandedOver(sessions)`, so job-owned registrations are short-lived. Until then the enricher shows the colour of a job-owned registration on the row with that job id, so the TAB block does not wait for the hand-over.

A pending registration is not handed over: `cader claim-tab` runs in another process and writes the claimed registration back over the pending one it read, so a hand-over written between that read and write would be lost, or would lose the claim, leaving a pending registration that goes stale after its 60 s grace with the tab still open. A claimed registration is never written again by the tab, so handing it over races only with a key that closes the tab in this console: a close that removes it after the enricher read it may be followed by the hand-over writing it back, but its shell has been ended, so the next refresh finds it stale and removes it.

### 3. The launch stops listing

`LaunchService` answers one `LaunchOutcome.Started(JobId, BaseUpdate, LaunchSteps)` and no longer lists, so the catch around the listing goes with it; the recent-repository guard stays. `LaunchStage.FindingSession` goes, so a launch counts four, three or two steps. The settle of the start's effect starts a refresh of every tab, as after any action, which lists the new row and hands its tab over (a change the watcher saw during the hold is kept too).

### 4. Attaching before the supervisor lists the job

`claude attach <job id>` is run straight after `claude --bg` answers by the new tab and by `cader here`. The hand-off check runs `cader here` in the headless terminal, so it attaches that way; its result is recorded in `claude-code.md`. The agent building the change does not start a session of its own, so the probe named by task 2.2 is the hand-off check; no retry is added to `TabScripts.Attach` unless it, or the owner's manual check in a real Windows Terminal (checkpoint D), shows attach refusing.

### 5. Security review

No process is ended through a registration that is not claimed and confirmed (`TabRegistration.TryConfirmShell` is unchanged), and the owner never takes part in confirming a shell, so a job-owned registration can end only the shell that claimed it, as today. The review checks every caller of `TabRegistrations.For` and every switch over `TabOwner` (the tab file's converter, the enricher's map and `For` itself), which a closed hierarchy in Domain makes the compiler list (`ClosedHierarchiesShould`).

## Risks / Trade-offs

- [Two jobs whose ids share their first eight characters] → impossible for live jobs, which the supervisor names by those eight characters.
- [The hand-over races a key that closes the tab] → handed over only once claimed, so the worst case is a registration of an ended shell, removed as stale on the next refresh; a fact runs the close before and after the hand-over.
- [`claude attach` by job id may refuse a job the supervisor has not listed yet] → the hand-off check attaches that way; the owner's manual check at checkpoint D confirms it in a real Windows Terminal, and a refusal there is a follow-up adding a short retry to the tab's script.
