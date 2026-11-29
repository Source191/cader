# Tasks

**Implement with:** Opus 5.5 at medium effort: a small cached value with a state-file record (whose strict-JSON rules `JsonFileStore` enforces), a reordering of the composition's start-up and a header that updates once; the composition is untested wiring, so the logic must move into tested `Application` classes first.

Each task is red, green, refactor, with a commit per step. State facts use `InMemoryState`; adapter facts a temporary folder.

## 1. Remembered version

- [x] 1.1 `JsonFileStoreShould.RoundTripTheClaudeVersionRecord` and `ReadAVersionRecordMissingAValueAsCorrupt`: the record (`Ports\ClaudeVersionRecord` over `Ports\FileStamp`: length, last write time, version), `Ports\IClaudeVersionRecords`, and `InMemoryState` answering it. Commit. Done; the corrupt-file theory passed on arrival against the red stub, which answered no record for everything.
- [x] 1.2 `FoldersShould.StampAFileWithItsLengthAndLastWriteTime` and `StampNoMissingFile`: `IFolders.TryStampOf`, and `FakeFolders` stamping a file it is given. Commit. Done; `StampNoMissingFile` passed on arrival against the stub.
- [x] 1.3 `ClaudeVersionMemoryShould.AnswerTheRememberedVersionForAnUnchangedExecutable`, `AnswerBeingReadForAChangedOne` and `RememberAVersionOnceRead`, over `FakeFolders` and `ClaudeCli` on a `FakeProcessRunner`. Commit. Done after 2.1, since the memory answers a watch; with `RememberNoVersionThatWasNotRead`, `ReadTheVersionEveryTimeWhenTheExecutableCannotBeStamped` and `ShowAVersionThatCannotBeRemembered` (`InMemoryState.FailNextClaudeVersionWrite`), which passed on arrival against the stub.

## 2. Header and start record

- [x] 2.1 `ClaudeVersionWatchShould.AnswerBeingReadUntilTheVersionArrives`, `AnswerTheVersionOnceItArrives` (after more than five seconds), `AnswerUnknownWhenTheReadFails`, `JudgeItAgainstTheMinimum` and `WaitAtMostTheStartUpTime` (`FakeTimeProvider`): `Application\ClaudeVersionWatch` and `ClaudeCodeVersion.BeingRead` (design 2). Commit. Done, with `AnswerTheReportReadWithinTheStartUpTime`.
- [x] 2.2 `HeaderSettingsRowShould.ShowTheVersionAsBeingRead` and `ShowTheVersionOnceKnown`, and the words in `Wording` with a `WordingOfScreensShould` fact (where the settings row's facts are). Commit. Done: the header reads Claude reading; `ShowTheVersionOnceKnown` passed on arrival, as it compares with `Wording` itself.
- [x] 2.3 `StartFactsShould.RecordTheRememberedVersionAtOnce`, `RecordUnknownAfterFiveSecondsWithoutAnAnswer` and `AnswerNoVersionUntilRecorded`: `Application\Diagnostics\StartFacts` records `Started` once, with the remembered version, the version read within five seconds, or unknown; `ProblemReports` reads its current facts. Commit. Done, with `RecordTheVersionReadWithinFiveSeconds` and `ProblemReportsShould.ReportTheStartFactsAsTheyAreWhenBuilt`; `SharedParts.RecordStart` gave way to `StartFacts`, which `cader here` records at once with no version.

## 3. First listing early

- [x] 3.1 `LatestSessionsShould.ShareAListingStartedFirstWithTheFirstLoad` and `StartNoSecondListingForTheFirstLoad`. Commit.
- [x] 3.2 `ConsoleComposition` recalls the version, starts the first listing, no longer awaits the version, records the start facts in the background and hands the header the `ClaudeVersionWatch`; the refresh ticker redraws the frame when the Claude version changes (`ScreenContext.ClaudeVersion`). Commit. Done; the README scene starts its listing early too.
- [ ] 3.3 The owner checks by hand in a scratch build started from a clean environment that the screen appears before `claude --version` returns on a first start and with the version at once on the second (the implementation plan, step 14). The headless smoke check is not run locally (it stops for environmental reasons; the stack brief). (owner check at the end of the stack)

## 4. Release

- [x] 4.1 Raise `Version` in `src\Source191.Cader\Source191.Cader.csproj` one preview step above the previous step of the implementation plan and add a CHANGELOG `Unreleased` entry under Changed (the console opens without waiting for Claude Code's version, and a slow version still reaches the header; sessions appear sooner after start). Verify `.github\scripts\Assert-VersionBumped.ps1`, `dotnet build -c Debug`, `dotnet test -c Debug --no-build`, `dotnet format --verify-no-changes` and `openspec validate faster-start`. Commit. Done: 0.22.0-preview.71; the user guide's settings row and the `claude-code.md` and `effects-and-views.md` rules say how the version is read.

## Workflow follow-up

- Archive the change in the pull request that completes it.
