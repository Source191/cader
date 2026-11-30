# Implementation plan: the refinements as one stack

Nine OpenSpec changes, built as one stack of pull requests, bottom first. Each change has one pull request: opened as a draft holding its proposal, then carrying its implementation and its archive. This file is the order, the checkpoints, when to clear or compact the context, and the rules.

- **A step's box:** ticked in that step's own pull request once it is implemented and archived.
- **A checkpoint's box:** ticked when the owner says carry on.
- **When the stack is done:** the last step's pull request deletes this file.

## Order

- [x] **Step 0:** this plan. OpenSpec only, no version raise.
- [x] **Step 1:** `one-install-script`. Opus 5.5, high. 0.22.0-preview.76.
- [ ] **Step 2:** `two-installs`. Opus 5.5, high. 0.22.0-preview.77.
- [ ] **Step 3:** `tidy-changelog`. Opus 5.5, medium. 0.22.0, the stable release.
- [ ] **Checkpoint A:** the owner merges steps 1 to 3 (merging step 3 publishes 0.22.0, so the README's one-liner answers) and tries install, update and uninstall on a clean account.
- [ ] **Step 4:** `optional-pull-request-tools`. Sonnet 5.5, high. 0.23.0-preview.1.
- [ ] **Step 5:** `refresh-times`. Sonnet 5.5, medium. 0.23.0-preview.2.
- [ ] **Step 6:** `reset-and-confirm-settings`. Opus 5.5, high. 0.23.0-preview.3.
- [ ] **Step 7:** `f5-on-the-key-bar`. Sonnet 5.5, medium. 0.23.0-preview.4.
- [ ] **Checkpoint B:** the owner tries the Config dialogs and the key bar; agents never press a saving key against the real `config.json`.
- [ ] **Step 8:** `session-descriptions`. Opus 5.5, high. 0.23.0-preview.5.
- [ ] **Step 9:** `slim-claude-context`. Opus 5.5, high. No version raise.

## Why this order

- **The install first:** 0.21.1 carries no scripts, so the README's one-liner answers 404 until a stable release does.
- **The changelog last before that release,** so 0.22.0's notes are the tidied ones.
- **`refresh-times` before `reset-and-confirm-settings`,** which words its warning from those values.
- **`reset-and-confirm-settings` before `f5-on-the-key-bar`,** as both change the Config key bar.
- **`slim-claude-context` last:** it edits every rule the earlier steps touch.

## Clearing and compacting the context

What Claude Code does ([context window](https://code.claude.com/docs/en/context-window), [costs](https://code.claude.com/docs/en/costs), read 30 November 2026): after a compaction `CLAUDE.md` and the memory index are read again, and a path-scoped rule is lost until a file it matches is read again; `/compact` takes focus instructions; compacting a large context is itself a large request; `/clear` costs nothing.

### Between steps: `/clear`, never `/compact`

Each step starts in a fresh session (or after `/clear`) with the model and effort its line names. Nothing is carried over in the conversation: the next step needs only this file, its change folder and the code. Changing model mid-session throws away the prompt cache, so a fresh session is also the cheap moment to change it.

### Within a step: compact only where the table says

| Step | Compact after | Keep in the focus instruction |
| --- | --- | --- |
| 1 | Task group 2, if group 3 and 4 are still to do | the parameter sets, the function names the tests mock |
| 2 | Task group 2: PowerShell ends and C# begins | the copies found and how each is removed, the delta names |
| 3 | Nowhere: two files | |
| 4 | Task group 2: adapters end and wording begins | the port's shape, the two package ids |
| 5 | Nowhere: many small edits, one short conversation | |
| 6 | Task group 2: settings file and reducers end, dialogs begin | the effect and input names, the wording keys |
| 7 | Nowhere | |
| 8 | Task groups 2 and 4 | the port, the null object's name, the wizard's layout offsets |
| 9 | After each rule file pair is finished | the size table, the glob changes made |

Skip a row's compaction when the context is under about 100,000 tokens, or when fewer than about ten turns of the step remain: the compaction would cost more than it saves.

### What makes a boundary safe

All four hold, or do not compact:

1. The tests are green and the work is committed, so `git log` and `git diff` hold it exactly.
2. Finished tasks are ticked in `tasks.md`, each with a short note of anything done differently.
3. Every decision that is not in the code is in `design.md` (or `proposal.md` when there is none).
4. Nothing is half-diagnosed: never compact between a red test and its green, while a failure is unexplained, or before a check's result has been read.

Afterwards, before editing: read `tasks.md`, run `git status` and `git log --oneline -5`, and read one file of the area so its rules load again.

### The focus instruction

```
/compact Step N, <change>. Keep: the next task number, the decisions not yet in design.md, the names listed in implementation-plan.md for this step, and any failing test with its message. Drop: file contents, test output that passed, searches, and everything about finished tasks.
```

### Spending less before compacting is needed

- **Read by part:** one requirement with `openspec show <spec> --type spec`, one method with a line range, never `CHANGELOG.md`, a whole spec or `openspec\changes\archive`.
- **Quiet commands:** `dotnet build -c Debug -v q --nologo`, the Core tests alone while coding and the whole solution once per task group; keep only failures (`Select-String 'failed|error'`).
- **Rules cost:** reading `src\Source191.Cader.Tui\TableBody.cs` loads four rules, 47 KB. Read files that load several rules once, together, late.
- **Never trade checking for tokens:** the pre-pull-request checks below always run in full, after the last compaction.

## Rules for each pull request

- **One at a time:** the next step starts only once the one before builds, passes its tests, is formatted and passes `openspec validate --strict`. The stack stops at the first failure and at each checkpoint.
- **Stacked:** each pull request targets the step before's branch and says "Stacked on #N". Review fixes go on the branch they belong to, then one rebase pass at the end.
- **Version and changelog:** each step raises `Version` as its line says and adds its CHANGELOG line with its pull request's number.
- **Unused code** a step leaves behind goes in the same pull request, with its tests.
- **Checks:** `dotnet build -c Debug`; `dotnet test -c Debug --no-build` at the solution; `dotnet format --verify-no-changes`; `Invoke-Pester test\Scripts`; `Assert-ClaudeContextBudget.ps1`; `openspec validate --changes --strict`.
- **Never** run `install.ps1` for real, read or write the real `config.json`, or start `cader`.
- **Archive:** each pull request archives its change.
- **Dependabot:** hold its merges while the stack is open.
