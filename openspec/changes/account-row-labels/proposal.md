# Proposal

## Why

The Config tab names each account row "Account" and its label: "Account Home", "Account 1". The Sessions tab's ACCOUNT column shows the same accounts by the label alone, so the two tabs name one account two ways, and on the Config tab the prefix only repeats the Accounts heading directly above it, pushing the label away from the start of the column.

**Implement with:** Sonnet 5.5 at low effort: one wording rule and its tests; no threading, files or security.

## What Changes

- **An account row shows its label as it is:** SETTING reads `Home`, `Work` or `1`, as the ACCOUNT column does. The Accounts heading and the row's email and organisation say what the row is.
- **Everywhere the row's name is used follows:** the table title's selected row and the filter both read the row's name through `Wording.ConfigSetting`, so `selected: Home`, and a filter for `Account` no longer finds an account. A filter for its label, email or organisation still does.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `config-tab`: the remembered accounts requirement says SETTING reads the label as it is; the rename and tooltip scenarios name a row by its label.

## Out of scope

- The status line after a rename (`Account 1 is now work.`, `Account work keeps its label.`): a sentence about an account reads well with the word in it.
- The Sessions tab's ACCOUNT column, which already shows the label alone.
- Changing how a new account is numbered, or the label rules.

## Impact

- **Implement with:** Sonnet 5.5 at low effort.
- **Code:** `src\Source191.Cader.Core\Application\WordingOfConfig.cs` (`ConfigSetting`'s account arm); `WordingOfConfigShould` and `ConfigViewShould.FindAnAccountByLabelEmailOrOrganisation`.
- **Release:** a `src` change, so `Version` rises to the next preview with a Changed line in `CHANGELOG.md`.
- **Docs:** none; the user guide already says each row shows the label.
