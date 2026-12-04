# Design

## Context

The wizard's text reaches Claude Code through `WizardState.Prompt`, `LaunchRequest.OpeningPromptText`, `LaunchPlanBuilder` (which refuses a dash-led prompt as `LaunchProblem.PromptLooksLikeAnOption`), `LaunchPlan.OpeningPrompt` and `IClaudeCli.StartBackgroundAsync`, which adds it after `claude --bg -n <name>`. `cader here -p` feeds the same path. Since 0.24.1, `StartSessionHandler` saves a launch draft first (`LaunchDrafts`, `JsonFileStore`'s `launch-drafts`) and answers an untrusted workspace with `TabScripts.TrustThenStart` (`claude /exit`, then the hidden `cader start-draft <id>`), or `TabScripts.Trust` when the draft could not be saved; the wizard offers drafts with F6 and F8 and a draft title.

## Goals / Non-Goals

**Goals:**
- No opening prompt anywhere, and nothing kept on disc from the wizard.
- An untrusted start says how to trust the folder and opens nothing.
- The wizard's form closes up, so the repository list gets the prompt's rows.

**Non-Goals:**
- Checking trust before a launch, or a trust key in the wizard (the two follow-up changes).
- Cleaning up a worktree an untrusted start created.

## Decisions

- **Remove the type, not just the box.** `OpeningPrompt`, the `LaunchPlan` field, the `LaunchRequest` text and the `StartBackgroundAsync` parameter all go, so `claude --bg` is only ever given `-n <name>` and the title settings. Keeping an always-`None` prompt would leave code no behaviour needs (the project removes code a change makes unused). The contract and README scene tests that passed `OpeningPrompt.None` or `Text` call the narrower method.
- **An untrusted start is a failure with its own words.** `StartSessionOutcome.NotTrusted` keeps the directory only and `WordingOfOutcomes` says `Could not start: <folder> is not trusted yet. Open a tab there, run claude and accept the trust prompt, then press n.`; its tone is a failure (red), as the console-layout scenario already expects. `StartSessionHandler` loses `LaunchDrafts`, `IWindowsTerminal` and `TabScripts`, and `OpenTabHandler.ColourForNewTabAsync`, used only by the trust tab, goes. `TabScripts.Trust`, `TrustThenStart`, `ExitOnceTrusted`, the green trust colour and the trust tab's words go.
  - Alternative kept for later: a plain `claude` tab (0.24.0) or `claude /exit` tab (0.24.2). Both put a second tab flow back, and the owner found it hard to follow; `trust-from-the-wizard` proposes one before anything is typed instead.
- **`cader here` keeps one path.** Without `start-draft`, `HereCommandRunner` has only `RunAsync(directory, name, description)` and loses `LaunchDrafts`; `HereCommand.Plan` takes no prompt. Its untrusted sentence (`Wording.Here`) is unchanged.
- **The wizard's last field keeps focus.** `WizardView.Next` sends Before branching (and a fixed folder's description) to itself, as the prompt did, rather than starting: the session-launch spec has always kept Enter from starting a session in the overview wizard.
- **The layout loses four rows.** The prompt's caption and three rows go, so `WizardControls.FormRows` is 17 and every `AnchorEnd` above the preview moves down by four; `WizardFit` counts `17 + 2 + 6`, so the overview needs 26 rows and gets nine list rows at 120 x 36. The fixed folder's form ends at the preview (row 7), so its dialog is 84 x 17: eleven content rows (the problem and hint anchored at 3 and 2 from the end, right under the preview, and the last row the buttons overdraw) and six of chrome.
- **Leftover drafts stay where they are.** Cader no longer reads `launch-drafts`; deleting a folder is `IFolderDeleter`'s alone, held by `WorktreeRemover`, so Cader does not clean it up. `install.ps1 -Uninstall -RemoveSettings` keeps removing it and the changelog says it can be deleted.
- **Release 0.25.0, stable.** Removing `here --prompt` is a breaking change to the command line, so the minor version rises. The changelog adds a Removed section and the line #439 left out.

## Risks / Trade-offs

- [Someone scripted `cader here -p`] → it now fails with a parse error naming `-p`; the changelog's Removed section says so.
- [A name and description are retyped after an untrusted start] → it happens once per repository; `show-untrusted-repositories` would warn before typing.
- [The README's GIF shows a prompt being typed] → `new-session.keys` drops the prompt line and the GIF is recorded again as `CONTRIBUTING.md` describes; if it cannot be recorded in the session, the pull request says so as an owner step.
