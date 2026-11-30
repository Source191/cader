---
paths:
  - "src/Source191.Cader.Tui/ConsoleScreen*.cs"
  - "src/Source191.Cader.Tui/Table*.cs"
  - "src/Source191.Cader.Tui/Column*.cs"
  - "src/Source191.Cader.Tui/Heading*.cs"
  - "src/Source191.Cader.Tui/*ScreenDefinition*.cs"
  - "src/Source191.Cader.Tui/CellPaint.cs"
  - "src/Source191.Cader.Tui/LogoIcon.cs"
  - "src/Source191.Cader.Tui/*ToolTips.cs"
  - "src/Source191.Cader.Tui/DetailPane.cs"
  - "src/Source191.Cader.Tui/Spinners.cs"
  - "src/Source191.Cader.Tui/WaitingIndicator.cs"
  - "src/Source191.Cader.Tui/LayoutAndDrawMarks.cs"
  - "tools/New-IconPixels.ps1"
  - "assets/icon/**"
---

# Terminal.Gui 2.6.0: drawing, tabs and tables

Dated and marked as `terminal-gui.md` says.

## Timers and drawing

- **A pass** (read and observed 29 November 2026, 2.6.0): each iteration takes input, lays out, draws, writes the screen, raises `app.LayoutAndDrawComplete` if anything changed, runs timers. `ConsoleScreen` marks the window's `SubViewLayout` to `SubViewsLaidOut` as layout, and its first `ClearingViewport` or `DrawingSubViews` to `LayoutAndDrawComplete` as drawing, with the write.
- **Timers tick under a dialog** (observed 1 November 2026, and again on 2.6.0, 22 November 2026): `app.AddTimeout` callbacks keep running while a modal dialog runs its own `app.Run`, so the refresh timers and `Heartbeat` tick under a dialog.
- **A dialog inside a callback no longer blocks `Invoke`** (observed 22 November 2026, 2.6.0): callbacks run outside the timers' lock, so another thread's `app.Invoke` returns at once and runs within about 30 ms while the dialog stays open (2.5.0 blocked it until the dialog closed). The ticker still draws a launch's progress: one snapshot read per tick, with no listener (`launch-progress.md`).
- **`SpinnerView.AutoSpin`** is safe to set repeatedly and before the view has an `App`; the default style is Line, and `SpinnerStyle.Dots` renders in the headless capture.

## Tooltips and disposal

- **`View.RemoveAll()`** returns the removed views and the caller owns them, so `ConsoleScreen` disposes what it removes; a tooltip stays registered for a disposed label until `RemoveToolTip(view)`, so the key bar removes each label's first (2 November 2026).
- **Table tooltips:** a table raises no position reports unless `MousePositionTracking` is true and its tooltip is evaluated only on entry, so the header tooltip is shown by hand (`ApplicationToolTip.ShowFor` from `table.MouseEvent` with `ScreenToCell(position, out header)`).
- **Placing them:** a tooltip is drawn at its target's bottom-left, so `TableToolTips` targets a zero-width `Anchor` over the header (or a Config row, `IScreenDefinition.RowTip`) at the pointer's column; it still shifts a wide one left. `ToolTipHost` disposes the content views it replaces (read, 16 November 2026).

## Tabs

- **The strip:** `Tabs` (no `TabView` or `TileView` in 2.5.0) shows each SubView as a tab titled by its `Title`, in three rows (outer border, titles, separator); the selected body starts on the fourth, framed. The selected tab is the focused SubView, so a tab's view has `CanFocus = true`.
- **Its span** is each title's length plus a border cell either side, adjacent tabs sharing one; `BorderView.TabOffset` and `EffectiveTabLength` are public (20 November 2026), so the counts label sits after it on the title row.
- **Clicks:** setting `Value` and clicking a title both raise `ValueChanged`, so the console applies a click under a binding guard. Removing a SubView selects another and raises `ValueChanged`, so `ConsoleScreen` disposes its tabs under that guard.
- **Spinners on a hidden tab** no longer close the shown tab's edge (observed 22 November 2026, 2.6.0), but one turning redraws the window and every tab each frame, so `ConsoleScreen.Show` tells both tabs which is shown (`ITabBody.Shown`) and a hidden tab keeps its spinners still.
- **Arrow keys:** `Tabs` binds arrows and paging to moving between tabs, so `ConsoleScreen` removes those bindings from the strip and both tab views.
- **`Shortcut`** draws its command before its key with Terminal.Gui's key names, so the key bar is label pairs with `MouseEvent` handlers on `MouseFlags.LeftButtonClicked` (30 October 2026).
- **A changed title is not re-measured** (20 November 2026): call `tabs.SetNeedsLayout(); tabs.Layout(); tabs.SetNeedsLayout();`, or set `BorderView.TabLength` (via `(BorderView)tab.Border.View`) to the title's width plus two. Neither changes the shown tab or focus or raises `ValueChanged`.
- **Coloured titles:** cancel the header's `DrawingText` (`BorderView.TitleView`) and draw the parts with `Move`, `SetAttribute` and `AddStr` (observed headless only).
- **Glyphs** `◐ ● ✓ ✗ ■` are one cell each in a title (headless); `↻`, the counts' refresh mark, measures one column (`GetColumns`, read 29 November 2026, 2.6.0). Later tabs move with a changed title; a click selects the tab under the pointer; text on a tab's top edge never shows.

## Tables

- **Cell edges** (read and observed in Windows Terminal, 18 November 2026): with `ShowVerticalCellLines` off and a space separator, `RenderRow` writes a blank at each column's last cell and `TruncateOrPad` cuts a full-width cell by one, so text drawn per cell always breaks between columns; a line across a row is drawn from `DrawComplete` (`ColumnSizing.DrawHeadings`).
- **`ScreenToCell`:** with the header's outer vertical line shown the first column starts at `X` 1, so `ScreenToCell(0, y)` answers null for every row; ask at the right edge for the row. `CalculateMaxCellWidth` measures every rendered cell, so an empty cell never widens its column.
- **Scroll** (read, held by `TableScrollShould`, 19 November 2026): setting `Table` calls `SetSelection(0, 0)` then `Update()`, whose `EnsureCursorIsVisible` scrolls to the top; `SetSelection` never scrolls; `View`'s `Viewport` setter keeps `RowOffset` within the content.
- So `Tui\TableScroll` reads `RowOffset` before a swap, puts it back, calls `EnsureValidScrollOffsets`, and calls `EnsureCursorIsVisible` only when the selected key or filter changed; `ColumnSizing.RestoreOffset` runs after it, because that call also scrolls back to the cursor's first column.

## Images

- **`ImageView`** takes a `Color[,]` and draws it through Sixel or Kitty when `app.Driver.SixelSupport` says so (Windows Terminal draws Sixel); otherwise it colours one cell per pixel, so `LogoIcon` stays hidden. The headless terminal reports no support, so captures never show the icon.
- **The icon's pixels** are `assets\icon\logo-48.rgba` from `tools\New-IconPixels.ps1`, embedded in the Tui assembly; `LogoIcon.Fit` sizes the view from the cell size.
