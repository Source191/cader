# Proposal

## Why

An opening prompt and a description typed in the new-session wizard are lost whenever the launch does not start (issue #434). In a repository Claude Code does not trust yet, `claude --bg` refuses, Cader opens a plain Claude tab so the trust prompt can be accepted, and pressing `n` again opens an empty wizard: the prompt, which can be long, has to be typed again. Any other failed launch (a git or Claude Code error) and a console that quits mid-launch lose the text the same way, because it lives only in memory until the session has started.

**Implement with:** Opus 5.5 at high effort: a new state file, the wizard's reducer and binder, the trust tab's script and a hidden command.

## What Changes

- **A launch draft is saved first:** Start writes what the wizard holds (folder, name, description, prompt and choices) to a draft file before anything else, and deletes it once the session has started and its description is saved. One folder keeps one draft; a draft unused for 30 days is forgotten.
- **The trust tab carries on:** in an untrusted folder the trust tab runs Claude Code for the trust prompt and, once Claude exits, starts the session from the draft in the same tab with its name, prompt and description, then attaches. Only the draft's id is on the tab's command line, so a long prompt cannot break it.
- **The wizard restores drafts:** `n` opens the wizard filled in from the newest draft it can offer, its title naming the draft's folder and when it was saved (`draft 2 of 3` when there are several). Discard draft (F8) forgets the shown draft and clears the form, or shows the next; Next draft (F6) cycles when there are several. Esc never forgets a draft.
- **Failures say the text is kept:** the status line after a failed or untrusted launch says the draft is kept and how to use it.
- **`cader here -d`:** `cader here` takes `--description`/`-d`, as the wizard does.

## Capabilities

### New Capabilities

- `launch-drafts`: what a launch draft holds, when it is saved, restored and forgotten.

### Modified Capabilities

- `session-launch`: an untrusted workspace's tab starts the session from the draft; `cader here` takes a description.
- `command-line`: `cader here`'s help lists `--description`, and the option-like name example no longer uses `-d`.

## Out of scope

- Keeping a draft when the wizard is cancelled with Esc.
- Checking trust before a launch (Claude Code's trust records are undocumented and never read).
- Finding the trust tab from the console's Enter: like any `cader here` tab it is not registered, so Enter opens a second tab on the session.
- Multiple Claude accounts beyond naming a session's owner.

## Impact

- **Implement with:** Opus 5.5 at high effort.
- New `Domain\DraftId`, `Ports\LaunchDraft`, `Ports\ILaunchDrafts`, `Application\Launch\LaunchDrafts`; `JsonFileStore` and `InMemoryState` keep drafts.
- `StartSessionHandler`, `StartSessionOutcome`, `TabScripts.Trust`, `HereCommand`, `HereCommandRunner`, `CommandLine` (`--description`, hidden `start-draft`), `CommandActions`, `HereComposition`, `ConsoleComposition`, the README scene's wiring.
- `WizardState`, `WizardView`, `WizardInput`, `WizardEffect`, `LaunchPlan`, `LaunchWizardDialog`, `DialogEffects`; `Wording` and `WordingOfOutcomes`.
- The user guide, `Version` 0.24.1 (a bug-fix release) and `CHANGELOG.md`.
