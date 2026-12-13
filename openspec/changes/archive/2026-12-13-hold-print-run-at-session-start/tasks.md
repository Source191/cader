# Tasks

**Implement with:** Opus at low effort: one hook event in a contract test and the facts that describe it.

## 1. Hold the run at SessionStart

- [x] 1.1 Red: probe the SessionEnd hold by hand against CLI 2.1.346 (Claude Code variables cleared, a listing about every 2 s) and confirm the run leaves the listing long before it exits (done: listed only from 3.1 s to 5.2 s, exit 1 at 27.8 s; the fact failed once more on this machine)
- [x] 1.2 Probe a SessionStart hook with the same 20 s sleep and confirm the run stays listed until the hook ends and still exits 1 on its missing input (done: listed by every listing from 4.0 s to 26.5 s, exit 1 at 28.3 s on "Input must be provided")
- [x] 1.3 Green: move `HoldOpenSettings` to SessionStart, correct the summaries, and run `ListAPromptlessPrintRunAsAnAutomatedRun` five times in a row locally (done: five passes, about 27 s each)

## 2. Correct the facts

- [x] 2.1 Update the "Holding one open" bullet in `.claude\rules\checks.md`; verify `Assert-ClaudeContextBudget.ps1` passes (done: the rule was at its 12,288 bytes, so the bullet states the SessionStart hold alone and the "Automated runs" bullet says "own hooks"; the SessionEnd history is in the test summary and the evidence; the budget check passes)
- [x] 2.2 Record both probes in `docs\verified-facts\checks.md` and the outcome in `docs\verified-facts\claude-code.md` (done)

## Workflow follow-up

- Archive the change in the pull request that completes it; the pull request closes #480. The owner checks the next nightly passes the fact.
