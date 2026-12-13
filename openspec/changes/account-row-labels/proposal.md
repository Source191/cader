# Proposal

## Why

The Config tab names each account row "Account" and its label: "Account Home", "Account Work". The prefix was chosen for the labels Cader gives a new account, which are numbers, where "Account 1" reads better than a bare "1". Once the user has renamed an account, the prefix only repeats the Accounts heading directly above it, and it pushes the chosen label away from the start of the column.

**Implement with:** Sonnet 5.5 at medium effort: a state-file member read for old files, a record change across tests and one wording rule; no threading or security.

## What Changes

- **A renamed account shows its label alone:** SETTING reads `Home`, `Work`, whatever the user chose, a number included.
- **An account Cader numbered keeps the prefix:** until it is renamed it reads `Account 1`.
- **`accounts.json` records whether the label was renamed:** each entry gains `renamed`, false for an account Cader numbers and true once the user renames it. An entry written before this change has no `renamed`; it counts as renamed unless its label is only digits, so labels renamed under earlier versions show alone without renaming them again.
- **Everywhere the row's name is used follows:** the table title's selected row and the filter both read the row's name through `Wording.ConfigSetting`, so `selected: Home`, and a filter for `Account` no longer finds a renamed account. A filter for its label, email or organisation still does.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `config-tab`: the remembered accounts requirement says what SETTING reads for a renamed account and one Cader numbered.
- `session-accounts`: `accounts.json` records whether each label was renamed, and how an entry without that record is read.

## Out of scope

- The status line after a rename (`Account 1 is now work.`, `Account work keeps its label.`): a sentence about an account reads well with the word in it.
- The Sessions tab's ACCOUNT column, which already shows the label alone.
- Changing how a new account is numbered, or the label rules.

## Impact

- **Implement with:** Sonnet 5.5 at medium effort.
- **Code:** `Ports\KnownAccount` gains `Renamed`; `AccountCatalogue` sets it false for a new account and true on a rename; `JsonFileStore`'s `AccountEntry` writes and reads `renamed`; `Wording.ConfigSetting`'s account arm reads it. Every test that builds a `KnownAccount`, and `tools\ReadmeScene`, pass it.
- **State file:** `accounts.json` gains a member; earlier versions ignore it, so a downgrade keeps working.
- **Release:** a `src` change, so `Version` rises to the next preview with a Changed line in `CHANGELOG.md`.
- **Docs:** the user guide's Accounts section says a numbered account reads Account and its number until renamed.
