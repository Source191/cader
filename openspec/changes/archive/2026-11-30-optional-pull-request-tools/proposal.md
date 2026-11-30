# Proposal

## Why

Pull requests come from the GitHub CLI (`gh`) and the Azure CLI (`az` with the azure-devops extension), which Cader does not need to run. When one is missing or not signed in, the PR column is blank, the BRANCH flags that need a pull request do not show, and the pane says "none", as if there were no pull request; only pressing `p` says why. Nothing in the install, the README or the Config tab mentions them.

They should stay optional. Both are machine-wide MSI installers that ask for an administrator, each serves one host, az needs an extension besides, both need a sign-in no installer can do, and a winget package cannot mark a dependency optional, so making them dependencies would put both on every machine.

**Implement with:** Sonnet 5.5 at high effort: known patterns (a prerequisite, two setup rows, words for an existing reason) across three layers, with one security rule about `az.cmd`.

## What Changes

- **The install offers them apart:** after the prerequisites, the script asks for each missing one whether to install it, No unless the user says yes, saying what it adds, that its installer asks for an administrator, and how to sign in. `-SkipPrerequisites` skips them.
- **The Config tab shows them:** a GitHub CLI and an Azure CLI setup row, each with its path or not found (grey, since it is optional, and not counted as setup to do), and how to install and sign in on Enter. Cader finds them as it starts, so the row says to restart Cader after installing one.
- **The pane says why:** where a row's pull request could not be looked up, the pane's PR line names the reason in a few words instead of "none".
- **The README and user guide** name both as optional.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `installation`: the install script offers `gh` and `az`, defaulting to no.
- `config-tab`: the setup names both tools.
- `detail-pane`: the PR line gives the reason a lookup found nothing.

## Out of scope

- Making either a dependency of the winget package or of the script.
- Checking a sign-in before a lookup needs it: `gh auth status` and `az account show` cost a process each and would be stale.
- Finding a tool installed while Cader runs.
- Multiple Claude accounts beyond naming a session's owner, a later change.

## Impact

- `install.ps1` and its tests; `SetupItem`, `SetupFacts`, `SetupFactsReader`, `ConfigRows`, `WordingOfConfig`, `WordingOfDetail`, `WordingOfPullRequests`; the composition and `SceneHost`.
- `README.md`, the user guide, `installing.md`, `winget.md`, `CHANGELOG.md` and `Version`.
