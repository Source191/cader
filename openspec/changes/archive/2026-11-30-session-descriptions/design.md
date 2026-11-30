# Design

## Context

See proposal.md, Why. A start answers only a job id; the session id arrives with a listing. Rename and `R` remove the job and resume the same session id; `b` keeps the id. The wizard needs 30 rows for one list row, all 30 of Windows Terminal's default (`WizardFit`), and the session pane has six rows.

## Goals / Non-Goals

**Goals:** nothing about a launch, a listing or a delete fails because of a description. **Non-Goals:** syncing between machines.

## Decisions

- **Keyed by `JobId`,** which a launch has at once and any listed session gives through `JobId.TryParse(SessionId)`. Eight hex digits cannot collide among one person's sessions in practice, and Claude Code itself addresses jobs by them.
- **`SessionDescription`** is an `ITextValue`: one line, trimmed, no control characters, at most 200 characters; line breaks typed or pasted become spaces. `Validate` gives the reason as a value.
- **Absence is a case:** `SessionRow.Description` and `LaunchPlan.Description` are a closed `OptionalDescription`, `None` or `Given`. Nothing is pruned while nothing is listed, which a failed listing looks like.
- **One file each, `session-descriptions\<job id>.json`,** text and when it was saved: the pattern of `tabs` and `created`. The folder is not `descriptions`, which a requirement says is neither read nor deleted.
- **Read with each listing** in `SessionRowEnricher` (a folder read of a few small files), never per row. An unreadable file reads as none.
- **Written after the start,** as the recent repository is: a refused write is logged without its text and the launch is still reported as started. A blank box writes nothing.
- **Pruned at start:** after the first listing, a record whose session was last listed over 30 days ago, and which the start before missed too, is forgotten. Not sooner, because rename removes the job for a moment, a logged-out account lists nothing, and a listing is only noted while Cader runs. When each was last listed is in `session-descriptions\listed\<job id>.json`, apart from the text, so noting it never undoes an edit. (Corrected in review: it was first judged by when the description was saved.)
- **Side by side in the wizard:** Name takes 36 of the 76 columns and Description 38, each under its own caption, so no row is added; both scroll sideways. Tab goes Name, Description, Where. A row of its own was rejected: it would need 32 rows, undoing the fit at 120 by 30.
- **A seventh pane row,** Description across the pane, cut with an ellipsis; a pane of fixed height keeps the table from jumping. The tooltip has the whole text, wrapped with `StatusLayout.Rows` at 80 columns, after the folder-gone sentence when there is one.
- **`i`:** `AskForDescription` opens `NameDialog`, `DescriptionConfirmed` is validated in `SessionsView`, `DescribeSession` writes or, when blank, forgets. `e` was not reused: it opened the editor until November.

## Risks / Trade-offs

- [One table row fewer] → at 120 by 36 the Sessions table keeps at least ten; `ConsoleLayoutShould` or the smoke check shows it.
- [A description may hold something private] → it stays in `%LOCALAPPDATA%\Cader`; `DiagnosticsPrivacyShould` gains it, and the uninstall's settings removal takes it.
