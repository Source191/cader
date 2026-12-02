# Design

## Context

`TabScripts.Trust` builds the trust tab: a cyan message, plain `claude`, then (with a saved draft) `cader start-draft <id>` and `exit` on success. `WindowsTerminalArguments` opens every such tab with `--title`, `--tabColor` and `--suppressApplicationTitle`, so nothing run inside the tab can change its title or colour afterwards. Trust is granted only interactively (`claude-code.md`), and session tabs take their colour from `TabColourSelection` over the live registrations in `OpenTabHandler`.

## Goals / Non-Goals

**Goals:**
- The session starts from the draft as soon as the trust prompt is answered.
- The trust tab carries the session's title and a session colour from the moment it opens.

**Non-Goals:**
- Registering the trust tab (see the proposal's out of scope), changing `--suppressApplicationTitle`, or any edit to Claude Code's trust records.

## Decisions

- **`claude /exit` rather than plain `claude`.** An opening prompt is submitted once the trust prompt is accepted, and `/exit` given there ends Claude Code at once, so the script's next line runs. Declining trust already ends Claude Code. Alternatives: watching `~\.claude.json` for the folder's trust from the console and starting the session in another tab (two tabs, a read of a file Cader does not otherwise read, and the trust tab's Claude Code still open), or telling the person to exit (what 0.24.1 does, and what failed). The no-draft tab runs `claude /exit` too, so both tabs behave alike and neither leaves an idle interactive session behind.
- **Two `TabScripts` methods.** `Trust(FolderPath)` for the no-draft tab keeps "Trust <folder>" in green; `TrustThenStart(FolderPath, SessionName, DraftId, TabColour)` takes the colour it is given. Two methods rather than one with a colour that only one case uses; `StartSessionHandler` picks by `SavedDraft`.
- **The colour from `OpenTabHandler`.** A new `ColourForNewTabAsync` answers what `OpenStartedAsync` would choose (first free colour among the live registrations) without writing a registration, so the choice stays where every session colour is chosen. With no registration the colour may later be handed to another session; that is acceptable for a tab that is not registered, as `cader here`'s is not.
- **The title** is `Wording.Name` of the session's name, as a session's tab title is.

## Risks / Trade-offs

- [Claude Code might not run a slash command given as the opening prompt after the trust prompt, or might send `/exit` to the model] → the owner checks it on 2.1.334 before merging; if it fails, the tab still works as 0.24.1 did once the person types `/exit`, and the message would need to say so.
- [An empty interactive session from the trust tab may still be listed briefly as stopped] → the owner's check notes it; no code depends on it.
- [The chosen colour is not reserved] → a session started meanwhile can get the same colour; rare, cosmetic.

## Migration Plan

None: a patch release, 0.24.2. Drafts saved by 0.24.1 are read as before.
