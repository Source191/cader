# Design

## Context

See proposal.md - Why. `TableBody<TState, TRow>` implements `Tui\IEffectContext` (`App`, `Diagnostics`, `HelpText`, `InFront`, `ShowMessage`, `Reduce`, `Dispatch`, `RunInBackground`) and hands every `IDialogEffect` to `DialogEffects.Show(this, effect)`. `DialogEffects` is built once in `ConsoleComposition` with seventeen dependencies, before `ConsoleScreen.Run` creates the `IApplication`, so nothing that needs the application can be built in the composition root.

## Goals / Non-Goals

**Goals:**
- Every decision a dialog flow makes is reachable from `Source191.Cader.Core.Tests` without Terminal.Gui.
- `Tui` keeps only Terminal.Gui code: the dialogs, the screen and the adapter between them.

**Non-Goals:**
- Changing any dialog's words, buttons, order or threading.
- Reshaping the dialog classes themselves (`Confirm`, `NameDialog`, `LaunchWizardDialog` and the rest keep their signatures).

## Decisions

- **One port method per kind of dialog, not per flow.** `IDialogs` mirrors the dialog classes (`Confirm`, `Name`, `TypedConfirmation`, `Wizard`, `Settings`, `ProblemReport`, `Memory`, `ChooseSolution`, `Help`, `AskBeforeUpdate`, `ShowNotes`), taking the `DialogName`, title and words the flow already builds from `Wording`. A method per flow (`AskToDeleteSession`) would move the wording choice into the adapter, where it would be untested and copied by every front end. The port lives in `Application\Dialogs`, not `Ports`, because its answers (`WizardEffect`, `SettingsEffect`, `ProblemReportEffect`) are application records and `LayeringShould.KeepPortsFreeOfApplication` holds.
- **The wizard's size check stays in `Tui`.** `WizardFit` measures in cells, which a windowed front end would not use. `IDialogs.Wizard` answers a closed `WizardAnswer`: `Chosen(WizardEffect)` or `TooSmall(WizardFit.TooSmall, Columns, Rows)`, and the flow turns `TooSmall` into `StatusMessage.WizardTooSmall`. The three size facts in `DialogEffectsShould` move to `TerminalDialogsShould` over a static `TerminalDialogs.Fit(columns, rows, origin)`. Alternative: keep `FitOrRefuse` in the flow with a screen size on the port; rejected as it puts cells into the port.
- **The adapter is built per console, the flows once.** `ConsoleComposition` builds `DialogFlows` with the application dependencies it has now, and a `TerminalDialogParts` record of what only the wizard and settings dialogs need (clock, catalogue, recent repositories, trust records, folders, current settings, base fetches, editor presets). `ConsoleScreen.Frame` builds `TerminalDialogs(app, diagnostics, parts)` once it has the `IApplication` and gives it to each `TableBody`, which calls `flows.Show(this, dialogs, effect)`. Alternative: put `IDialogs` on `IEffectContext`; rejected because the context is per tab and the dialogs are per console.
- **`IEffectContext` loses `App` and `Diagnostics`.** They exist only for the dialog calls, which now go through `TerminalDialogs`; `HelpText` and `InFront` stay as flows decide on them.
- **The batch rule moves with the routes.** `EffectBatch.Run(effects, IEffectTarget)` switches on `EffectRoutes.Of` and returns `BatchEnd.Stopped` after a leave or a switch, otherwise `BatchEnd.Finished`; `TableBody` redraws on `Finished`, and its `Switch` keeps the redraw it does before handing over. The `default: throw new UnreachableException()` arm stays, as `EffectRoute` is a closed enum.
- **Flow bodies move unchanged.** The continuations passed to `Dispatch` and `RunInBackground` keep running on the UI thread through `TableBody`, so no threading changes; the move is cut and paste plus `dialogs.X(...)` in place of `X.Show(context.App, context.Diagnostics, ...)`.

## Risks / Trade-offs

- **[A flow's call changes words or order in the move]** → `DialogFlowsShould` asserts each question's `DialogName`, title and buttons through `FakeDialogs`, written before the move, so a slip fails a fact.
- **[`TerminalDialogs` is thin and mostly untested]** → each method is one call with no branching; `ConfirmShould` and the existing dialog facts still cover the dialogs, and the owner opens each dialog once before merging (in the pull request's checks).
- **[`SceneHost` drifts from the console's wiring]** → it is updated in the same task as `ConsoleComposition`, as `composition.md` requires.
