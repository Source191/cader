# Design

## Context

`drop-opening-prompt` (0.25.0) reports an untrusted start only as `StartSessionOutcome.NotTrusted` on the status line, naming `LaunchPlan.Directory`, which for a new worktree is the worktree Cader made. Claude Code's trust is per repository and linked worktrees inherit it (`claude-code.md`), so the repository is the folder to trust. `DialogEffects` already asks a follow-up question when a background action's outcome needs one (`AskAboutBranch` after a removal).

## Goals / Non-Goals

**Goals:**
- An untrusted start that cannot be missed, naming the folder to trust by its full path and how to come back.
- Releasable on its own from main, small enough for a patch.

**Non-Goals:**
- Knowing trust before the start, or re-reading it (`show-untrusted-repositories`, `trust-from-the-wizard`).

## Decisions

- **The dialog follows the outcome:** `DialogEffects.StartSession` dispatches `StartSession` with a UI-thread continuation; a `NotTrusted` outcome shows the dialog through `Confirm.Ask` (`DialogName.UntrustedStart`), as `AskAboutBranch` does, but only while `context.InFront`, since the start takes seconds and the person may have moved on. Either way the status line keeps the red line.
- **The outcome names the repository:** `NotTrusted(string Name, FolderPath Repository)` from `LaunchPlan.Repository.Path`; a fixed folder's wizard (`WizardOrigin.In`) passes that folder, which is what Claude Code is asked to trust then.
- **Two buttons:** Open a tab there (the default) and Close (Esc). Copying the path was considered and left out: the tab goes to the folder, so the path is shown for reference only.
- **A handler for the tab:** `OpenTrustTab(FolderPath)` is an ordinary dispatched effect with `OpenTrustTabHandler`, like `OpenShellTab`, so a refused tab is reported by the dispatcher and the outcome says how to come back. `TabScripts.Trust` is the script `trust-from-the-wizard` wrote: green, a cyan message and plain `claude`, the folder name quoted.

## Risks / Trade-offs

- [The dialog opens over another tab's work] → only while Cader's screen is in front and no other dialog is; otherwise the status line alone, as in 0.25.0.
- [`trust-from-the-wizard` brings its own trust tab] → it is rebased onto this and uses `TabScripts.Trust` from here; its F7 can dispatch `OpenTrustTab` rather than keep a second opener.
