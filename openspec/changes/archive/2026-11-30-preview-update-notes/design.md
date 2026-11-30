## Context

See proposal.md, Why. Today `ReleaseNotes.TryParse` reads only version sections and `Between` keeps the stable ones, so `SelfUpdate.Decide` hands `Wording.WhatsNewBeforeUpdate` an empty list between two previews, which it words as unreadable notes. The update check records the newest release's whole changelog text (`ReleaseChangelog`, kept by `JsonFileStore` and parsed again on read), so the Unreleased entries are already on disc. The running copy's changelog sits beside the program (`IPackagedReleaseNotes`), read today only by `WhatsNewOnStart`.

The update tabs end `if ($LASTEXITCODE -eq 0) { & '<cader.exe>' }`, so the new Cader runs inside a tab opened with `--title`, `--tabColor` and `--suppressApplicationTitle`, which block its OSC title and OSC 4 colour (`windows.md`, Tab colour and titles).

## Goals / Non-Goals

**Goals:** the dialogue lists what a preview adds over the running copy; unread notes and notes with nothing to show never share words; the restarted Cader owns its tab's title and colour.

**Non-Goals:** the start-up dialogue for prereleases; prerelease version sections in the changelog; verifying that the Cader profile still runs this copy.

## Decisions

1. **Unreleased entries are part of `ReleaseNotes`.** `TryParse` collects the entries under a `## Unreleased` heading into `Unreleased`, through the same line reader (control characters dropped, unknown lines skipped), and answers true when it found a version section or an Unreleased entry. The record keeps the text, so a recorded changelog reads back with them; no file format change. Alternative: a second parser for the Unreleased section, rejected as a second door for outside text.
2. **The preview's section is a `ReleaseSection` with the prerelease's version.** `ReleaseNotes.PreviewSection(prerelease, running)` answers the Unreleased entries without Internal ones and without any entry (kind and text, ordinal, after cleaning) found anywhere in `running`. Wording heads a prerelease section `<version> (preview)`; the grouping and the no-changes line are the existing ones. Alternative: a new section type, rejected as it would duplicate the grouping.
3. **`Domain\ReleaseChanges` says what the dialogue lists:** `Unread` (no notes recorded for the newest), `Listed(sections)` and `ListedWithoutOwnNotes(sections)` (a preview's entries not checked against the running copy because its changelog could not be read). `SelfUpdate.Decide(status, newestNotes, ownNotes)` builds it: `Unread` when the newest notes are `ReleaseNotes.None`; otherwise the preview section (for a prerelease) before `Between`'s stable sections. `ReleaseNotes.None` already means "not read", so the own notes need no new type. Wording: `Unread` keeps its sentence; an empty `Listed` says the notes name no changes you would notice; `ListedWithoutOwnNotes` adds a first line.
4. **`UpdateCheck` reads the running copy's changelog,** once a prerelease is offered (from the record or a new check), from `IPackagedReleaseNotes`, and keeps it in `KnownRelease` beside the newest release and its notes, so `U` never sees one without the other; `OwnNotes` exposes it. Reading it in the dialogue flow is not possible: `DialogEffects` runs on the UI thread and blocking calls are banned. A stable offer never reads it.
5. **The update tab opens a fresh Cader tab through the terminal port.** `IWindowsTerminal.ConsoleTab(consoleExecutable, startingDirectory)` answers a `Ports\WindowsTerminalCall` (wt.exe's full path and its arguments) built by `WindowsTerminalArguments.ForConsoleTab`: `-w 0 new-tab --profile Cader --startingDirectory <home>` while the fragment exists (its Cader profile runs the program and fixes no title or colour), else `-w 0 new-tab --startingDirectory <home> <cader.exe>`; never `--title`, `--tabColor` or `--suppressApplicationTitle`, every semicolon escaped by the existing `Escaped`. `TabScripts.Update` and `ScriptUpdate` take the terminal, ask it with their own console path, and end on success with `& <wt> <arguments>; exit` (every word through `PowerShellScript.Quote`). Alternative: build the wt arguments in `TabScripts`, rejected because the escaping, the wt path and the fragment check live in the adapter.
6. **No fallback on a failed wt run.** wt.exe is a GUI-subsystem program (its PE header, Windows Terminal 1.25.3131.0), so PowerShell neither waits for it nor sets `$LASTEXITCODE`; the tab exits straight after starting it. wt is the program hosting the tab, so it is there.

## Risks / Trade-offs

- [A Cader profile written by an older `setup-terminal` from another copy, such as a local build, opens that copy] → the profile is what `setup-terminal` installs for this machine; rerunning it fixes the path. Noted in the pull request.
- [An unloaded or hidden Cader profile] → the same risk every tab already takes with "Cader session" (`windows.md`, The fragment); unverified what wt does.
- [Matching on text shows an entry again when its wording changed between previews] → the changed wording is new to the reader, so showing it is acceptable.
- [A user's default profile that fixes a title] → only in the no-fragment case, and their choice.
