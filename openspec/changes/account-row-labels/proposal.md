# Proposal

## Why

The Config tab names each account row "Account" and its label: "Account Home", "Account Work". The prefix was chosen for the labels Cader gives a new account, which are numbers, where "Account 1" reads better than a bare "1". Once an account is renamed, the prefix only repeats the Accounts heading directly above it, and it pushes the label away from the start of the column.

**Implement with:** Sonnet 5.5 at low effort: one wording rule and its tests; no threading, files or security.

## What Changes

- **A named account shows its label alone:** SETTING reads `Home`, `Work`.
- **A numbered account keeps the prefix:** a label of digits only, as Cader numbers a new account, still reads `Account 1`.
- **Everywhere the row's name is used follows:** the table title's selected row and the filter both read the row's name through `Wording.ConfigSetting`, so `selected: Home`, and a filter for `Account` no longer finds a named account. A filter for its label, email or organisation still does.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `config-tab`: the remembered accounts requirement says what SETTING reads for a named and a numbered account.

## Out of scope

- The status line after a rename (`Account 1 is now work.`, `Account work keeps its label.`): a sentence about an account reads well with the word in it.
- The Sessions tab's ACCOUNT column, which already shows the label alone.
- Changing how a new account is numbered, or the label rules.
- Multiple Claude accounts beyond naming a session's owner.

## Impact

- **Implement with:** Sonnet 5.5 at low effort.
- **Code:** `src\Source191.Cader.Core\Application\WordingOfConfig.cs` (`ConfigSetting`'s account arm); `WordingOfConfigShould` and `ConfigViewShould.FindAnAccountByLabelEmailOrOrganisation`.
- **Release:** a `src` change, so `Version` rises to the next preview with a Changed line in `CHANGELOG.md`.
- **Docs:** none; the user guide does not quote the row's words.
