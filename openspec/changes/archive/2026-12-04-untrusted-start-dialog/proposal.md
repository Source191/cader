# Proposal

## Why

Since 0.25.0 a start Claude Code refuses because the repository is not trusted yet says so on the red status line only. In use it is easy to miss, it names the new worktree's folder (which Cader made and the person never chose) rather than the repository Claude Code trusts, and "then press n" does not say that n is pressed back in Cader after trusting it elsewhere. This is the smallest change that makes the refusal hard to miss and says exactly where to go and how to come back, released on its own as 0.25.1 ahead of `show-untrusted-repositories` and `trust-from-the-wizard`.

**Implement with:** Opus 5.5 at medium effort: one confirmation dialog, one effect and handler, and wording, on patterns that exist.

## What Changes

- **A dialog for an untrusted start:** when a start from the wizard is refused because the repository is not trusted, and Cader's screen is in front, a Not trusted yet dialog opens. It names the session and the repository, gives the repository's full path, and lists the three steps: open a tab there and run `claude`, accept the trust prompt and exit Claude Code, come back to Cader and press n.
- **Open a tab there:** the dialog's first button opens a Claude Code tab in the repository for its trust prompt, telling the person to come back to Cader and press n; Close (Esc) leaves it.
- **The status line names the repository:** the red line still follows, naming the repository rather than the worktree folder and ending "then press n in Cader".

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `session-launch`: an untrusted start is shown in a dialog that can open a tab to trust the repository.

## Out of scope

- Marking untrusted repositories in the wizard before a start (`show-untrusted-repositories`) and trusting from the wizard (`trust-from-the-wizard`).
- `cader here`, which reports on the command line.
- Starting the session again by itself once trust is accepted.

## Impact

- **Implement with:** Opus 5.5 at medium effort.
- `StartSessionOutcome.NotTrusted` (the session's name and the repository), `DialogEffects` (the dialog after the start), a new `OpenTrustTab` effect and `OpenTrustTabHandler`, `TabScripts.Trust`, `Wording`, `DialogName`, the user guide, version 0.25.1.
