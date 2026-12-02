# Tasks

**Implement with:** Opus 5.5 at high effort: a new state file, the wizard's reducer and binder, the trust tab's script and a hidden command.

## 1. The draft and its store

- [x] 1.1 `DraftIdShould`: written and parsed as a 32-digit `N` Guid; anything else is refused. Verify: red, then `Domain\DraftId`.
- [x] 1.2 `LaunchDraftShould`: `From(plan, id, savedAt)` keeps the name, the given description or blank, the prompt's words or blank, the folder, the directory, the base and Before branching, and Where from the plan's place (new or existing worktree is a new worktree). Verify: red, then `Ports\LaunchDraft` and `ILaunchDrafts`.
- [x] 1.3 `InMemoryStateShould`: drafts are written, read and forgotten by id. Verify: red, then `InMemoryState` implements `ILaunchDrafts`.
- [x] 1.4 `JsonFileStoreShould` (Infrastructure): a draft round-trips through `launch-drafts\<id>.json`; a damaged or half-written file is left out; forgetting a missing draft does nothing. Verify: red, then `DraftFile` and the store.

## 2. The rules

- [x] 2.1 `LaunchDraftsShould.Save`: forgets the folder's other drafts and the replaced one, answers `Saved(id)`; a refused write answers `NotSaved` and logs `Failed` with no text. Verify: red, then `Application\Launch\LaunchDrafts`, `SavedDraft`, `PriorDraft`.
- [x] 2.2 `LaunchDraftsShould.Offered`: newest first; a draft over 30 days old is forgotten and left out; `ForgetAsync` swallows and logs a refusal. Verify: red, then the methods.

## 3. Starting from the wizard and the trust tab

- [x] 3.1 `StartSessionHandlerShould`: the draft is saved before the launch and forgotten when it starts; a failed or untrusted launch keeps it and its outcome carries `Saved`; a plan replacing a draft forgets that one. Verify: red, then the handler and `StartSessionOutcome`.
- [x] 3.2 `TabScriptsShould`: a saved draft's trust tab runs `claude`, then `cader start-draft <id>` by the console's full path, with the message naming the session; a `NotSaved` one is today's tab; no name, prompt or description is in the script. Verify: red, then `TabScripts.Trust` and `Wording.TrustTabMessage`.
- [x] 3.3 `WordingOfOutcomesShould`: a failure with a saved draft ends `Your draft is kept: press n to try again.`; the untrusted sentence names the session that starts in the tab; neither changes for `NotSaved`. Verify: red, then the words; `StatusTonesShould` unchanged.

## 4. The command line

- [x] 4.1 `HereCommandShould`: a description is planned and a refused one is `InvalidDescription`. Verify: red, then `HereCommand.Plan` with a description.
- [x] 4.2 `CommandLineShould`: `here -d` and `--description` reach `StartHere`; `here --help` lists `--description`; `-x x` is the option-like name; `start-draft <id>` reaches its action and is not in the help. Verify: red, then `CommandLine` and `CommandActions`.
- [x] 4.3 `HereCommandRunnerShould`: `start-draft` plans the draft in its directory, forgets it once started and attaches; a refused, failed or untrusted start keeps it with `here`'s exit codes; a missing draft prints `DraftGone` and exits 1; `here -d` records the description. Verify: red, then `HereCommandRunner.RunDraftAsync` and the wiring in `HereComposition` and `Program.cs`.

## 5. The wizard

- [x] 5.1 `WizardStateShould`: `Open` applies the newest draft it can offer (anywhere: folder among the choices; fixed: that folder only), selecting its row, confirming it and focusing the name; with none it opens as before. Verify: red, then `WizardDrafts`, `WizardDefaults` and `Open`.
- [x] 5.2 `WizardViewShould`: F6 cycles; F8 answers `ForgetDraft` and shows the next or clears to the defaults keeping the folder; both do nothing with no draft; Cancel forgets nothing; Start sets the plan's `ReplacesDraft`. Verify: red, then the inputs, effect and reducer cases.
- [x] 5.3 `WordingShould`: the wizard's title for one draft today, several on another day, a fixed folder and none; the two buttons' words. Verify: red, then `Wording.WizardTitle(state, now, zone)`.
- [x] 5.4 `LaunchWizardDialog` and `DialogEffects` read the offered drafts on a pool thread, set the title on every push, show the buttons only while they apply, bind F6 and F8, and run `ForgetDraft` without waiting; `SceneHost` copies the wiring. Verify: `KeyHelpParityShould`, `DialogEffectsShould`, the smoke check at 120 x 30. (Done: both facts pass; the smoke check runs in CI's package job, as the wizard opens and cancels there.)

## 6. Docs and release

- [ ] 6.1 The user guide: drafts in the wizard, the trust tab carrying on, `cader here -d`; `security.md` and `console-dialogs.md` lines for the draft file and the wizard's keys.
- [ ] 6.2 `Version` 0.24.1, a stable patch release (the owner chose a bug fix), and its `CHANGELOG.md` line. Verify: `Assert-VersionBumped.ps1` and `Assert-ChangelogUpdated.ps1` against `origin/main`; `Assert-ClaudeContextBudget.ps1`.

## Owner checks

- [ ] In a repository Claude Code does not trust, start a session with a long prompt and a description; accept trust in the tab, exit Claude, and see the session start there with both.
- [ ] Decline trust instead, and see `n` reopen the wizard with the draft; discard it with F8.
