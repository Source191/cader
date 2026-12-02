# Design

## Context

The wizard's text lives in `WizardState` and then in the `LaunchPlan` that `StartSession` carries; nothing is written until `LaunchService` has a job id, when it records the description under it. `StartSessionHandler` answers an untrusted workspace by opening `TabScripts.Trust(directory)`, a plain `claude` in the launch's directory, and drops the plan. `cader here` already starts a supervised session in the current folder with a name and prompt and attaches in the same tab.

## Decisions

### A draft is a state file written by the handler, from the plan

- **Types:** `Domain\DraftId` (a `Guid`, written `N`), `Ports\LaunchDraft(DraftId Id, FolderPath Folder, FolderPath Directory, string Name, string Description, string Prompt, LaunchMode Mode, WorktreeBase Base, BeforeBranching BeforeBranching, DateTimeOffset SavedAt)` and `Ports\ILaunchDrafts` (read all, write one, forget one), kept by `JsonFileStore` under `launch-drafts\<id>.json` through a `DraftFile` whose `ToDraft` answers null for a damaged file, and by `InMemoryState`.
- **From the plan, not the wizard:** `LaunchDraft.From(plan, id, savedAt)` reads the name, description and prompt back from the plan (`SessionName.Value`, the given description, the prompt's words) and Where from its `LaunchPlace`, so the handler needs nothing the wizard has not already turned into the plan. Texts stay plain strings, as typed, because they go back into text fields and are validated again on every use.
- **`Application\Launch\LaunchDrafts`** is the one home of the rules: `SaveAsync(plan, replaces)` forgets the folder's other drafts and the replaced one, then writes and answers `SavedDraft.Saved(id)`, or `SavedDraft.NotSaved` when the file system refuses (logged as `Failed` with an `ExceptionSummary`); `ForgetAsync(id)` never throws; `OfferedAsync()` forgets drafts older than 30 days and answers the rest newest first.
- **Why the handler:** `StartSessionHandler` is where a wizard launch begins and ends, so it saves before `LaunchAsync`, forgets on `Started`, and keeps the draft on every other outcome and on a crash. `cader here` saves no draft: its text is still on the shell's command line.
- **Replacing the shown draft:** `LaunchPlan` gains `ReplacesDraft` (`PriorDraft.None` or `PriorDraft.Of(id)`), set by `WizardView` from the draft shown at Start, so choosing another folder does not leave the old draft behind.

### The trust tab continues with a hidden command

- **`cader start-draft <id>`** (hidden, like `claim-tab`) reads the draft, plans it as `cader here` would in the draft's directory with its name, prompt and description, launches, forgets the draft once started, and attaches. A missing draft prints `Wording.DraftGone` and exits 1; refusals and failures exit as `here` does and keep the draft.
- **Why a command, not a `here --draft` option:** an option would need rules for a name, `-p` or `-d` given beside it; a separate hidden command has none, and keeps Cader's plumbing out of the help.
- **`TabScripts.Trust(directory, name, SavedDraft)`:** for `Saved` it writes the message, runs `claude`, then `cader start-draft <id>`; the start runs whatever Claude's exit code was, so no unverified exit code is relied on, and a still-untrusted folder gets `here`'s own sentence. For `NotSaved` it is today's tab. Only a `Guid` is added to the script, so no user text and no length risk reaches `wt.exe`.
- **The directory:** the trust tab opens in `plan.Directory`, which for a new worktree already exists, since the worktree is made before Claude Code refuses. `start-draft` starts on its current branch there, which is what the wizard's retry would have done.

### The wizard shows drafts in its title and buttons

- **`WizardDrafts`** (a first-class list and the shown index) and `WizardDefaults` (the saved Where, base and Before branching) join `WizardState`. `WizardState.Open` takes the drafts newest first and keeps those it can offer: for `Anywhere` those whose folder is among `AllChoices`, for `Fixed` those for that folder; the first is applied.
- **Applying a draft** sets the texts and choices, selects the folder's row (the filter is empty when the wizard opens), marks the repository confirmed so the early fetch still runs, and puts focus in the name.
- **Inputs and effects:** `WizardInput.NextDraft` (F6) and `DiscardDraft` (F8); discard answers `WizardEffect.ForgetDraft(id)`, which the dialog runs on a pool thread without waiting (as it does `Prefetch`) and then pushes the state. Discarding the last draft clears the texts and puts the defaults back but keeps the selected folder.
- **Words:** `Wording.WizardTitle(state, now, zone)`, set on every push; the buttons' `Visible` follows the drafts. No form row is added, so `WizardFit` is unchanged.
- **Why not a list of drafts:** moving over a draft row would overwrite typed text unless confirming it were its own step; F6 is enough for the rare case of several.

### Outcomes say the draft is kept

`StartSessionOutcome.NotTrusted` and `Failed` carry the `SavedDraft`, and `WordingOfOutcomes` adds `Your draft is kept: press n to try again.` to a failure, and the trust sentence names the session that will start in the tab, only when it was saved.

## Risks and trade-offs

- **The draft file holds typed text** in `%LOCALAPPDATA%\Cader`, as the description files already do; it is never logged, and is forgotten on start, discard or after 30 days.
- **The trust tab is not registered**, so Enter on the new row opens a second tab on the same session, as for any `cader here` tab today.
- **A worktree's recent repository** is the worktree folder when `start-draft` starts it, as for `cader here`.
