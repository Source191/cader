# Tasks

**Implement with:** Claude Opus 5.5 (`claude-opus-5-5`) at low effort.

Each fact is red against its mutant: apply the issue's replacement by hand, see the fact fail, revert. Commit per fact.

## 1. Facts

- [x] 1.1 A line indented past half the box hangs its later lines at half (`HangingWrap` line 21, `room * 2`).
- [x] 1.2 A line indented half the box plus one cuts its long word at the width on the first line (`HangingWrap` line 46, `space >= indent`).
- [x] 1.3 The dialog is as wide as its longest line among shorter ones (`NotesFit` line 17, `lines.Min`).

## 2. Check

- [x] 2.1 Stryker scoped to the two files: every listed mutant Killed (35 killed, none survived, 100 %).
- [x] 2.2 `dotnet build -c Debug`, `dotnet test -c Debug --no-build` at the solution and `dotnet format --verify-no-changes` pass (5,045 tests, none failed).

## Workflow follow-up

- Archive the change in the same pull request (`/opsx:archive`) and verify that `openspec validate --all --strict` passes.
- Open the pull request with Why, Benefit and What changed, saying it closes #429.
