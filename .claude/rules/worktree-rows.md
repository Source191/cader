---
paths:
  - "src/Source191.Cader.Tui/WorktreesScreenDefinition.cs"
  - "**/WorktreeRow*.cs"
  - "**/WorktreesView*.cs"
  - "**/WordingOfBranches*.cs"
  - "**/WorktreeDetail*.cs"
  - "**/BranchFlag*.cs"
  - "**/Placement*.cs"
---

# Worktree, branch and origin rows

What identifies a row of the Worktrees tab, its BRANCH cell and its pane.

## Rows

- **Worktree row keys:** `WorktreeRow.Key` (the selection, the pane's answers) is the folder for a worktree row and `<repository key>|branch|<name>` for a branch or origin row, whose `Placement` is `NoFolder` and `Path` its repository. A repository's folder rows come before its branch rows.
- **BRANCH:** after HEALTH, `ColumnFit.Natural`; it shows `WorktreeRow.Flag` as `Wording.BranchCell` in `Wording.ToneOf(BranchFlagKind)` through `CellPaint.Text`, blank for `None`. `WordingOfBranches` holds each flag's glyph, word, tone and the pane's reason (`Wording.BranchReason`).
- **A branch or origin row's pane** reads no git (its folder is the main checkout's): the Branch line with the reason, the pull request, the Repository and the commits at risk, never Folder, Created or a listing.
