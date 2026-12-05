# Tasks

**Implement with:** Sonnet 5.5 at medium effort.

- [x] 1.1 Red: `ConfirmShould.MakeTheFirstButtonTheDefault`. Green: set the default once every button is in. (confirmed: the last button was the default; fixed.)
- [x] 1.2 Red: `ConfirmShould.ShowEveryCharacterOfALongLine`. Green: wrap the question. (confirmed; fixed.)
- [x] 1.3 Red: `NameDialogShould.ShowTheWholePromptForALongSessionName`. Green: wrap the prompt and move the rows under it. (confirmed; fixed; a name wider than the dialog is broken at the edge.)
- [x] 1.4 Red: `ConfirmShould.ShowTheWholeForceWarningForALongRepositoryAndBranch`. Green: wrap the warning and move the rows under it. (confirmed; fixed.)
- [x] 1.5 Red: `StatusLayoutShould.BreakAtALineBreakInTheWords`. Green: split at line breaks first. (confirmed; fixed.)
- [x] 1.6 Red: `TableScrollShould.KeepTheSelectedRowOnScreenWhenRowsArriveAboveIt`. Green: follow a changed cursor row. (confirmed: the selection slid off screen; fixed, the owner to confirm.)
- [x] 2.1 `Version` 0.27.0-preview.12 and a Fixed line in `CHANGELOG.md` ending with the pull request number. (0.27.0-preview.12, #463.)
- [x] 2.2 The checks in "Rules for each pull request" and `/review-test-quality` on the touched tests. (all passed.)
- [x] 2.3 Archive the change and tick step 10 in `openspec\implementation-plan.md`. (archived in #463.)
