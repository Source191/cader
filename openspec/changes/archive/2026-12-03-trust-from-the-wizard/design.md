# Design

## Context

0.24.0 to 0.24.3 opened a trust tab after a refused start (`TabScripts.Trust`), removed by `drop-opening-prompt`. This change opens one before the start, from the wizard, once `show-untrusted-repositories` can say which choices need it.

## Goals / Non-Goals

**Goals:**
- Trust a repository without leaving the wizard or losing what was typed.

**Non-Goals:**
- Starting a session from the trust tab.

## Decisions

- **A wizard effect:** F7 answers `WizardEffect.OpenTrustTab(folder)`, which the dialog runs unawaited as it does the early fetch, so the wizard stays open.
- **The tab's script:** a cyan message and `claude`, with the folder name quoted; `claude /exit` instead only if the owner's 0.24.2 check showed Claude Code runs `/exit` after the trust prompt.
- **Reading trust again:** the wizard re-reads the trust records on a short timer while a tab it opened is pending, or when the selection moves, whichever `show-untrusted-repositories` settles.

## Open Questions

- Does Claude Code run `/exit` given as the opening prompt once trust is accepted (the owed 0.24.2 check)? If not, the tab runs plain `claude` and says to exit it.

## Risks / Trade-offs

- [Focus moves to the new tab] → the person returns to Cader's tab by hand; the wizard is still open.
