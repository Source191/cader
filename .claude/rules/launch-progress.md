---
paths:
  - "src/Source191.Cader.Tui/ConsoleScreen.cs"
  - "src/Source191.Cader.Tui/LaunchWizardDialog.cs"
  - "**/LaunchProgress*.cs"
  - "**/LaunchStep*.cs"
  - "**/LaunchService*.cs"
  - "**/LaunchParts*.cs"
  - "**/BaseFetches*.cs"
  - "**/BaseUpdater*.cs"
  - "**/StartSessionHandler*.cs"
---

# A launch's progress and prefetch

How a launch says which step it is on, and what is fetched while the wizard is open.

## Steps

- **A launch's progress** is one holder, `Application\Launch\LaunchProgress` (an `IProgress<LaunchStep>` over a `SharedSnapshot<LaunchStep>`, `LaunchStep.None` until reported), built once in `LaunchParts`. `LaunchService` reports each of its `LaunchSteps` as it begins; `StartSessionHandler` reports `None` as it starts and `OpeningTab` last.
- **Showing it:** `ShowStatus` passes every message through `LaunchProgress.Shown`, which answers `StatusMessage.Launching` only for a `Working(StartSession)` whose plan has the step's name, comparing the words too (the `Working` instance stays while its words change). The ticker (`RefreshWhatIsDue`) redraws when `Latest` changes, so a launch never waits on the UI thread.
- **Prefetch:** the wizard's `WizardEffect.Prefetch` (a confirmed repository, a new worktree from origin's default branch, Fetch or Pull, once per repository a wizard opens) makes `LaunchWizardDialog` call `Application\Launch\BaseFetches.Begin`, which `BaseUpdater` joins.
