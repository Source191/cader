# Proposal

## Why

The Unreleased section holds about 80 entries since 0.21.1. Fifteen name no pull request, several name only an issue or a proposal, many describe one change in several places, and some fix things no release ever had. 0.22.0 is also overdue: 0.21.1 carries no install script, so the README's one-liner answers 404 until a stable release does.

**Implement with:** Opus 5.5 at medium effort: judgement over words, with the mapping already worked out in design.md.

## What Changes

- **One entry per change,** worded for what a person upgrading from 0.21.1 sees, with every pull request that built it.
- **Entries that only fix something new since 0.21.1 go,** their pull requests moving to the entry they fixed.
- **Every entry ends with its pull requests;** an issue's number may stand beside them, never instead.
- **A check:** `Assert-ChangelogUpdated.ps1` fails an Unreleased or new version entry that does not end with at least one `(#n)`.
- **0.22.0:** `Version` becomes 0.22.0 and Unreleased becomes its section.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `release-notes`: every entry names its pull requests.

## Out of scope

- Rewriting 0.21.1 and earlier, whose entries keep the numbers they have.
- Checking over the network that a number is a pull request.
- Multiple Claude accounts beyond naming a session's owner, a later change.

## Impact

- `CHANGELOG.md`, `Version`, `Assert-ChangelogUpdated.ps1` and a new `Assert-ChangelogUpdated.Tests.ps1`, CONTRIBUTING's changelog paragraph, the changelog example in the pull request template if it lacks a number.
- **Preview users** see the reworded entries as new once, since a preview's notes are matched on heading and text.
- **Merging it publishes 0.22.0.**
