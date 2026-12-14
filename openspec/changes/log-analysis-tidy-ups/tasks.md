# Tasks

**Implement with:** Sonnet at medium effort; three comment deletions and one source convention test.

## 1. One summary per member

- [ ] 1.1 `SourceConventionsShould.GiveEachMemberOneSummary`: fails (red) naming `PullRequestCatalogue.cs:269`, `Wording.cs:111` and `Wording.cs:396`.
- [ ] 1.2 Delete the stray first summary of each (`BranchAnswer` keeps "A branch's own answer ...", `IsToday` keeps "Whether a moment falls on the same local date ...", `WizardListRows` keeps "The list's rows as shown ..."); the fact passes and `dotnet build -c Debug` stays warning-free.

## 2. Release

- [ ] 2.1 Raise `Version` to the next free 0.27.0 preview and add the `CHANGELOG.md` line ending with the pull request's number; `dotnet test test\Source191.Cader.Core.Tests -c Debug --no-build` and `dotnet format --verify-no-changes` pass.

## Workflow follow-up

- One-off owner step in the pull request: `Remove-Item "$env:LOCALAPPDATA\Cader\launch-drafts" -Recurse` once no Cader older than 0.25.0 is in use.
- Archive the change in the pull request that completes it.
