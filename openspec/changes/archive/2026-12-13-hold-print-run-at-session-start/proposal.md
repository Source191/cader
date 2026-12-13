# Proposal

## Why

`ClaudeContractShould.ListAPromptlessPrintRunAsAnAutomatedRun` fails on the owner's machine against CLI 2.1.346 while the nightly passes it (issue #480). The SessionEnd hook that holds the prompt-less `claude -p` open no longer keeps it listed: the run leaves `claude agents --json` at about 5 s, before its hooks run, and the process lives on in the hook until about 28 s. The fact passes only when a listing lands in a window of about 2 s, so the nightly can go red for a timing reason and hide a real break on the `claude-cli` issue.

## What Changes

- Hold the run open with a SessionStart hook instead of a SessionEnd one. Probed on 13 December 2026, CLI 2.1.346: with the same 20 s sleep at SessionStart the run was listed as an automated run at every listing from about 4 s to about 26 s and exited 1 at about 28 s, failing on its missing input as before. The run still has no prompt, so it can never reach the model, whatever the hook does.
- Correct the test's summaries, the "Holding one open" bullet in `.claude\rules\checks.md` and the evidence in `docs\verified-facts\checks.md` and `docs\verified-facts\claude-code.md`.
- No behaviour changes: Cader only counts automated runs, and a shorter listing just leaves the count sooner.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

None: `skip_specs: true`, as no requirement changes.

## Impact

- **Files:** `test\Source191.Cader.Infrastructure.Tests\Contract\ClaudeContractShould.cs`, `.claude\rules\checks.md`, `docs\verified-facts\checks.md`, `docs\verified-facts\claude-code.md`. Nothing under `src\`, so no version bump, changelog line or release.
- **Closes:** issue #480.
- **Implement with:** Opus at low effort: one hook event in a contract test and the facts that describe it.
