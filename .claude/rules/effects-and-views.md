---
paths:
  - "src/Source191.Cader.Core/Application/Views/**"
  - "src/Source191.Cader.Core/Application/Effects/**"
  - "src/Source191.Cader.Core/Application/Actions/**"
  - "test/Source191.Cader.Core.Tests/Application/Views/**"
  - "test/Source191.Cader.Core.Tests/Application/Effects/**"
  - "test/Source191.Cader.Core.Tests/Application/Actions/**"
  - "**/KeyHelp*.cs"
  - "**/*Handler*.cs"
  - "**/*Outcome*.cs"
  - "**/RunningEffects*.cs"
  - "**/ScreenLoop*.cs"
  - "src/Source191.Cader.Tui/DialogEffects*.cs"
  - "src/Source191.Cader.Tui/EffectRoute*.cs"
  - "src/Source191.Cader.Tui/IEffectContext*.cs"
  - "src/Source191.Cader.Tui/TableBody*.cs"
---

# Reducers, effects and keys

How a view, a key and an effect fit together. Read this before planning a new key, effect, view or dialog. Their words are in `wording.md`, the screen's layout in `console-screen.md`.

## Reducers and views

- **Reducers** (`Application\Views\*View.cs`) are pure functions of state and input, composed over one `ListSelection<TRow>`. Everything a key does is a tested effect; the `Tui` layer only renders and runs effects.
- **A view is an `IScreenDefinition`:** columns (each its help from `Wording`, its cell and its fit), colours, tab title, counts, key bar and reducer. A new view adds a reducer, a definition and a tab.
- **Dialogs with rules are reducers too,** bound to their controls (the wizard and the settings dialogs: `console-dialogs.md`).
- **`ReducersShould`** holds that every `*View` is a static class with only `static readonly` fields; the `IFolders` and `Func<string, bool>` that `WizardState` and `SettingsState` carry are the allowed exception.

## Routing effects

- A `TableBody` routes each effect by its marker:
  - **`ISwitchesTab`** to `ConsoleView.Apply`.
  - **`IConsultsSessions`** (Enter on a worktree) to `ConsoleView.OpenSession`, which answers from the Sessions rows with the same `RowDecision` as Sessions' own Enter.
  - **`ILeavesScreen`** (`Quit`; `AttachToSession` keeps the marker but only `cader here` raises it) back to `ScreenLoop`, which runs the console once, never hands its terminal to a child and throws `UnreachableException` for any exit but quit.
  - **`IDialogEffect`** to `Tui\DialogEffects`.
  - **`IRefreshesTab`** (F5) to `ITabHost.RefreshShown`, which starts the shown tab's refresh unless one is running.
  - **Everything else** to its handler through `Application\Effects\EffectDispatcher`.
- **`EffectRoutingShould`** fails for a marked effect nothing routes.
- **One running copy of an action:** `Application\RunningEffects`, one per console through `ScreenContext`, refuses an effect equal (by record) to one still running in any tab: `TableBody.RunInBackground` calls `TryBegin` for a `Working(effect)` and shows `StatusMessage.StillRunning` on a refusal; `End` runs as the settle begins, on the UI thread, so a follow-up it dispatches is never refused.
- **Quitting mid-action:** q (and the `Quit` that `UpdateTabOpened` raises) while any tab is `Running` asks through `Confirm.Ask` with `DialogName.Quit` (Quit, or Keep open with Esc), since quitting ends every pool thread; with nothing running it quits at once. Enter opens no second tab because `OpenTabHandler` reads the registry whatever the row says.

## A new key

- **Four pieces and no screen change:**
  1. The effect record, with a marker when it leaves the screen or needs a dialog.
  2. The reducer case and its test.
  3. A handler: an `Application\Effects\IEffectHandler<TEffect>` in `Application\Actions`, one class per effect, returning an outcome record declared in its own file, with a `...HandlerShould` test asserting that record.
  4. Its line in `Application\Effects\Composition.Handlers`.
- **Its words:** its text in `Wording` with a fact; the words for its outcome in `WordingOfOutcomes` with a fact; its tone in `Wording.ToneOf` with a line in `StatusTonesShould`; a dialog flow in `DialogEffects`.
- **What fails when a piece is missing:** `EffectDispatcherShould`, `DialogEffectsShould` and `ScreenLoopShould`; `HandlersShould` fails for a handler with no `<Name>Should` class.
- **Keys and columns are data in `Wording`:** a `KeyHelp` list per view (`SessionsKeys`, `WorktreesKeys`, `ConfigKeys`; `KeyHelp.HelpOnly` for a key only the help lists, such as the tab and scroll keys in `TabKeyHelp`, whose F5 is on the bar) and a `ColumnHelp` list (`SessionsColumns`, `WorktreesColumns`, `ConfigColumns`, which also name the columns).
- **The help and every tooltip** are generated from those lists, so a new key or column is one line there. `KeyHelpParityShould` presses every listed key on a loaded table and fails for one nothing answers; the tab keys answer through `TabKeys` and `<` and `>` through `ScrollKeys`.
- **Tab and scroll keys:** Left and Right (`TabKeys.TryFor`) step between tabs as `NextTab` and `PreviousTab`; `SelectTab` is only Esc and a click on a title. `<` and `>` (`ScrollKeys.TryFor`) scroll a table's columns (`ColumnSizing.Scroll`; why not Shift+arrows: `docs\verified-facts\console-screen.md`).
- **Folders to other tools:** a row's folder goes out through `c` (copy, `IClipboard` over Terminal.Gui's clipboard, `Tui\ScreenClipboard`), `f` (editor, `IEditorLocator` finding a preset's real executable as a `ProgramLocation`) and `s` (solution, `IDesktop` opening a file with its associated application), each an effect with a handler.

## Open hierarchies the reflection facts rely on

- `StatusMessage`, `Outcome`, `LaunchProblem`, `WizardProblem` and `WizardInput` grow a case per feature and keep a delegating or fallback arm in their switches, which the reflection facts rely on to spot a missing case: do not "fix" it to a throwing discard.
