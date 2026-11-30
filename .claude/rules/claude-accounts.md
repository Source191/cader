---
paths:
  - "**/*Account*.cs"
  - "**/ClaudeCli.cs"
  - "**/ClaudeCliShould.cs"
  - "**/ClaudeTranscripts*.cs"
  - "**/ITranscripts.cs"
  - "**/InheritedEnvironment*.cs"
  - "test/Source191.Cader.Infrastructure.Tests/Contract/**"
---

# Claude Code accounts

How a login and a session's owner are read. The evidence is in `docs\verified-facts\claude-code.md`.

## Accounts (checked 18 November 2026, CLI 2.1.327, field names only)

- **`claude auth status --json`** (about 1.2 s) answers `loggedIn`, `authMethod`, `apiProvider`, `email`, `orgId`, `orgName`, `subscriptionType`, `planTier`, `configDirectory`, `projectsDirectory`, `loginExpiresAt` and a few flags, with no account id. It exits 0 only when `loggedIn` is true and 1 otherwise, printing the JSON either way.
- **Session owners:** from CLI 2.1.325 a transcript carries `{"type":"session-owner","accountUuid":…,"organizationUuid":…,"sessionId":…}`, usually early and repeated; none seen names two owners. `ClaudeTranscripts.OwnerOf` reads only the first such line's `organizationUuid`, and `AccountCatalogue` matches it to `orgId`, so two seats in one organisation share a label.
- **No transcript yet:** a `--bg` session with no prompt wrote no transcript in its first eight seconds, so the contract fact `ReadTheLoginFromAuthStatus` checks `auth status` alone (an owner line would need a model call).
- **A token login:** with an unverified `CLAUDE_CODE_OAUTH_TOKEN` it answers `loggedIn: true`, `authMethod: oauth_token`, no `email` or `orgId`, exit 0. Cader's children never see that variable (`InheritedEnvironment` drops every `CLAUDE_CODE_*`), so on the contract runner the fact reads the logged-out answer (issue #338).
