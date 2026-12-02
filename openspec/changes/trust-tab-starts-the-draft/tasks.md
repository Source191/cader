# Tasks

**Implement with:** Opus at medium; a tab script and its words, held by script, handler and wording tests.

## 1. Words

- [x] 1.1 `WordingShould`: the trust tab's messages no longer ask to exit Claude (`Cader: accept the trust prompt for Bob's tools, and fix-tests starts here with your prompt and description.`; `Cader: accept the trust prompt for Bob's tools, then press n in Cader to retry.`); change `Wording.TrustTabStartsTheDraft` and `TrustTabMessage` until it passes
- [x] 1.2 `WordingOfOutcomesShould`: the not-trusted status lines read as the spec's scenarios; change `WordingOfOutcomes` until they pass

## 2. The trust tab

- [x] 2.1 `TabScriptsShould`: the no-draft trust tab is titled `Trust Northwind.Orders`, green, and runs `& '<claude>' '/exit'`; split it out as `TabScripts.Trust(FolderPath)` until it passes
- [x] 2.2 `TabScriptsShould`: `TrustThenStart` titles the tab with the session's name, uses the colour given, runs `claude '/exit'`, then `start-draft <id>` and `exit` on success, with apostrophes quoted; replace the draft case of `Trust` with it until it passes
- [x] 2.3 `OpenTabHandlerShould`: `ColourForNewTabAsync` answers the first palette colour no live registration uses and writes no registration; add it, sharing the live-colour reading with `OpenAsync`
- [x] 2.4 `StartSessionHandlerShould`: an untrusted launch with a saved draft opens a tab titled with the session's name in the colour a new tab would get; without a draft it opens the green `Trust` tab; change `StartSessionHandler` until both pass

## 3. Docs and release

- [x] 3.1 `docs\user-guide.md`'s "Workspace not trusted" line: no exit by hand, the tab carries the session's name; `Version` 0.24.2 and a `CHANGELOG.md` 0.24.2 Fixed line ending with the pull request's number; verify with `dotnet build -c Debug`, `dotnet test -c Debug --no-build`, `dotnet format --verify-no-changes` and `Invoke-Pester test\Scripts`
- [ ] 3.2 Owner check (in the pull request): in an untrusted Northwind folder with Claude Code 2.1.334, start a session with a prompt and description from the wizard, accept the trust prompt, and see Claude Code leave by itself and the session start in the same tab, titled and coloured as the session; then decline the prompt once and see nothing start and the draft offered by n (owed: listed in the pull request)

## Workflow follow-up

- Archive the change in the pull request that implements it.
