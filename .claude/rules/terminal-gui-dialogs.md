---
paths:
  - "src/Source191.Cader.Tui/*Dialog*.cs"
  - "src/Source191.Cader.Tui/*Controls*.cs"
  - "src/Source191.Cader.Tui/Confirm.cs"
  - "src/Source191.Cader.Tui/OptionSelectors.cs"
  - "src/Source191.Cader.Tui/TypedAnswer.cs"
  - "src/Source191.Cader.Tui/SolutionChoice.cs"
  - "src/Source191.Cader.Tui/Palette.cs"
---

# Terminal.Gui 2.6.0: focus, dialogs and pickers

Dated and marked as `terminal-gui.md` says.

## Focus, dialogs and labels

- **Focus roles:** a scheme with Focus equal to Normal hides focus everywhere; ListView draws the selected row with Focus when focused and Active otherwise; a TextField needs its own background or is invisible when empty, and a read-only one is drawn with ReadOnly once it loses focus.
- **Selected row of an unfocusable table:** drawn with the scheme's Active role, which Terminal.Gui derives as a lighter shade when unset, so `Palette.SelectedRow` names those colours and sets every role, and a cell that keeps its own colour (the TAB block, `CellPaint.Fill`) uses `Palette.SelectedRow(colour)`.
- **Dialogs:** a Button with IsDefault takes Enter from the dialog; set focus from `Initialized`, not before `Run`. A Dialog of Height 12 has 8 usable rows and the button row overdraws the last; with buttons, six rows of `Height` are chrome, its shadow included (observed on 2.5.0 and 2.6.0, 22 November 2026). A Label that receives text later needs a fixed Height and non-empty initial Text.
- **TextField keys:** Enter raises the field's own `Accepting`, which KeyDown handlers on the field or dialog never see. Ctrl+C copies its selection through `app.Clipboard`, which Windows Terminal passes through when it has no selection of its own.
- **Hotkeys:** a Label reads `_` as its hotkey mark unless `HotKeySpecifier` is set to U+FFFF before `Text`. An `OptionSelector`'s options get none: its `AssignHotKeys` stays null unless set, so a retitled option keeps none (observed and read, 22 November 2026, 2.6.0).
- **Whether a dialog is in front** (observed 30 November 2026, 2.6.0): `app.TopRunnableView` is the view's `GetTopSuperView()` while the main window is on top, and not while a dialog runs.
- **`Initialized` is synchronous** (read, 15 November 2026): `app.Run` raises a dialog's `Initialized` before its first draw, SubViews first, so a binder's `Push` from `Initialized` always runs.
- **A new `ListView` source** clears the selection first, raising `ValueChanged`, then scrolls to the top (read, 22 November 2026, 2.6.0), so the wizard swaps it under its `binding` guard.
- **Invisible characters** (read, 15 November 2026): `TextField` inserts any key with a grapheme but a control rune or a Ctrl or Alt chord, so a space or U+200B is kept and draws blank. Both filters therefore ignore leading blank, control and format characters (`CharacterKinds.WithoutInvisibleStart`).
- **The help** (`Tui\HelpDialog`) is a read-only `TextView` up to nine tenths of the screen, focused so it scrolls. A Dialog reserves its own button area, so the box is `Y = 0` with `Dim.Fill()`.
- **The first focus** goes to the first view that can take it, not to the default button, whose arrows show either way (observed 30 November 2026, 2.6.0: a dialog whose text could not be focused started on its first button). Set it from `Initialized`, as `WhatsNewDialog.Bind` does.
- **A `TextView` that cannot be focused** still draws and scrolls by the wheel and `ScrollTo`; `ViewportSettings |= HasVerticalScrollBar` shows the bar in the box's last column only when there is more (observed 30 November 2026, 2.6.0).
- **A first runnable dialog** (What's new, before the main window) raises `IsModalChanged` with true like any dialog, so `DialogTabTitle` writes its title and the window run after it writes its own (observed 1 November 2026).

## Pickers

- **`OpenDialog` for folders** (`OpenMode.Directory`, `AllowsMultipleSelection`; spike, 30 October 2026) is the roots picker. It derives from `Dialog<IReadOnlyList<string>>`, so `DialogTabTitle.Apply` takes a `Runnable`. It opens at 96 x 28 in 120 x 36 and takes `Palette.Focusable`; its keys are in the evidence.
- **`OpenDialog` for a file** (read, 1 November 2026) is Open folder with's Custom picker. `new AllowedType("Programs", ".exe")` matches the path's ending ignoring case; with any type the list shows folders and matching files, and a typed path of another type is refused in the dialog.
- **Its values:** `MustExist` defaults to false (F5 checks it), but a folder typed in File mode is refused. `Path` set before `Run` opens there; with one file allowed `FilePaths` answers `[Path]` once accepted; `Canceled` is `Result == null`.
- **`OptionSelector.Labels`'** setter disposes and rebuilds every option, so the dialog retitles the existing `CheckBox`es instead, keeping focus.
