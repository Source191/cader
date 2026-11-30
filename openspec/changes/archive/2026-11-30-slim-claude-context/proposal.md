# Proposal

## Why

`CLAUDE.md` is 11.8 KB (about 2,950 tokens) in every session, and the rules add to it by file: measured over the repository on 30 November 2026, reading a source file loads 14.3 KB of rules on average and up to 47 KB (about 12,000 tokens) for `TableBody.cs`. #385 gave each file a budget, but nothing limits what one read loads, and two rules match most of the code: `effects-and-views.md` 243 of 702 source files and `console-screen.md` 207.

**Implement with:** Opus 5.5 at high effort: the saving is worthless if a rule someone needs no longer loads, so each cut is a judgement.

## What Changes

- **`CLAUDE.md` to about 7.5 KB:** what a rule or an analyser already says is cut to its name; release and one-off commands move to the rule or guide that owns them.
- **Rules split where their readers differ:** the console's dialogs, the Config tab, Terminal.Gui's drawing apart from its input and dialogs.
- **Paths narrowed** to the files a rule is about: a record of one line in `Views` needs no layout rule.
- **Text tightened:** dates, versions and change numbers that are evidence move to `docs\verified-facts`; a fact said in two rules keeps one home.
- **A budget for what one read loads:** `Assert-ClaudeContextBudget.ps1` also matches every tracked file against the rules' paths and fails when one loads more than 28 KB, or when the average over `src` passes 9 KB.
- **The figures before and after** go in the pull request.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

None (`skip_specs`).

## Out of scope

- The generated OpenSpec skills and commands.
- The owner's private `~\.claude` files and the memory index (8.6 KB, also in every session), which the owner may want trimmed separately.
- Deleting a fact: each stays in a rule or in its evidence.
- Multiple Claude accounts beyond naming a session's owner, a later change.

## Impact

- `CLAUDE.md`, `.claude\rules\*`, `docs\verified-facts\*`, `Assert-ClaudeContextBudget.ps1` and its tests, CONTRIBUTING's sentence on the budget; `openspec\config.yaml` where it repeats them or says winget alone installs Cader. No version raise.
