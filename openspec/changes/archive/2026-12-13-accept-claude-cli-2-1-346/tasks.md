# Tasks

**Implement with:** Opus at low effort: a snapshot and documentation change that the contract tests check.

## 1. Accept the help surface

- [x] 1.1 Run the contract tests against CLI 2.1.346 (`$env:CADER_CLAUDE_CONTRACT = 1`, Claude Code variables cleared, `--filter-trait "Category=ClaudeContract"`) and confirm `ClaudeHelpSurfaceShould.MatchTheSnapshot("claude-help.txt")` fails naming only `--allow-account-switch` and `accept-program`, with nothing removed (done: exactly those two, removed empty; `ListAPromptlessPrintRunAsAnAutomatedRun` also failed on this machine, a separate timing problem the nightly does not see, raised as #480)
- [x] 1.2 Copy `claude-help.received.txt` over `Contract\Snapshots\claude-help.txt` and verify the contract tests all pass (done: both help snapshots and the other seven facts pass; the print-run fact still fails locally, as in 1.1, #480)

## 2. Re-check the CLI facts

- [x] 2.1 Move `.claude\rules\claude-code.md`'s heading to 13 December 2026, CLI 2.1.346, and add one dated bullet each for `accept-program` and `--allow-account-switch`; verify `Assert-ClaudeContextBudget.ps1` passes (done: heading moved; the bullets went to the evidence file only, because `TabScriptsShould.cs` had 4 bytes of rules budget left; the budget check passes)
- [x] 2.2 Record the evidence (the contract run, both help texts, `claude accept-program` answering "Nothing to accept.") in `docs\verified-facts\claude-code.md` (done: "Help surface of 2.1.346")

## Workflow follow-up

- Archive the change in the pull request that completes it; the pull request closes #453.
