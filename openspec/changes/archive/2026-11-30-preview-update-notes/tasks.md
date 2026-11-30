# Tasks

**Implement with:** Opus 5.5 at medium effort: the notes change is a pure domain rule with sociable tests, and the tab change is a script line built from an adapter's argument list, with the security rules for wt.exe arguments and PowerShell quoting to keep.

Each task is red, green, refactor, with a commit per step.

## 1. Domain: Unreleased entries and the preview section

- [x] 1.1 `ReleaseNotesShould.ReadTheUnreleasedEntries` (kinds and order kept, Internal included, control characters dropped, unknown lines skipped) and `ReadAChangelogWithOnlyUnreleasedEntries` (the Unreleased-only case leaves `AnswerFalseForTextWithNoVersionSection`); `ReleaseNotes.Unreleased`. Verify `ReleaseNotesShould` passes.
- [x] 1.2 `ReleaseNotesShould.ListAPreviewsEntriesTheRunningCopyLacks`, `MatchAnEntryOnlyUnderTheSameHeadingAndAnywhereInTheRunningCopy` and `ListEveryPreviewEntryWithoutTheRunningCopysNotes`; `ReleaseNotes.PreviewSection`. Verify `ReleaseNotesShould` passes.

## 2. Application: the decision, the check and the words

- [x] 2.1 `SelfUpdateShould.ListThePreviewsNewEntriesBeforeTheStableSections`, `SayTheNotesAreUnreadOnlyWhenNoneAreRecorded`, `ListAnEmptyRangeAsRead` and `ListAPreviewWithoutOwnNotesAsUnchecked`; `Domain\ReleaseChanges`, `UpdateDecision.Ask.Changes`, `SelfUpdate.Decide(status, notes, ownNotes)`. Verify `SelfUpdateShould` passes.
- [x] 2.2 `UpdateCheckShould.ReadTheOwnNotesWhenARecordedPreviewIsOffered`, `ReadTheOwnNotesWhenACheckFindsAPreview`, `NotReadTheOwnNotesForAStableOffer` and `HaveNoOwnNotesWhenTheyCannotBeRead`; `UpdateCheck.OwnNotes` from `IPackagedReleaseNotes`, `FakePackagedReleaseNotes()` answering nothing learned for the other constructions. Verify `UpdateCheckShould` passes.
- [x] 2.3 `WordingOfReleaseNotesShould.HeadAPreviewSectionWithItsVersionAndPreview`, `SayAPreviewWithNothingNewHasNoChangesYouWouldNotice`, `SayNothingNoticeableForAnEmptyRange`, `SayTheOwnNotesWereNotRead`, with `SayTheNotesCouldNotBeRead` on `ReleaseChanges.Unread`; `WhatsNewBeforeUpdate(ReleaseChanges)`, and `DialogEffects` passing `updates.OwnNotes`. Verify the facts pass.
- [x] 2.4 `JsonFileStoreShould.KeepTheUnreleasedEntriesOfRecordedNotes`: a recorded changelog with an Unreleased section reads back with its entries. Verify it passes. (Passed on arrival, as the record keeps the text and 1.1 parses it; committed as "Pin down".)

## 3. Adapters and the update tabs

- [x] 3.1 `WindowsTerminalArgumentsShould.OpenTheConsoleInTheCaderProfile`, `OpenTheConsoleByItsPathWithoutAProfile` (no `--title`, `--tabColor` or `--suppressApplicationTitle`) and `EscapeSemicolonsInTheConsoleTab`; `WindowsTerminalArguments.ForConsoleProfileTab` and `ForConsoleTab`. Verify they pass.
- [x] 3.2 `WindowsTerminalShould.AnswerTheConsoleTabInTheCaderProfileWhenTheFragmentExists`, `AnswerAPlainConsoleTabOtherwise` and `RefuseAConsoleTabWithoutWt`; `Ports\WindowsTerminalCall`, `IWindowsTerminal.ConsoleTab`, `FakeWindowsTerminal.ConsoleTab`. Verify they pass.
- [x] 3.3 `TabScriptsShould.WaitUpgradeWithWingetAndOpenCaderInAFreshTab`, `UpdateAScriptInstallWithACopyOfItsInstallScript` (the success branch opens the fresh tab and exits; the failure branch keeps its hint) and the quoting facts; `TabScripts.Update` and `ScriptUpdate` take the terminal, `StartUpdateHandler` passes it (`StartUpdateHandlerShould` asserts the fresh tab's call); `PowerShellQuotingShould.ParseTheUpdateTabScriptWithoutErrors` parses both fresh-tab forms with real pwsh. Verify they pass.
- [x] 3.4 Wire `ConsoleComposition` (one `PackagedReleaseNotes` for `WhatsNewOnStart` and `UpdateCheck`) and `tools\ReadmeScene\SceneHost`. Verify `dotnet build -c Debug`. (Done with 2.2, whose constructor change needed it.)

## 4. Facts, docs and release

- [x] 4.1 `.claude\rules\installing.md` (what the update tab does on success, the preview notes, and wt.exe being a GUI program, so PowerShell does not wait for it), evidence in `docs\verified-facts\installing.md`; verify `Assert-ClaudeContextBudget.ps1 -Root .` passes. (The fact went to `installing.md`, which `TabScripts` already loads, as `windows.md` has under 300 bytes to spare; `CHANGELOG.md`'s header and `CONTRIBUTING.md`'s changelog section now say what the dialogue shows of Unreleased.)
- [x] 4.2 `Version` 0.22.0-preview.74 and a `CHANGELOG.md` Fixed line; verify `Assert-VersionBumped.ps1`.
- [x] 4.3 The check list: build, Core tests, solution tests, `dotnet format --verify-no-changes`, `openspec validate --changes --strict`. (No script changed, so no Pester run; the change touches no attach, `cader here` or pseudo-console code, so no hand-off check.)

## Workflow follow-up

- Archive the change with `openspec archive preview-update-notes -y` in the same pull request.
