# Design

## Decisions

- **`HangingWrap.Lines`** wraps each dialog's text: to 104 columns in `Confirm` (the dialog stays at most 110 wide), 66 in `NameDialog` (72 wide) and 88 in `TypedConfirmationDialog` (94 wide), the widths `Dim.Fill(1)` leaves the label. The rename prompt keeps at least two rows and the warning three, so short ones look as before, and the rows under them move down.
- **The default is set after every button is added,** as `AddButton` clears and sets it (`terminal-gui-dialogs.md`). Enter now presses the first button, the action, as the dialog's comment and `Confirm.Ask` always said; this is a behaviour change worth a look in the owner's checks.
- **`StatusLayout.Rows`** splits at line breaks first, then lays out each line's words as before.
- **`TableScroll` follows the cursor row too:** the row offset is kept only while the selected key, the filter and the cursor's row are all unchanged, so a refresh, or a view scrolled with the wheel, still stays where it was. The review was unsure whether keeping the offset was intended; following the selection is what a row that moved needs.

## Risks

- Enter on a question now does what the question asks; a person used to Enter cancelling would delete. The questions that matter most (force remove, force delete) keep the typed confirmation.
