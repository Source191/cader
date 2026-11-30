# Proposal

## Why

A session's name is short and becomes its branch, so it cannot say what the session is for. With ten sessions open, the owner sometimes wants a sentence beside one, seen on hover and in the detail pane. Vantage had a description and dropped it on 25 October 2026 because it took a column, a wizard row and a command-line option and was not used; this one is optional, takes none of those, and shows only where the owner asked.

**Implement with:** Opus 5.5 at high effort: a new state file kept through rename, resume and delete, and a wizard with no row to spare.

## What Changes

- **In the new-session wizard,** an optional Description box beside the session name, in both its forms, so the wizard still fits 120 by 30.
- **On the Sessions tab,** a session with a description shows it in its row's tooltip, wrapped, and on a Description line of the detail pane; `/` finds it.
- **`i` adds, changes or removes it** later, on any session Cader can key, background or in its own terminal.
- **Kept by Cader,** one small file per session in its state folder, keyed by the job id (the first eight characters of the session id), so it survives stop, rename, resume and adopting with `b`. Deleting the session with `d` removes it, and one whose session has not been listed for 30 days is removed as Cader starts. It is never sent anywhere, logged or put in a problem report.

## Capabilities

### New Capabilities

- `session-descriptions`: a short text a person gives a session, where it shows, how it is changed and how long it is kept.

### Modified Capabilities

- `session-launch`: the wizard has the box and its keys reach it.
- `session-listing`: the filter matches it.
- `detail-pane`: the session's pane has the line.

## Out of scope

- A column, `cader here`, several lines, and passing it to Claude Code (it is not the prompt).
- Following a session that `/bg` moves to a new session id: Claude Code gives no link between the two.
- Descriptions on worktrees.
- Reading the `descriptions` folder of earlier versions, which stays ignored.
- Multiple Claude accounts beyond naming a session's owner, a later change.

## Impact

- `Domain\SessionDescription`, `SessionDescriptionValidation`; `Ports\ISessionDescriptions`; `JsonFileStore` (`session-descriptions\`), `InMemoryState`; `LaunchRequest`, `LaunchPlan`, `LaunchPlanBuilder`, `LaunchService`; `SessionRow`, `SessionRowEnricher`, `SessionsView`, `SessionsViewState`; `DescribeSessionHandler`, `DeleteSessionHandler`; `WizardState`, `WizardView`, `WizardField`, `WizardControls`, `LaunchWizardDialog`; `DialogEffects`; `Wording`; `install.ps1`'s state list; the composition and `SceneHost`.
- The user guide, README images, `values-and-null.md`, `console-screen.md`, `CHANGELOG.md` and `Version`.
