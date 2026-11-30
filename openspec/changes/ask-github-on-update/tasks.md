# Tasks

**Implement with:** Opus 5.5 at medium effort. Each task is red, green, refactor, with a commit per step.

## 1. The rule

- [ ] 1.1 `UpdateCheckRuleShould`: asking again after five minutes and not before, never when off, opted out, a local build or a version the channel does not follow. Verify: the test and `SourceConventionsShould.KeepRefreshTimesTogether`.

## 2. Asking

- [ ] 2.1 `UpdateCheckShould`: `AskAsync` asks, records and answers `Asked`; answers `Recent` from a record under five minutes old, another console's included, with no request; answers `Unreachable` when nothing was learned and leaves the record alone. Verify: the test.
- [ ] 2.2 `UpdateCheckShould`: two calls at once make one request; a release `U` found is not announced. Verify: the test.
- [ ] 2.3 `UpdateCheckShould` and `ScreenLoopShould`: with a fake clock, an open console asks after 24 hours, tries again the hour after a failure, asks nothing when off, and ends with the console; a fault in one tick is recorded and the next still runs. Verify: the tests.

## 3. The key

- [ ] 3.1 `LookForUpdateHandlerShould`: each answer is its outcome; its line in `Composition.Handlers`. Verify: the test, `EffectDispatcherShould`, `HandlersShould`.
- [ ] 3.2 `SelfUpdateShould`: off and a local build refuse with no effect; otherwise it looks; an answer with a newer release asks, `Unreachable` with one recorded still asks, `Unreachable` with none says GitHub could not be asked, and nothing newer says which version and when. Verify: the test.
- [ ] 3.3 `DialogEffects`: What's new opens on the answer only with no other dialog open and the same tab shown, else the announcement. Verify: `DialogEffectsShould`.
- [ ] 3.4 `WordingShould`, `WordingOfConfigShould` and `StatusTonesShould`: the waiting words, `0.22.0 is the newest release (checked 3m ago).`, `checked just now` under a minute, the failed request, the Config tab's tips and outcome. Verify: the tests, `KeyHelpParityShould`.

## 4. Documentation and release

- [ ] 4.1 User guide and README privacy line, `updating.md`, `SceneHost` kept in step, `Version` and the CHANGELOG line. Verify: `dotnet build -c Debug`, `dotnet test -c Debug --no-build`, `dotnet format --verify-no-changes`, `Invoke-Pester test\Scripts`, `Assert-ClaudeContextBudget.ps1 -Root .`, `openspec validate --changes --strict`.

## Owner checks

- With a preview installed and a newer one published less than a day after the last check: press `U` and see it offered. Offline: press `U` and see it say so.

## Workflow follow-up

- Archive the change in its pull request.
