# Proposal

## Why

Once the wizard marks a repository Claude Code does not trust yet (`show-untrusted-repositories`), the person still has to leave Cader, open a tab in that folder and run `claude` to trust it. A key in the wizard can open that tab for them before anything is typed, so nothing is lost and no session waits on it.

**Implement with:** Opus 5.5 at medium effort: one key, one tab script and its wording, on patterns that exist.

This is the third of three changes: it needs `show-untrusted-repositories`.

## What Changes

- **A trust key in the wizard:** with a marked choice selected, Trust in Claude Code (F7) opens a Claude Code tab in that folder for its trust prompt; the wizard stays open with what was typed.
- **The tab only trusts:** it says to accept the trust prompt and return to Cader, and starts no session; nothing typed in the wizard is in its script.
- **The mark follows:** the wizard reads trust again after F7, so the mark goes once trust is accepted.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `session-launch`: the wizard can open a tab to trust a marked repository.

## Out of scope

- Starting the session from the trust tab, or keeping anything typed on disc (removed by `drop-opening-prompt`).
- A trust key outside the wizard.
- Multiple Claude accounts beyond naming a session's owner.

## Impact

- **Implement with:** Opus 5.5 at medium effort.
- `TabScripts` (a trust tab, every value through `PowerShellScript.Quote`), `WizardInput`, `WizardView`, `WizardEffect`, `LaunchWizardDialog`, `Wording`, the user guide.
