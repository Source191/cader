# Proposal

## Why

`effects-and-views.md` says the `Tui` layer only renders and runs effects, but two pieces of application logic live there:

- **Dialog flows:** `Tui\DialogEffects` decides, for eighteen dialog effects, what to ask, what to dispatch on each answer, which follow-up question an outcome raises (the branch a removal leaves, an untrusted start) and which status message ends the flow. Those decisions are mixed with Terminal.Gui calls (`Confirm.Ask(context.App, ...)`), so they can only be tested with Terminal.Gui running. Today `DialogEffectsShould` checks only that every dialog effect has a flow and the wizard's size refusal; what happens on a yes or a no, for every flow, is untested.
- **Effect routing:** `Tui\EffectRoutes` and the loop in `TableBody.Applying` decide where each effect a reducer raises goes and that a leave or a tab switch ends the batch. `EffectRoutingShould` already tests `EffectRoutes` from `Application`'s tests by reaching into `Tui`; the batch rule is untested.

The risk today is a flow that dispatches the wrong effect, or shows the wrong message on a refusal, going unnoticed until someone presses the key. And because the decisions sit beside the Terminal.Gui calls, any change of front end (a Terminal.Gui release that breaks its API, a different terminal library, or a front end beside it) would have to re-derive eighteen flows and the routing from code that cannot be tested without Terminal.Gui running.

## Benefit

- **Every flow is tested:** each dialog flow's answers and follow-ups get facts in the fast in-memory suite, against a hand-written fake of the new dialog port, with no Terminal.Gui.
- **Terminal.Gui is replaceable at a known cost:** what a change of library rewrites shrinks to drawing: the dialog classes, the table and the screen. The decisions, and their facts, stay where they are; a new front end implements one dialog port and one route target.
- **Upgrades touch less:** a breaking Terminal.Gui release changes only the dialog classes and the screen, never a flow.

## What Changes

- **Dialog port:** a new `Application\Dialogs\IDialogs`, one method per kind of dialog (confirm, name, typed confirmation, wizard, settings, problem report, memory, choose solution, help, before-update and release notes), answering with the records the dialogs already return. `TypedAnswer` and `SolutionChoice` move from `Tui` to `Application\Dialogs`, and the wizard answers with a new closed `WizardAnswer` so the size refusal, which is measured in cells, stays in `Tui`.
- **Flows in Application:** `Tui\DialogEffects` becomes `Application\Dialogs\DialogFlows`, its flow bodies moved unchanged but asking through `IDialogs`; `IEffectContext` moves to `Application\Effects` without its Terminal.Gui `App` and `DiagnosticLog`.
- **Terminal adapter:** a new `Tui\TerminalDialogs` implements `IDialogs`, each method one call to the existing dialog class, built per console from its `IApplication`.
- **Routing in Application:** `EffectRoute` and `EffectRoutes` move to `Application\Effects`, and a new `EffectBatch` runs a reducer's effects against a route target that `TableBody` implements, holding the rule that a leave or a tab switch ends the batch.
- **No behaviour changes:** every dialog, word, key and status message stays as it is.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

None: `skip_specs: true`, as no requirement changes.

## Out of scope

- **`IScreenDefinition` and `TableBody`'s drawing, sizing, scrolling and refreshing** stay in `Tui`; splitting the screen definition into neutral and terminal parts waits until a replacement front end exists to shape it.
- **Replacing Terminal.Gui or adding a front end** (a Windows UI with an embedded terminal has been weighed): a separate decision and change.
- **Multiple Claude accounts** beyond naming a session's owner, which is a later change.

## Impact

- **Code:** `src\Source191.Cader.Core\Application\Dialogs` and `Application\Effects` (new and moved types), `src\Source191.Cader.Tui` (`TerminalDialogs`, `TableBody`, `ConsoleScreen`; `DialogEffects`, `IEffectContext`, `EffectRoute`, `EffectRoutes`, `TypedAnswer` and `SolutionChoice` removed from it), `src\Source191.Cader\Composition\ConsoleComposition.cs` and `tools\ReadmeScene\SceneHost.cs`.
- **Tests:** `DialogFlowsShould` and `EffectBatchShould` new; `DialogEffectsShould` replaced; `EffectRoutingShould` no longer uses `Tui`; a `FakeDialogs` in `TestDoubles`.
- **Docs:** `.claude\rules\effects-and-views.md`, `console-dialogs.md`, `config-tab.md`, `console-refreshing.md`, `updating.md`, `docs\verified-facts\console-screen.md` and `test\Source191.Cader.Core.Tests\README.md` name the new homes.
- **Release:** changes `src\`, so it raises `Version` to the next preview and adds a `CHANGELOG.md` line.
- **Implement with:** Opus at medium effort: mechanical moves that the convention and new facts catch, with the background continuations moved unchanged rather than rewritten.
