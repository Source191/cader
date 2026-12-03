# Tasks

**Implement with:** Opus 5.5 at high effort: it removes a public option, a state file and a command, and changes the wizard's layout and the untrusted start.

Removals are TDD in reverse: the tests that pin the removed behaviour go first (with a test that pins what replaces it where something does), then the code, keeping the build and the fast suite green at each commit.

## 1. The untrusted start opens no tab

- [x] 1.1 `WordingOfOutcomesShould`: `NotTrusted(directory)` reads `Could not start: Northwind.Orders is not trusted yet. Open a tab there, run claude and accept the trust prompt, then press n.`; `StatusTonesShould`: it is a failure. Verify: red, then `StartSessionOutcome.NotTrusted(FolderPath)` and its words and tone. Done: one-line status message, failure tone.
- [x] 1.2 `StartSessionHandlerShould`: an untrusted launch opens no tab (the fake terminal records none) and answers `NotTrusted`; a failure answers `Failed(message)`. Verify: red, then `StartSessionHandler` without `LaunchDrafts`, `IWindowsTerminal` or `TabScripts`, and `Composition.Handlers` and the compositions updated. Done: `OpenNoTabWhenTheWorkspaceIsNotTrusted` and `SayWhyAStartFailed`.
- [x] 1.3 Remove `TabScripts.Trust`, `TrustThenStart` and `ExitOnceTrusted`, the trust colour, `Wording.TrustTabTitle`, `TrustTabMessage`, `TrustTabStartsTheDraft` and `OpenTabHandler.ColourForNewTabAsync`, with their facts. Verify: `dotnet build -c Debug` and the Core suite pass. Done.

## 2. Launch drafts go

- [x] 2.1 Remove the draft from the wizard: `WizardState.Drafts`, `Defaults`, `Showing`, `FilledFrom`, `ShowsDraft`, `OffersAnotherDraft`, `WizardInput.NextDraft` and `DiscardDraft`, `WizardEffect.ForgetDraft`, `WizardDrafts`, `WizardDefaults`, `LaunchPlan.ReplacesDraft` and `Draft`, the draft title (`Wording.WizardTitle` keeps its plain titles; `WizardViewShould` and `WordingShould` pin them), the F6 and F8 buttons and keys in `LaunchWizardDialog` and `WizardControls.Fill`. Verify: the remaining `WizardViewShould` and `WizardStateShould` facts pass. Done; F5 is the dialog's only key again.
- [x] 2.2 Remove `start-draft`: `CommandLine`'s hidden command, `CommandActions.StartDraft`, `HereComposition.RunDraftAsync`, `HereCommandRunner.RunDraftAsync` and its draft forgetting, `Wording.DraftGone`. `CommandLineShould`: the help names `claim-tab` only among hidden commands and `start-draft` is an unknown command. Verify: red, then the removal. Done; `start-draft` is refused as an unknown command (exit 1).
- [x] 2.3 Remove the store: `LaunchDrafts`, `SavedDraft`, `PriorDraft`, `DraftLookup`, `Ports\ILaunchDrafts`, `Ports\LaunchDraft`, `Domain\DraftId`, the drafts in `JsonFileStore` and `InMemoryState`, their facts, and the `SourceConventionsShould`, `ParsingShould` and `TextValuesShould` lines naming them. Verify: build and every suite pass; `install.ps1` and `Uninstall.Tests.ps1` keep `launch-drafts`. Done; the draft-era changes to the store and its double were reversed whole.

## 3. The opening prompt goes

- [x] 3.1 `ClaudeCliShould` (Infrastructure): a start runs `--bg -n <name>` and the title settings only. Verify: red, then `IClaudeCli.StartBackgroundAsync(directory, name, token)` and `ClaudeCli`, the fakes, `LaunchService`, the contract facts and the README scene's runner fact. Done: `StartWithTheNameAndTitleSettingsAndNothingElse`.
- [x] 3.2 `LaunchPlanShould`: a plan has no prompt and no text is refused for starting with a dash. Verify: red, then `LaunchRequest`, `LaunchPlanBuilder` and `LaunchPlan` without the prompt, `LaunchProblem.PromptLooksLikeAnOption` and its words removed, `Domain\OpeningPrompt` and `OpeningPromptShould` removed. Done.
- [x] 3.3 `HereCommandShould`, `HereCommandRunnerShould`, `CommandLineShould`: `cader here` plans from the name and description only; `-p` is a parse error naming it; `--description="…"` is accepted and a repeated `-d` refused; the help lists `--description` and no `--prompt`. Verify: red, then `HereCommand`, `HereCommandRunner`, `CommandLine`, `CommandActions`, `Program` and `HereComposition`; `tools\HeadlessTerminal.Tests\CommandLineShould` uses a description. Done: `RefuseTheOpeningPromptOptionThatIsGone` covers `-p` and `--prompt=`.
- [x] 3.4 `WizardViewShould`: Enter on Before branching, and on a fixed folder's description, keeps focus there and starts nothing; the launch request carries no prompt. Verify: red, then `WizardView.Next`, `WizardState`, `WizardInput.PromptChanged` and `WizardField.Prompt` removed. Done.
- [x] 3.5 `WizardFitShould`: the overview needs 80 x 26 and gets nine list rows at 120 x 36 and three at 120 x 30; the fixed folder needs 84 x 17. Verify: red, then `WizardFit`, `WizardControls` (`FormRows` 17, the offsets moved down by four, no prompt box or caption) and `LaunchWizardDialog`. Done.
- [x] 3.6 Docs: README step 1 and the GIF's alt text, `tools\ReadmeScene\new-session.keys` without the prompt line (the GIF recorded again, or left as an owner step), the user guide (Start one, Drafts, `cader here`, Workspace not trusted), the rules `security`, `console-dialogs`, `composition` and `claude-code`, and `docs\verified-facts\console-screen.md`. Verify: `Assert-ClaudeContextBudget.ps1` and the docs facts pass. Done; `new-session.keys` drops the prompt, and recording the GIF again is left as an owner step.

## 4. Release and checks

- [x] 4.1 `Version` 0.25.0 in `Source191.Cader.csproj`; `CHANGELOG.md` 0.25.0 with Removed (the opening prompt, `here --prompt`, drafts and the trust tab, with the leftover folder), Changed (the untrusted start's message, the larger repository list) and #439's What's new line. Verify: the version and changelog checks pass. Done.
- [x] 4.2 Run `dotnet build -c Debug`, `dotnet test -c Debug --no-build`, `dotnet format --verify-no-changes` and `Invoke-Pester test\Scripts`; all pass. Done: 5,035 passed, 10 skipped; format clean; Pester 221 passed; context budget within limits.
- [x] 4.3 Hand-off check (`checks.md`), since `cader here` changed. Verify: attached and detached as before. Done: attached, detached at 9.7 s, here exited 0.

## Workflow follow-up

- Archive the change in the same pull request; the archived `launch-drafts` spec is left with no requirements and its folder is removed.
- Owner checks: an untrusted Northwind folder gives the status line and no tab; the wizard at 120 x 36 shows the longer list and Before branching whole.
