# Proposal

## Why

0.24.1 keeps the wizard's prompt and description as a draft when Claude Code does not trust the folder, and the trust tab starts the session from it, but only once the person exits Claude Code by hand. In the owner's first try the trust prompt was accepted and Claude Code simply stayed open, as it always does, so the session never started, an unwanted interactive session sat in the list, and the tab kept the title "Trust <folder>" in green, which Windows Terminal will not let the session change later.

## What Changes

- The trust tab starts Claude Code with `/exit` as its opening prompt, so Claude Code leaves by itself as soon as the trust prompt is answered; with a draft, the session then starts in the same tab from it with no step by hand. Declining the prompt still ends Claude Code and starts nothing.
- With a saved draft, the trust tab opens with the session's own name as its title and a free palette colour, chosen as a session tab's is, instead of "Trust <folder>" in green; the tab is the session's from the start.
- Without a draft (the state folder refused it) the tab keeps "Trust <folder>" in green, and also runs `claude /exit`.
- The tab's message and the status line no longer ask the person to exit Claude.
- Released as the patch 0.24.2.

Out of scope:

- Registering the trust tab in the tab registry, so its session's TAB swatch and Enter's switch work as for a tab the wizard opens: the tab stays unregistered, as `cader here`'s own tab is.
- Watching Claude Code's trust records to start the session from the console; trust is still granted only interactively, in the tab.
- Multiple Claude accounts beyond naming a session's owner, which is a later change.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `session-launch`: the untrusted-workspace requirement's status line, and the trust tab's draft requirement (no exit by hand; the session's title and colour on the tab).

## Impact

- **Code:** `Application\TabScripts` (the trust tab's script, title and colour), `Application\Actions\StartSessionHandler` and `OpenTabHandler` (choosing the colour), `Application\Wording` and `WordingOfOutcomes` (the tab message and status line), with their tests.
- **Docs:** `docs\user-guide.md`'s "Workspace not trusted" line; `CHANGELOG.md` under 0.24.2; `Version` 0.24.2.
- **Owner check:** that Claude Code 2.1.334 runs `/exit` given as the opening prompt once the trust prompt is accepted, in an untrusted Northwind folder; it cannot be checked from a session.
- **Implement with:** Opus at medium; a small change to a tab script and its words, held by script and wording tests.
