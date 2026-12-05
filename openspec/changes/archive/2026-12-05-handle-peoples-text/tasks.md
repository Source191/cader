# Tasks

**Implement with:** Sonnet 5.5 at medium effort.

- [x] 1.1 Red: `TextFitShould.NeverCutACharacterOutsideTheBasicPlaneInHalf` and `...AtTheEnd`. Green: `Start` and `End`. (confirmed; fixed.)
- [x] 1.2 Red: `DetailLayoutShould.CutATextWithoutSplittingASurrogatePair`. Green: cut through `TextFit.CutEnd`. (confirmed; fixed.)
- [x] 1.3 Red: `WorktreeSlugShould.LimitTheSlugsLength`. Green: 40 characters. (confirmed; fixed.)
- [x] 1.4 Red: `WorktreeSlugShould.NeverGiveAWindowsDeviceNameAsTheBranch`. Green: `-session`; verify git's refusal and record it. (confirmed and verified against git 2.56.1.windows.2; fixed.)
- [x] 1.5 Red: `HereCommandShould.NameASessionStartedAtADriveRoot`. Green: `D drive`. (confirmed: refused for want of a name; fixed.)
- [x] 1.6 Red: `WordingOfDetailShould.LabelTheMoreLineWhenNoCommitIsListed`. Green: the label on the first line. (confirmed; fixed.)
- [x] 1.7 Red: `StartedShould.CarryTheReleasePartOfAPrereleaseVersion`. Green: `ClaudeVersion` reads the release part. (confirmed; fixed; whether Claude Code prints prereleases is unverified.)
- [x] 1.8 `ProcessTimedOutExceptionShould.SayTheSecondsInTheInvariantCulture`: confirm. (dropped: the tool runs in invariant globalisation mode, so `de-DE` cannot even be made current; not committed.)
- [x] 2.1 `Version` 0.27.0-preview.13 and a Fixed line in `CHANGELOG.md` ending with the pull request number. (0.27.0-preview.13, #464.)
- [x] 2.2 The checks in "Rules for each pull request" and `/review-test-quality` on the touched tests. (all passed.)
- [x] 2.3 Archive the change and tick step 11 in `openspec\implementation-plan.md`. (archived in #464.)
