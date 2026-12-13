# Proposal

## Why

The nightly Claude Code contract check has failed since CLI 2.1.337 (issue #453), because `claude --help` now offers a command and an option that `claude-help.txt` does not list. Nothing was removed and Cader never reads `--help`, so the console works as before, but while the check stays red a real break in a later CLI would land on the same issue unnoticed.

## What Changes

- Accept the new help surface into `test\Source191.Cader.Infrastructure.Tests\Contract\Snapshots\claude-help.txt`: the `accept-program` command (2.1.337, lets Claude Code run a moved or newly installed program such as git) and the `--allow-account-switch` option (2.1.341, lets a `--print` resume continue a session started under another account).
- Re-check the CLI facts in `.claude\rules\claude-code.md` against CLI 2.1.346 with the contract tests and move its heading's date and version. Record the two new entries, and why Cader uses neither, in `docs\verified-facts\claude-code.md` only: the rule has no room under the context budget, and no rule depends on them.
- No behaviour changes: Cader does not use either new entry.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

None: `skip_specs: true`, as no requirement changes.

## Out of scope

- Using `accept-program` or `--allow-account-switch` in Cader.
- Guarding rename, resume-all and adopt for a session owned by an account that is not logged in, and any other work on multiple Claude accounts beyond naming a session's owner (a separate issue).

## Impact

- **Files:** the help snapshot, `.claude\rules\claude-code.md`, `docs\verified-facts\claude-code.md`. Nothing under `src\`, so no version bump, changelog line or release.
- **Closes:** issue #453.
- **Implement with:** Opus at low effort: a snapshot and documentation change that the contract tests check.
