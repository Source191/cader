# Implementation plan: fixing what the test quality review found

The full test quality review of 5 December 2026 (main at acef6c4b; report in `C:\Users\SimonVane\Documents\Vantage\cader-test-quality-review-2026-12-05.md`) found 66 possible bugs, 137 weak tests and 152 untested cases that are not bugs. This plan fixes them as one stack of pull requests: the possible bugs first, the ones that would cost a user most at the top, then the test-only work. Each step is one OpenSpec change and one pull request, small enough to review in one sitting: at most nine possible bugs, or one review pass of test fixes.

- **A step's box:** ticked in that step's own pull request once it is implemented and archived.
- **A checkpoint's box:** ticked when the owner says carry on.
- **When the stack is done:** the last step's pull request deletes this file.

## How a step runs

1. **Start fresh:** a new session (or `/clear`) with the step's model and effort, started with: `Implement step N of openspec\implementation-plan.md.` Branch from the previous step's branch (step 1 from `main`).
2. **Propose:** `/opsx:propose` the step's change from its table below; a bug step changes behaviour, so it carries delta specs where a requirement changes and `skip_specs: true` only where none does. Open the pull request as a draft holding the proposal.
3. **Confirm each possible bug red first:** write the table's test against the current code. If it passes, the reviewer was wrong: drop the row, note it in `tasks.md` and the pull request, and move on. If it cannot be made to fail without a real Windows, git or Claude Code check, mark it "unverified", say what the owner should try, and leave the code alone.
4. **Fix green, refactor, a commit per step,** as CLAUDE.md says. A fix that needs a new key, effect, view or dialog reads `effects-and-views.md` first.
5. **Finish:** the checks under "Rules for each pull request", archive the change, tick the step here, mark the pull request ready.

## Order

### Possible bugs

- [x] **Step 0:** this plan, PR #452. No version raise.
- [x] **Step 1:** `keep-work-on-removal`. PR #454. Opus 5.5, high. 0.27.0-preview.3. Seven rows: removal decides whether work is deleted.
- [x] **Step 2:** `keep-state-files-it-cannot-read`. PR #455. Opus 5.5, high. 0.27.0-preview.4. Five rows: files written over or left without content.
- [x] **Step 3:** `keep-settings-through-a-save`. PR #456. Opus 5.5, high. 0.27.0-preview.5. Three rows: a save that changes what it did not touch.
- [ ] **Checkpoint A:** the owner merges steps 1 to 3 and tries removing a worktree with a second session in it, and Config with a hand-edited `config.json` (agents never press a saving key against the real file).
- [x] **Step 4:** `end-only-the-confirmed-process`. PR #457. Opus 5.5, high. 0.27.0-preview.6. Five rows: the wrong process, secrets copied, settings dropped from a child.
- [x] **Step 5:** `survive-untidy-listings`. PR #458. Opus 5.5, medium. 0.27.0-preview.7. Nine rows: crashes from duplicates, cycles and bad rows.
- [x] **Step 6:** `handle-every-failure-a-port-throws`. PR #459. Sonnet 5.5, high. 0.27.0-preview.8. Six rows: time-outs and start failures escaping.
- [x] **Step 7:** `say-what-was-done`. PR #460. Opus 5.5, medium. 0.27.0-preview.9. Five rows: work done, then a last step's failure reported as the whole.
- [ ] **Checkpoint B:** the owner merges steps 4 to 7 and runs a day with the preview.
- [x] **Step 8:** `right-pull-request-and-login-rows`. PR #461. Opus 5.5, medium. 0.27.0-preview.10. Four rows: a wrong pull request or login on a row.
- [x] **Step 9:** `right-state-after-races-and-clocks`. PR #462. Opus 5.5, high. 0.27.0-preview.11. Five rows: lost announcements, double scans, clocks, rankings.
- [x] **Step 10:** `dialogs-show-the-whole-question`. PR #463. Sonnet 5.5, medium. 0.27.0-preview.12. Six rows: cut text and the wrong default button.
- [x] **Step 11:** `handle-peoples-text`. PR #464. Sonnet 5.5, medium. 0.27.0-preview.13. Eight rows: emoji, long names, device names, a drive root.
- [x] **Step 12:** `diagnostics-name-and-fit`. PR #465. Sonnet 5.5, high. 0.27.0-preview.14. Three rows: log names and problem reports.
- [ ] **Checkpoint C:** the owner merges steps 8 to 12. Every possible bug is fixed, dropped or left for the owner to try.

### Weak tests and untested cases

Test-only, `skip_specs: true`, no version raise. Each step fixes its pass's Q rows and adds its non-bug missed cases from the report. A new test that fails is a bug nobody listed: do not commit it red or bend it green; add it under "Found later" below and carry on.

- [x] **Step 13:** `tidy-domain-tests`. PR #466. Sonnet 5.5, medium. Domain: 35 Q rows (22 are read-backs to delete), 18 cases.
- [x] **Step 14:** `tidy-application-tests-a-to-r`. PR #467. Sonnet 5.5, medium. 10 Q rows, 11 cases.
- [x] **Step 15:** `tidy-application-tests-r-to-z`. PR #468. Sonnet 5.5, high. 15 Q rows, 22 cases; the fixed-time waits need real signals.
- [x] **Step 16:** `tidy-action-tests`. PR #469. Sonnet 5.5, high. 8 Q rows, 8 cases; the removal handler's held-folder wait.
- [x] **Step 17:** `tidy-diagnostics-and-setup-tests`. PR #470. Sonnet 5.5, medium. 11 Q rows, 14 cases.
- [x] **Step 18:** `tidy-launch-tests`. PR #471. Sonnet 5.5, high. The Launch half of pass 6 (`BaseFetches`' wait among them).
- [x] **Step 19:** `tidy-view-tests`. PR #472. Sonnet 5.5, medium. The Views half of pass 6.
- [x] **Step 20:** `tidy-tui-and-fake-tests`. PR #473. Sonnet 5.5, medium. 13 Q rows, 14 cases.
- [x] **Step 21:** `tidy-infrastructure-tests-a-to-m`. PR #474. Sonnet 5.5, medium. 17 Q rows, 19 cases.
- [ ] **Step 22:** `tidy-infrastructure-tests-o-to-z`. Sonnet 5.5, medium. 8 Q rows, 18 cases; deletes this file.
- [ ] **Checkpoint D:** the owner merges steps 13 to 22, then runs `/review-test-quality` on one pass to see what is left.

## Why this order

- **Lost work, then lost settings, then the wrong process,** because a user cannot get those back; crashes next, as a restart recovers them; wrong rows and words last.
- **Step 2 before step 3:** step 3's round trip saves through the store step 2 makes safe.
- **Bugs before test tidying:** the tidying steps edit the same test files the bug steps add to, so they rebase once at the end, not at every step, and a tidy step never reshapes a test a bug fix still needs.
- **Model and effort by risk:** Opus at high for deletion, file replacement, processes, secrets and threading (steps 1 to 4, 9), where a wrong fix loses data; Opus at medium where the fix is an outcome or row design the tests pin (5, 7, 8); Sonnet at high where the fix is mechanical but must not swallow too much (6, 12: diagnostics must stay free of anything personal); Sonnet at medium for layout, text and test-only tidying. Sonnet at high for the tidying steps that replace fixed-time waits with signals (15, 16, 18). Haiku is not used: the reviews' rows need judgement to confirm.

## The steps' rows

Line numbers are from acef6c4b and drift as steps land: find each by the member named.

### Step 1: `keep-work-on-removal`

| Possible bug | Test to add |
|---|---|
| `DeleteSessionHandler.RowAsync` (Application\Actions\DeleteSessionHandler.cs:85) builds the row with `WorktreeSession.None()`, so deleting a job removes its worktree while another session runs there | DeleteSessionHandlerShould.KeepTheWorktreeWhileAnotherSessionRunsInIt |
| `WorktreeInventory` (Application\WorktreeInventory.cs:533): a live worktree under `.claude\worktrees` the listing does not name reads as an orphan, and a forced removal deletes the checkout | WorktreeInventoryShould.RefuseToTreatALiveWorktreeUnderClaudeWorktreesAsAnOrphan |
| `WorktreeHealth` (Domain\WorktreeHealth.cs:25) judges a missing folder before the lock, so a locked worktree on an unplugged drive is pruned | WorktreeHealthShould.StayLockedWhenALockedWorktreesFolderIsGone |
| `WorktreeRemover` (Application\Actions\WorktreeRemover.cs:180): a failed prune after the folder was deleted reports the removal as failed | RemoveWorktreeHandlerShould.ReportTheDeletedFolderWhenThePruneFails |
| `WorktreesView.ForceConfirmed` (Application\Views\WorktreesView.cs:108) acts on the row as it was when the dialog opened (unsure) | WorktreesViewShould.RefuseAForcedRemovalOnceTheRowShowsALiveSession |
| `FolderDeletion` (Infrastructure\Files\FolderDeletion.cs:59) treats every reparse point as a link, so a OneDrive placeholder fails part-way (unsure) | FolderDeletionShould.DeleteAFolderThatIsACloudPlaceholder |
| `FakeFolders.IsEmpty` (TestDoubles\FakeFolders.cs:123) throws where the real port answers false, so the folder-gone path cannot be tested | FakeFoldersShould.AnswerNotEmptyForAMissingOrRefusedFolder |

### Step 2: `keep-state-files-it-cannot-read`

| Possible bug | Test to add |
|---|---|
| `JsonFileStore` (Infrastructure\State\JsonFileStore.cs:117): a locked or malformed `config.json` reads as missing, and the next save writes defaults over it | JsonFileStoreShould.TellAnUnreadableConfigFromAMissingOne; CurrentSettingsShould.NotOverwriteAConfigItCouldNotRead |
| `JsonFileStore` (:157): one account entry missing a member loses every account | JsonFileStoreShould.KeepTheOtherAccountsWhenOneEntryLacksAMember |
| `JsonFileStore.TryDelete` (:319) catches only `IOException`, so a read-only record throws | JsonFileStoreShould.ForgetARecordWhoseFileIsReadOnlyWithoutThrowing |
| `TerminalSettings` (Infrastructure\Terminal\TerminalSettings.cs:119): a half-finished `File.Replace` deletes the only copy of the new text | TerminalSettingsShould.LeaveASettingsFileWhenTheReplaceStopsHalfWay |
| `ClaudeSettings` (Infrastructure\Claude\ClaudeSettings.cs:58) leaves `settings.json.cader-tmp` when the move is refused | ClaudeSettingsShould.LeaveNoTemporaryFileWhenTheMoveIsRefused |

### Step 3: `keep-settings-through-a-save`

| Possible bug | Test to add |
|---|---|
| `CommandArguments.Join` (Domain\CommandArguments.cs:41) neither quotes nor keeps an empty argument, so an unchanged save splits `--title="My Project"` | CommandArgumentsShould.SplitWhatItJoinedForAnArgumentWithAQuoteOrNothingInIt |
| `SaveSettingsHandler` (Application\Actions\SaveSettingsHandler.cs:12) replaces the whole, overwriting a toggle saved while the dialog was open (unsure) | SaveSettingsHandlerShould.KeepAToggleWhoseSaveWasRunningWhenTheDialogOpened |
| `SettingsView` (Application\Views\SettingsView.cs:42): an invalid setting outside the dialog's scope blocks saving the scoped one | SettingsViewShould.SaveTheScopedSettingWhenAnotherSavedSettingIsInvalid |

### Step 4: `end-only-the-confirmed-process`

| Possible bug | Test to add |
|---|---|
| `ProcessRegistry.Terminate` and `EndCleanly` (Infrastructure\Processes\ProcessRegistry.cs:187) act on the id alone, so a reused id ends an unrelated process | ProcessRegistryIntegrationShould.LeaveAProcessWhoseStartTimeDiffersFromTheConfirmedOneRunning |
| `WorktreeIncludeCopier` (Infrastructure\Git\WorktreeIncludeCopier.cs:48) ignores a negated pattern, so an excluded secret is copied | WorktreeIncludeCopierShould.LeaveOutAFileANegatedPatternExcludes |
| `WorktreeIncludeCopier` (:31) can write through a link out of the worktree | WorktreeIncludeCopierShould.WriteNothingThroughALinkThatLeavesTheWorktree |
| `InheritedEnvironment` (Domain\InheritedEnvironment.cs:17) drops every `CLAUDE_CODE_*`, including settings a user sets on purpose | InheritedEnvironmentShould.KeepClaudeCodeSettingsAUserSetsOnPurpose |
| `EditorChoice` (Domain\EditorChoice.cs:98): `edit.cmd.` with a trailing dot passes as a program (unverified) | EditorChoiceShould.RefuseABatchFileWithATrailingDot |

### Step 5: `survive-untidy-listings`

| Possible bug | Test to add |
|---|---|
| `SessionsViewState.ByAttention` (Application\Views\SessionsViewState.cs:56) `ToDictionary` throws on two rows with one session id, on every draw | SessionsViewShould.ListTwoRowsThatShareASessionId |
| `SessionActivity` (Application\SessionActivity.cs:18): the same | SessionActivityShould.TolerateTwoRowsWithOneSessionId |
| `StateTransitionNotifier` (Application\StateTransitionNotifier.cs:15): the same | StateTransitionNotifierShould.TolerateTwoRowsWithOneSessionId |
| `ProcessTree.Build` (Domain\ProcessTree.cs:45) recurses for ever through an unmeasured child that reuses the root's dead parent's id | ProcessTreeShould.StopAtACycleOfParentIdsThroughAnUnmeasuredChild |
| `ClaudeAgentsListing` (Infrastructure\Claude\ClaudeAgentsListing.cs:17): a `null` or wrongly typed row fails or crashes the listing | ClaudeAgentsListingShould.SkipANullOrWronglyTypedRowRatherThanFailTheListing |
| `PullRequestListingJson` (Infrastructure\PullRequests\PullRequestListingJson.cs:23): a wrongly typed property fails the whole listing | AzureDevOpsPullRequestsShould.SkipARowWithAPropertyOfTheWrongType |
| `ClaudeTranscripts` (Infrastructure\Claude\ClaudeTranscripts.cs:67) lists the projects folder outside every try | ClaudeTranscriptsShould.AnswerNoMessagesWhenTheProjectsFolderCannotBeListed |
| `RepositoryCatalogue` (Application\Launch\RepositoryCatalogue.cs:15) lists a root saved twice twice | RepositoryCatalogueShould.ListEachRepositoryOnceWhenARootIsSavedTwice |
| `RepositoryCatalogue` (:15): an unreadable root throws as the wizard opens (unsure) | RepositoryCatalogueShould.SkipARootThatCannotBeRead |

### Step 6: `handle-every-failure-a-port-throws`

| Possible bug | Test to add |
|---|---|
| `LaunchService` (Application\Launch\LaunchService.cs:26) catches git and IO failures but not `ProcessTimedOutException` | LaunchServiceShould.ReportAWorktreeAddThatRanOutOfTimeAsAFailure |
| `HereCommandRunner` (Application\Launch\HereCommandRunner.cs:19): the same reaches `cader here` as a crash | HereCommandRunnerShould.ExitOneWhenTheStartRunsOutOfTime |
| `BaseFetches` (Application\Launch\BaseFetches.cs:67): a start failure faults the task documented never to fault (unsure) | BaseFetchesShould.NeverFaultWhenGitCannotStart |
| `OriginPruner` (Application\OriginPruner.cs:33): a time-out escapes as an unobserved task every hour | OriginPrunerShould.RecordATimedOutPruneOnceAsAFailure |
| `EditorLocator` (Infrastructure\Processes\EditorLocator.cs:66): vswhere failing to start or exiting non-zero escapes | EditorLocatorShould.AnswerMissingWhenVswhereFailsOrCannotStart |
| `UiAutomationTabs` (Infrastructure\Terminal\UiAutomationTabs.cs:32) catches only `COMException` (unsure) | UiAutomationTabsShould.AnswerFalseWhenUiAutomationRefusesAWindow |

### Step 7: `say-what-was-done`

| Possible bug | Test to add |
|---|---|
| `StartSessionHandler` (Application\Actions\StartSessionHandler.cs:35): a refused tab after the job started reports failure, and a retry starts a second session | StartSessionHandlerShould.ReportTheStartedSessionWhenItsTabIsRefused |
| `RenameSessionHandler` (Application\Actions\RenameSessionHandler.cs:42): the same for a rename | RenameSessionHandlerShould.ReportTheRenameWhenTheReopenedTabIsRefused |
| `OpenTabHandler` (Application\Actions\OpenTabHandler.cs:57): a refused tab's pending registration answers NotFound for 60 seconds | OpenTabHandlerShould.OpenATabAgainAfterTheTerminalRefusedTheLastOne |
| `UpdateCheck` (Application\UpdateCheck.cs:114): a failed record write hides the release found | UpdateCheckShould.OfferAFoundReleaseWhenTheRecordCannotBeWritten |
| `ClaudeCli` (Infrastructure\Claude\ClaudeCli.cs:86): a resume failing with no output gives a blank reason | ClaudeCliShould.NameTheExitCodeWhenAResumeFailsSilently |

### Step 8: `right-pull-request-and-login-rows`

| Possible bug | Test to add |
|---|---|
| `ClaudeCli.LoginAsync` (Infrastructure\Claude\ClaudeCli.cs:48): logged out exits 1, so it reads NotRead and polls every minute | ClaudeCliShould.AnswerLoggedOutWhenAuthStatusExitsOneSayingSo |
| `GitHubPullRequests` (Infrastructure\PullRequests\GitHubPullRequests.cs:34) shows a fork's pull request on a same-named branch | GitHubPullRequestsShould.LeaveOutAPullRequestFromAFork |
| `PullRequestCatalogue` (Application\PullRequestCatalogue.cs:44): an unsafe Azure branch in a short listing says "not given to az" | PullRequestCatalogueShould.AnswerNoPullRequestForAnUnsafeAzureBranchMissingFromAShortListing |
| `PullRequestCatalogue` (:124) keeps a branch's failed lookup fifteen minutes (confirm intent with the owner) | PullRequestCatalogueShould.LookUpAFailedBranchAgainAfterThreeMinutes |

### Step 9: `right-state-after-races-and-clocks`

| Possible bug | Test to add |
|---|---|
| `Announcements.Take` (Application\Announcements.cs:18) can lose an announcement made mid-take | AnnouncementsShould.LoseNoAnnouncementMadeWhileTaking |
| `RunningLoads` (Application\RunningLoads.cs:54): an unreserved reload takes over a reservation, so two scans run | RunningLoadsShould.KeepAReservationThatAnUnreservedLoadStartedPast |
| `UpdateCheckRule` (Domain\UpdateCheckRule.cs:10): a last check recorded in the future stops the daily check | UpdateCheckRuleShould.CheckWhenTheClockMovedBackSinceTheLastCheck |
| `EditorLocator` (Infrastructure\Processes\EditorLocator.cs:52) ranks Rider by path, not version | EditorLocatorShould.ChooseTheNewestRiderByVersionWhateverItsInstallPlace |
| `GitCli` (Infrastructure\Git\GitCli.cs:282) places a submodule's session in `.git\modules` | GitCliWorktreesShould.LocateTheCheckoutOfASubmodule |

### Step 10: `dialogs-show-the-whole-question`

| Possible bug | Test to add |
|---|---|
| `Confirm` (Tui\Confirm.cs:48) sets the first button default, but `AddButton` makes the last the default | ConfirmShould.MakeTheFirstButtonTheDefault |
| `Confirm` (:34) cuts a line over 104 characters | ConfirmShould.ShowEveryCharacterOfALongLine |
| `NameDialog` (Tui\NameDialog.cs:34) cuts the prompt for a name over 22 characters | NameDialogShould.ShowTheWholePromptForALongSessionName |
| `TypedConfirmationDialog` (Tui\TypedConfirmationDialog.cs:40) cuts the force warning for a long repository and branch | ConfirmShould.ShowTheWholeForceWarningForALongRepositoryAndBranch |
| `StatusLayout` (Application\Views\StatusLayout.cs:43) keeps a line break inside a one-row label | StatusLayoutShould.BreakAtALineBreakInTheWords |
| `TableScroll` (Tui\TableScroll.cs:28) can let the selection leave the screen when rows arrive above (unsure; may be intended) | TableScrollShould.KeepTheSelectedRowOnScreenWhenRowsArriveAboveIt |

### Step 11: `handle-peoples-text`

| Possible bug | Test to add |
|---|---|
| `TextFit` (Domain\TextFit.cs:20, :45) cuts a surrogate pair in half | TextFitShould.NeverCutACharacterOutsideTheBasicPlaneInHalf |
| `DetailLayout` (Application\Detail\DetailLayout.cs:50): the same | DetailLayoutShould.CutATextWithoutSplittingASurrogatePair |
| `WorktreeSlug` (Domain\WorktreeSlug.cs:36) has no length limit, so paths pass 260 characters | WorktreeSlugShould.LimitTheSlugsLength |
| `WorktreeSlug` (:36) can give a Windows device name as the branch (unverified) | WorktreeSlugShould.NeverGiveAWindowsDeviceNameAsTheBranch |
| `HereCommand` (Application\Launch\HereCommand.cs:27) at a drive root has a blank default name | HereCommandShould.NameASessionStartedAtADriveRoot |
| `WordingOfDetail` (Application\WordingOfDetail.cs:205) shows "… N more" with no label when no commit is listed | WordingOfDetailShould.LabelTheMoreLineWhenNoCommitIsListed |
| `Started` (Application\Diagnostics\Started.cs:11) reads a prerelease Claude Code version as unknown (unverified) | StartedShould.CarryTheReleasePartOfAPrereleaseVersion |
| `ProcessTimedOutException` (Ports\ProcessTimedOutException.cs:14) formats seconds in the current culture | ProcessTimedOutExceptionShould.SayTheSecondsInTheInvariantCulture |

### Step 12: `diagnostics-name-and-fit`

| Possible bug | Test to add |
|---|---|
| `CodeName.Unmangled` (Application\Diagnostics\CodeName.cs:47) names an async lambda `Type.<Method` | CodeNameShould.NameAnAsyncLambdaByTheMethodItWasWrittenIn |
| `ProblemReports` (Application\Reporting\ProblemReports.cs:56) zips two snapshots of live counts | ProblemReportsShould.BandEachCountLineByItsOwnExitCode |
| `ProblemReport.FitWithin` (Application\Reporting\ProblemReport.cs:44) can return an address over the limit | ProblemReportShould.StayWithinTheAddressLimitWhenTheCrashLineAloneIsTooLong |

### Found later

Bugs a tidying step's new test exposes, with the test that shows each; the owner decides whether they become a step.

- **Step 13, `PullRequests`:** of two open pull requests for one branch, the host's list order decides which shows, not the newest (`PullRequestsShould.ShowTheNewestOfTwoOpenPullRequests`: an older then a newer open one gives the older).
- **Step 13, `ProgramLabel`:** an unlisted option's value becomes the label (`uvx -w northwind-extras northwind-mcp` labels `northwind-extras`), and a runner named by path (`C:\Tools\uvx.exe mcp-grafana@latest`) is not found (`ProgramLabelShould.NameThePackageAPackageRunnerStarts` rows).
- **Step 13, `ReleaseVersion`:** a prerelease holding characters semver forbids (`1.0.0-rc 1`, `1.0.0-rc_1`) is accepted (`ReleaseVersionShould.RefuseAPrereleaseWithCharactersSemverForbids`).
- **Step 13, `NewestRelease`:** blank recorded text reads as `Unreadable("")`, shown as "newest " (`NewestReleaseShould.ReadBlankRecordedTextAsNone`; the review already knew it).
- **Step 13, `TabColourSelection`:** a registration whose hex is in lower case (`#e74856`) does not count Red as in use, so Red is given out again (`TabColourSelectionShould.CountAColourInUseWhateverTheCaseOfItsHex`).
- **Step 14, `AccountCatalogue`:** a rename to a label another remembered account holds is accepted, so two accounts can share a label when the Config tab's rows were out of date (`AccountCatalogueShould.RefuseALabelAnotherAccountHolds`).
- **Step 14, `NotesFit`:** no lines at all throws (`lines.Max` on an empty list); no caller is known to pass none (`NotesFitShould.FitATitleWithNoLines`).
- **Step 14, `ClaudeVersionWatch`:** a read that throws leaves the version "being read" for good and makes the start-up wait throw (`ClaudeVersionWatchShould.AnswerUnknownWhenTheReadThrows`).
- **Step 14, `ChangeFilter`, unverified:** a job's folder deleted as a whole (`claude rm`) rescans nothing; whether Windows also reports its `state.json` is unchecked, so no test was written.
- **Step 15, `SolutionFinder`:** a folder it cannot read throws `UnauthorizedAccessException` out of `s` (the real `Folders.FilesIn` does; `FakeFolders` now does too) rather than finding no solution (`SolutionFinderShould.FindNoSolutionInAFolderItCannotRead`).
- **Step 15, `WhatsNewOnStart`:** when the last run cannot be written, the start throws and the "updated to" announcement is lost (`WhatsNewOnStartShould.AnnounceTheUpdateWhenTheLastRunCannotBeWritten`).
- **Step 15, owner decisions:** whether a screen that throws should still clear its tab's label (`ScreenLoop`); whether a free local `main` should be a branch row when origin has no HEAD, and whether a worktree row's unpushed commits inside its merged head should count (`WorktreeInventory`).
- **Step 13, `SessionName`, an owner decision:** a name holding a control character (ESC, a line break) passes all three doors, unlike `SessionDescription` and `AccountLabel`; say whether the table and the tab title should get it, and a test follows.

## Clearing and compacting the context

What Claude Code does ([context window](https://code.claude.com/docs/en/context-window), [costs](https://code.claude.com/docs/en/costs)): after a compaction `CLAUDE.md` and the memory index are read again, and a path-scoped rule is lost until a file it matches is read again; `/compact` takes focus instructions; compacting a large context is itself a large request; `/clear` costs nothing.

### Between steps: `/clear`, never `/compact`

Each step starts in a fresh session (or after `/clear`) with the model and effort its line names. Nothing carries over: the next step needs only this file, its change folder and the code. Changing model mid-session throws away the prompt cache, so a fresh session is also the cheap moment to change it.

### Within a step

- **Bug steps (1 to 12):** compact only after a row is green and committed, and only when at least three rows remain. A step of three to five rows normally needs none.
- **Tidying steps (13 to 22):** compact once, after the Q rows are done and before the missed cases, if the context is past about 100,000 tokens.
- **Never** when the context is under about 100,000 tokens or fewer than about ten turns remain: the compaction would cost more than it saves.

### What makes a boundary safe

All four hold, or do not compact:

1. The tests are green and the work is committed, so `git log` and `git diff` hold it exactly.
2. Finished rows are ticked in `tasks.md`, each with a note of what was found (fixed, dropped as not a bug, or unverified).
3. Every decision not in the code is in `design.md`.
4. Nothing is half-diagnosed: never between a red test and its green, while a failure is unexplained, or before a check's result has been read.

Afterwards, before editing: read `tasks.md`, run `git status` and `git log --oneline -5`, and read one file of the area so its rules load again.

### The focus instruction

```
/compact Step N, <change>. Keep: the next row and task number, the decisions not yet in design.md, rows found not to be bugs and why, and any failing test with its message. Drop: file contents, test output that passed, searches, and everything about finished rows.
```

### Spending less before compacting is needed

- **Read by part:** a step's rows from this file, not the whole review report; for a tidying step, only its pass's section of the report; one method with a line range, never `CHANGELOG.md` or `openspec\changes\archive`.
- **Quiet commands:** `dotnet build -c Debug -v q --nologo`, the Core tests alone while coding and the whole solution once per step; keep only failures (`Select-String 'failed|error'`).
- **No subagents** for a step: each spawn starts cold and reads the code again.
- **Never trade checking for tokens:** the pre-pull-request checks below always run in full, after the last compaction.

## Rules for each pull request

- **One at a time:** the next step starts only once the one before builds, passes its tests, is formatted and passes `openspec validate --strict`. The stack stops at the first failure and at each checkpoint.
- **Stacked:** each pull request targets the step before's branch and says "Stacked on #N". Review fixes go on the branch they belong to, then one rebase pass at the end.
- **Version and changelog:** each bug step raises `Version` as its line says (one above the step before if `main` has moved) and adds its CHANGELOG line with its pull request's number. Tidying steps raise nothing.
- **Description:** Why, Benefit, What changed, with each row's outcome (fixed, not a bug, unverified) and anything the owner should try.
- **Unused code** a step leaves behind goes in the same pull request, with its tests.
- **Checks:** `dotnet build -c Debug`; `dotnet test -c Debug --no-build` at the solution; `dotnet format --verify-no-changes`; `Invoke-Pester test\Scripts`; `Assert-ClaudeContextBudget.ps1`; `openspec validate --changes --strict`; `/review-test-quality` on the tests the step touched.
- **Never** run `install.ps1` for real, read or write the real `config.json`, Terminal's `settings.json` or `~\.claude\settings.json`, or start `cader`.
- **Archive:** each pull request archives its change.
