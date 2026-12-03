# Proposal

## Why

The wizard's opening prompt has cost more than it gives. Keeping it safe through an untrusted start took launch drafts (#436) and a trust tab that starts the session itself (#437): a state folder of drafts, a hidden `start-draft` command, F6 and F8 in the wizard and a tab whose flow is hard to follow. A prompt is as easily typed in the session's own tab once it opens, so the prompt and everything built to protect it can go. A description is short and less of a loss when retyped, so it stays, without drafts.

**Implement with:** Opus 5.5 at high effort: it removes a public option, a state file and a command, and changes the wizard's layout and the untrusted start.

This is the first of three changes: `show-untrusted-repositories` and `trust-from-the-wizard` follow it and are only proposed.

## What Changes

- **BREAKING: no opening prompt:** the wizard has no Opening prompt box, and `cader here` no `--prompt`/`-p`; every session starts waiting at its own prompt. `-p` becomes an unknown option. The rule refusing a prompt that starts with `-` goes with it.
- **No launch drafts:** nothing the wizard holds is saved; the wizard has no draft title and no Next draft (F6) or Discard draft (F8); the hidden `cader start-draft` command is gone.
- **No trust tab:** when Claude Code does not trust the workspace, the start fails with a status line saying how to trust it (open a tab there, run `claude` and accept the trust prompt, then press `n`); no tab is opened. A new worktree the launch made is left, as before, and the next start reuses it.
- **A shorter wizard:** the form loses the prompt's four rows, so the overview's repository list gains them and the fixed-folder wizard is smaller (84 x 17). Enter in the last field keeps focus there, as it did in the prompt; only F5 and Start start a session from the overview.
- **Kept:** `cader here -d`/`--description`, the description box, and `install.ps1 -Uninstall -RemoveSettings` removing a `launch-drafts` folder an earlier version left.
- **Release:** 0.25.0, a stable release, carrying #439's What's new line too.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `session-launch`: the session starts with no opening prompt; an untrusted workspace is reported rather than given a tab; the wizard's form, keys and size lose the prompt; `cader here` loses `--prompt`; the trust-tab requirement goes.
- `launch-drafts`: every requirement is removed.
- `command-line`: `cader here`'s help and option examples lose `--prompt`, the dash-led prompt requirement goes, and the help no longer names `start-draft`.
- `diagnostics`: the typed-text scenario names a description instead of a prompt.

## Out of scope

- Showing which repositories Claude Code trusts (`show-untrusted-repositories`) and opening a trust tab from the wizard before anything is typed (`trust-from-the-wizard`).
- Deleting drafts an earlier version left in `%LOCALAPPDATA%\Cader\launch-drafts` from inside Cader: folders are deleted only through `IFolderDeleter`; the changelog says the folder can be deleted, and the uninstall removes it.
- Removing a worktree a failed or untrusted start created.
- Multiple Claude accounts beyond naming a session's owner.

## Impact

- **Implement with:** Opus 5.5 at high effort.
- Removed: `Domain\OpeningPrompt`, `Domain\DraftId`, `Ports\LaunchDraft`, `Ports\ILaunchDrafts`, `Application\Launch\LaunchDrafts`, `SavedDraft`, `PriorDraft`, `DraftLookup`, `Application\Views\WizardDrafts`, `WizardDefaults`, `LaunchProblem.PromptLooksLikeAnOption`, `TabScripts.Trust` and `TrustThenStart`, `OpenTabHandler.ColourForNewTabAsync`, the drafts in `JsonFileStore` and `InMemoryState`, and their tests.
- Changed: `LaunchRequest`, `LaunchPlan`, `LaunchPlanBuilder`, `LaunchService`, `IClaudeCli.StartBackgroundAsync` and `ClaudeCli`, `StartSessionHandler`, `StartSessionOutcome`, `HereCommand`, `HereCommandRunner`, `CommandLine`, `CommandActions`, `Program`, the compositions and the README scene's wiring; `WizardState`, `WizardView`, `WizardInput`, `WizardField`, `WizardEffect`, `WizardFit`, `WizardControls`, `LaunchWizardDialog`, `DialogEffects`; `Wording` and `WordingOfOutcomes`.
- Docs: README step 1 and its new-session GIF (`tools\ReadmeScene\new-session.keys`), the user guide, the rules `security`, `console-dialogs`, `composition` and `claude-code`, `docs\verified-facts\console-screen.md`.
- `Version` 0.25.0 and `CHANGELOG.md`.
