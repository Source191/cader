# Tasks

**Implement with:** Opus 5.5 at medium effort: one confirmation dialog, one effect and handler, and wording, on patterns that exist.

## 1. The outcome and the tab

- [x] 1.1 `StartSessionHandlerShould`: an untrusted start answers `NotTrusted` with the session's name and the repository's path, not the worktree's. Verify: red, then `StartSessionOutcome` and `StartSessionHandler`. Done: `NotTrusted(Name, Repository)` from `LaunchPlan.Repository.Path`.
- [x] 1.2 `TabScriptsShould`: the trust tab runs Claude Code in the folder with its message, the folder name quoted. Verify: red, then `TabScripts.Trust` and its `Wording`. Done: green, a cyan message ending "press n in Cader", plain `claude`.
- [x] 1.3 `OpenTrustTabHandlerShould`: `OpenTrustTab` opens that tab and answers its outcome. Verify: red, then the effect, handler, outcome, tone, words and its line in `Composition.Handlers`. Done, with `Composition.Handlers` and its tone and words.

## 2. The dialog

- [x] 2.1 `WordingShould` and `WordingOfOutcomesShould`: the dialog's title, message and buttons, and the status line naming the repository. Verify: red, then `Wording`. Done; the dialog's words are in `WordingOfTrust.cs`.
- [x] 2.2 `DialogEffects.StartSession`: a `NotTrusted` outcome shows the dialog while in front and dispatches `OpenTrustTab` on its first button. Verify: build, `DialogName.UntrustedStart` with its tab word, and the owner's check on an untrusted Northwind repository. Done; the owner's check is owed in the pull request.
- [x] 2.3 Docs and release: the user guide, `console-dialogs.md`, version 0.25.1 and its changelog section. Verify: the context budget check and `openspec validate --strict` pass. Done, with `security.md`; the release is 0.25.1 as the owner chose.
