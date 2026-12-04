---
paths:
  - "src/Source191.Cader.Tui/ConsoleScreen*.cs"
  - "src/Source191.Cader.Tui/Table*.cs"
  - "src/Source191.Cader.Tui/Column*.cs"
  - "src/Source191.Cader.Tui/Heading*.cs"
  - "src/Source191.Cader.Tui/*ScreenDefinition*.cs"
  - "src/Source191.Cader.Tui/ScreenContext*.cs"
  - "src/Source191.Cader.Tui/ITab*.cs"
  - "src/Source191.Cader.Tui/CellPaint.cs"
  - "src/Source191.Cader.Tui/Palette.cs"
  - "src/Source191.Cader.Tui/LogoIcon.cs"
  - "**/ConsoleScreen*.cs"
  - "**/ConsoleState*.cs"
  - "**/ConsoleView*.cs"
  - "**/*ViewState*.cs"
  - "**/SessionsView*.cs"
  - "**/WorktreesView*.cs"
  - "**/ConfigView*.cs"
  - "**/ListSelection*.cs"
  - "**/ListPolicy*.cs"
  - "**/IListViewState*.cs"
  - "**/TableLine*.cs"
  - "**/TableTitle*.cs"
  - "**/TitleCount*.cs"
  - "**/StatusLayout*.cs"
  - "**/StatusTone*.cs"
  - "**/StatusMessage*.cs"
  - "**/SessionLocation*.cs"
  - "**/SessionRow.cs"
  - "**/WorktreeRow*.cs"
  - "**/Placement*.cs"
  - "**/KeyBar*.cs"
  - "**/FolderLabels*.cs"
  - "**/WhereLabel*.cs"
  - "**/HeadingLine*.cs"
---

# The console screen

How the console is laid out, and its status line. **The rest of the console:** `detail-pane.md`, `console-dialogs.md`, `console-refreshing.md`, `worktree-scanning.md`, `config-tab.md`, `worktree-rows.md`, `launch-progress.md`. The rules every view follows (reducers, effects, keys and columns as data in `Wording`) are in `effects-and-views.md`. The change names and versions that dated each part are in `docs\verified-facts\console-screen.md`.

## Layout

- **One application:** `Tui\ConsoleScreen`. At the top, one settings row (`Wording.SettingsRow`, orange labels and white values as `TextPart`s, an available update in amber) to the right of `Tui\LogoIcon` where the terminal draws images; the roots and the worktree root are on the Config tab.
- **The tab strip:** a `Tabs` strip with the fixed titles Sessions, Worktrees and Config (a changed title is re-measured only by a two-pass layout or `BorderView.TabLength`: `terminal-gui-drawing.md`). The active title is bold cyan and every frame grey (`Palette.TabFrame`), because frames coloured per tab broke at the joins the tabs share.
- **On the title row:** the counts after the titles (`Wording.SessionCounts`, `WorktreeCounts`, `ConfigCounts`; the STATE words they share with the STATE column are `Wording.StateWord`) as `Wording.CountsLine` joins them, a dim ↻ after while the shown tab is `Loading`, and the table's title right-aligned (a filter being typed before it, a scan's count after, cut at its end, and left out with under two cells left).
- **The body:** one `TableBody<TState, TRow>` per view, its header a closed grey box with white names, and at the bottom the two-row key bar (`Wording.SessionsBar`, `WorktreesBar`, `ConfigBar`: placed `KeyBarItem`s drawn as clickable label pairs with tooltips), fitted by `KeyBar.FittedTo`, which drops a row's last items but `? Help` and `q Quit`.
- **State:** `ConsoleState` holds every tab's state and the active tab. `ConsoleComposition` hands the console one `ScreenContext` (tab title, settings row, whether a release is known, the next announcement, the clipboard, the diagnostic log).
- **Table titles:** a `TableTitle` fact (`ListSelection.Title(noun, labelOf)`) that `Wording.Describe` words. The worktrees title counts branch and origin rows apart as branches (`TableTitle.Apart`: `10 worktrees, 3 branches`) and names the selected row by `WorktreeRow.Name`.

## Grouping and cells

- **Rows are grouped by repository:** each view state's `Lines` (`IListViewState.Lines`) is `TableLines.Grouped` over the visible rows, a `TableLine<TRow>.Heading` (carrying its group's first row) before each run of one group key; Config's are `TableLines.Ungrouped`.
- **A heading is never a row:** `ListSelection`'s selection, filter, title and counts never see one, and a filter that empties a group leaves no heading.
- **Sessions' order:** by repository name ignoring case, then the main checkout's key, then the folder groups (`Outside`, then `FolderGone` of the same path) by path, each group in `Sessions.OrderedByAttention` order (stable).
- **Worktrees' order:** `RepositoryName` ignoring case, then `Repository.Key`, `Placement`, `FolderName`.
- **Heading words:** `IScreenDefinition.Heading(first)`: Sessions the repository's name, the folder's label, or `Wording.FolderGone` and the label; Worktrees `RepositoryName`; Config is never asked.
- **Drawing headings:** `TableSource` leaves a heading's cells empty (so it never widens a column) and indents a row's first cell by two when any line is a heading; `ColumnSizing` draws each heading from `DrawComplete` (`HeadingLine`: bold orange `Palette.HeadingText`, elided in the middle, then a `Palette.Rule` rule), because a rule drawn in cells breaks between columns.
- **The cursor** sits on the selected row's line, and a heading has no tooltip.
- **NAME** is the session's name cut at its end (`TextFit.CutEnd`). **WORKTREE** is the folder's part after its repository (`Domain\WhereLabel.PlaceOf`: the slug of `<repository>-<slug>`, the path inside the repository, else the whole label, over `Domain\FolderLabel` through `Application\FolderLabels`, roots read per redraw from `CurrentSettings`) or a branch row's branch.
- **Fit:** each is fitted to the width the screen hands its elastic column; the repository is the heading's and a worktree's branch the pane's. Which column is elastic (NAME, WORKTREE, VALUE) or right-aligned (AGE, LAST COMMIT) is its own `ColumnFit`, never read from a header's words.

## Status line

- **The console's, not a tab's:** `ConsoleScreen` draws it under the settings row from the shown tab's `ITabBody.Status` and `Running`, with rows only while `State.Message` has words or an action runs (`StatusLayout.Lines` wraps it onto at most three, and the strip, counts and title move down by that many).
- **Mark and colours** come from `Wording.ToneOf` (a `StatusTone` per message and outcome case, each chosen in `StatusTonesShould`), `StatusMark` and `StatusWordsTone`; the mark shares its cell with the spinner and hides while it spins.
- **Dismissing:** the line starts at the settings row's indent; a blue ✕ after the last word (`StatusLayout.Closes`) and a success's ten seconds (`ClearsBySelf`, `SuccessShownFor`) both reduce `MessageDismissed`, which clears it only while it is still that same `StatusMessage` instance.
- **Announcements** are the messages no reducer raises: `Application\Announcements` holds the latest, `StatusMessage.NewerReleaseFound` from the update check or `UpdatedTo` from the start, and `FrameChanged` takes it once (`ScreenContext.TakeAnnouncement`) and hands it to the shown tab's `ITabBody.ShowMessage` before drawing, so it shows on the next redraw.
- **Clearing:** the detail pane closes the tab, and the reducers clear a message when the selection moves or the filter changes. No tab has a standing message: a Config row's description (`Wording.ConfigDescription`) is only its hover tooltip (`IScreenDefinition.RowTip`), and Sessions' row tip (`Wording.SessionRowTip`) is that its folder has gone, then its whole description.
