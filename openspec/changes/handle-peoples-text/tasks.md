# Tasks

**Implement with:** Sonnet 5.5 at medium effort.

- [ ] 1.1 Red: `TextFitShould.NeverCutACharacterOutsideTheBasicPlaneInHalf` and `...AtTheEnd`. Green: `Start` and `End`.
- [ ] 1.2 Red: `DetailLayoutShould.CutATextWithoutSplittingASurrogatePair`. Green: cut through `TextFit.CutEnd`.
- [ ] 1.3 Red: `WorktreeSlugShould.LimitTheSlugsLength`. Green: 40 characters.
- [ ] 1.4 Red: `WorktreeSlugShould.NeverGiveAWindowsDeviceNameAsTheBranch`. Green: `-session`; verify git's refusal and record it.
- [ ] 1.5 Red: `HereCommandShould.NameASessionStartedAtADriveRoot`. Green: `D drive`.
- [ ] 1.6 Red: `WordingOfDetailShould.LabelTheMoreLineWhenNoCommitIsListed`. Green: the label on the first line.
- [ ] 1.7 Red: `StartedShould.CarryTheReleasePartOfAPrereleaseVersion`. Green: `ClaudeVersion` reads the release part.
- [ ] 1.8 `ProcessTimedOutExceptionShould.SayTheSecondsInTheInvariantCulture`: confirm.
- [ ] 2.1 `Version` 0.27.0-preview.13 and a Fixed line in `CHANGELOG.md` ending with the pull request number.
- [ ] 2.2 The checks in "Rules for each pull request" and `/review-test-quality` on the touched tests.
- [ ] 2.3 Archive the change and tick step 11 in `openspec\implementation-plan.md`.
