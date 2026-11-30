# Tasks

**Implement with:** Opus 5.5 at high effort. Step 8 of `openspec\implementation-plan.md`; compact only where it says. Each task is red, green, refactor, with a commit per step.

## 1. The value

- [x] 1.1 `SessionDescriptionShould`: the three doors, trimming, line breaks to spaces, control characters and 201 characters refused with their reason. Verify: the test and `TextValuesShould`.

## 2. The store and the launch

- [x] 2.1 `JsonFileStoreShould`: write, read all, forget, an unreadable file as none, two processes at once, and the old `descriptions` folder left alone; `install.ps1` names the new folder. Verify: the test and `SourceConventionsShould.RemoveEveryStateFileOnUninstall`.
- [x] 2.2 `LaunchPlanShould` and `LaunchServiceShould`: a description is written after the start under its job id, a blank one is not, a refused write is logged without its text and the launch is started. Verify: the tests.
- [x] 2.3 `SessionDescriptionPruningShould`: forgotten when last listed over 30 days ago and missed at two starts in a row, kept otherwise and when the listing failed. Verify: the test.
- [x] 2.4 `DeleteSessionHandlerShould` forgets it; rename, resume all and adopt keep it (by construction: they are not given `ISessionDescriptions`, and their facts pin the session id kept). Verify: the handlers' tests.

## 3. The listing

- [x] 3.1 `SessionRowEnricherShould`: each row's description from one read, background and interactive, none for an id with no job id. Verify: the test (the enricher has no allocation budget).
- [x] 3.2 `SessionsViewShould`: the filter matches it. Verify: the test.

## 4. The key and the words

- [x] 4.1 `SessionsViewShould` and `DescribeSessionHandlerShould`: `i` on each kind of row, a refused text, a blank text. Verify: the tests, `KeyHelpParityShould`, `EffectDispatcherShould`, `DialogEffectsShould`.
- [x] 4.2 `WordingOfDetailShould`, `WordingOfScreensShould`: the pane's seventh line, the tooltip alone and with folder gone, wrapped; outcome words and tones; `DiagnosticsPrivacyShould`. Verify: the tests, `WordingOfKeyBarShould` at 120 columns.

## 5. The wizard

- [x] 5.1 `WizardViewShould`: the field, Tab and Enter order in both forms, a refused description keeps the wizard open on its field. Verify: the test.
- [x] 5.2 `WizardControls`: the two boxes side by side; `WizardFit` unchanged. Verify: `WizardFitShould`, CI's smoke check at 120 by 36, and the README scene at 120 by 30 and 84 by 23 (the smoke check reads the real settings, so it is not run from a session).

## 6. Documentation and release

- [x] 6.1 User guide (wizard, `i`, where it is kept, `/bg`), the two rules, README images over the made-up scene; composition and `SceneHost`; `Version` and the CHANGELOG line. Verify: every check in the plan's Rules.

## Owner checks

- In a real Windows Terminal: start with a description, hover, rename, stop and resume it, then delete it and see the file go.

## Workflow follow-up

- Archive the change in its pull request and tick step 8.
