# Proposal

## Why

The release mutation runs for 0.24.0 (run 46610514806) and 0.24.1 (run 46993590875) failed under the strict release rule (issue #433): sixteen mutants survived or had no covering test in the checked-age wording, the command line, the launch drafts, the wizard's drafts and `DraftId`. Every release run that reaches this code fails until they are killed, so a red run says nothing new.

## Benefit

- **Maintainers:** the release mutation run goes green again, so a red one means a real gap in a new change.
- **Behaviour:** rules the code already has are held by facts: a check a minute old says how old it is, `here --help` says what a description is for, a refused draft id says why, an unreadable drafts folder offers none and is logged, F6 with one draft keeps what was typed, discarding a middle draft shows the next, and a fixed folder fills in a worktree draft on its current branch.
- **Simpler code:** five mutants no fact can reach are equivalent, so the conditions behind them go: the wizard clears the filter and selects the draft's row without a fallback, `Next` asks only whether there are drafts, and `start-draft` reads its required argument as required.

## What Changes

- **Facts:** `WordingShould` (one minute, `Wording.Checked`), `CommandLineShould` (`--description` help, `CommandLine` line 51), `DraftIdShould` (the refusal's message, line 17), `LaunchDraftsShould` (a read the folder refuses, `LaunchDrafts` lines 54 and 56, with `InMemoryState.FailNextDraftRead`), `WizardViewShould` (F6 with one draft, `OffersAnotherDraft`; the middle draft discarded, `WizardDrafts.Without`; a fixed folder's worktree draft, `WizardState` line 103; an empty description on opening, line 113) and a new `WizardDraftsShould` (`Next` with none).
- **`WizardDrafts.Next`:** steps on whenever there is a draft; with one, `(0 + 1) % 1` is the same draft, so `Count > 1` and `Count >= 1` could not be told apart.
- **`WizardState.FilledFrom`:** clears the filter for every origin (a fixed folder's filter is always empty) and selects the draft's row on its own (an offered draft's folder is always a row; a fixed folder has no rows and no selection).
- **`CommandLine.StartDraft`:** `GetRequiredValue`, since the one-argument `draft-id` always has a value and the `?? string.Empty` never ran.

Each new fact is shown to fail with its mutant applied by hand, then reverted.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

None. No requirement changes; the change declares `skip_specs: true`.

## Impact

- **Implement with:** Claude Opus 5.5 (`claude-opus-5-5`) at low effort: facts and small rewrites for mutants already located.
- **Code:** `WizardDrafts`, `WizardState`, `CommandLine` (Core).
- **Tests:** the facts above, and `InMemoryState` (TestDoubles).
- **Version and changelog:** 0.24.3-preview.1 and an Internal line.
