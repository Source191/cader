# Cader

A Terminal.Gui console for Claude Code sessions and git worktrees on Windows: a self-contained program, `cader`, installed by `install.ps1` from its GitHub releases or with winget (`Source191.Cader`); there is no NuGet package. The README is the front page, `docs\user-guide.md` the user guide, `CONTRIBUTING.md` the contributor's guide and `MAINTAINING.md` the owner's; `openspec/` holds the specifications and the changes made against them.

## Rules by area

Facts that matter only in part of the code are path-scoped rules in `.claude\rules`, loaded when a matching file is read. Read the one that applies before reasoning about its area from anywhere else, and **read `effects-and-views.md` before planning a new key, effect, view or dialog**. The evidence behind the verified facts is in `docs\verified-facts`.

- **Design:** `effects-and-views`, `wording`, `composition` (layers, wiring, the command line), `values-and-null`, `locale`.
- **The console:** `console-screen`, `detail-pane`, `console-dialogs`, `worktree-rows`, `config-tab`, `console-refreshing`, `worktree-scanning`, `launch-progress`.
- **Safety:** `security`, `diagnostics`, `removing-worktrees`.
- **Verified facts:** `claude-code`, `claude-accounts`, `claude-files`, `terminal-gui`, `terminal-gui-dialogs`, `terminal-gui-drawing`, `windows`, `terminal-settings`, `shell-execute`, `windows-processes`, `winget`.
- **Building and installing:** `installing`, `updating`, `checks` (workflows, hand-off, smoke and contract checks), `mutation-testing`, `test-quality` (with `/review-test-quality`).

## Build, test, release

- **Test loop:** `dotnet build -c Debug` (warnings are errors); `dotnet test test\Source191.Cader.Core.Tests -c Debug --no-build` for the fast in-memory suite; `dotnet test -c Debug --no-build` for everything, real git and processes included; `dotnet format --verify-no-changes`; `Invoke-Pester test\Scripts` for the scripts. `CONTRIBUTING.md` has the rest: the projects, local installs, the hand-off and smoke checks, the README images.
- **Never start `cader`**, or anything that opens tabs, from inside a Claude Code session without clearing NO_COLOR, CLAUDECODE, CLAUDE_PID and CLAUDE_CODE_*: Windows Terminal hands the caller's environment to new tabs.
- **Hand-off check** after any change to attach, `cader here` or the pseudo-console (`checks.md`).
- **Release:** a pull request that changes the packaged tool (anything under `src\`, `Directory.Build.props`, `global.json`, `nuget.config`) raises `Version` in `src\Source191.Cader\Source191.Cader.csproj` (CONTRIBUTING's Versions) and adds a `CHANGELOG.md` line ending with its number; each merge of one is a GitHub Release.

## Working rules

- **OpenSpec:** every piece of work, refactors and tooling included, starts as an OpenSpec change (`/opsx:propose`); one with no behaviour change declares `skip_specs: true`. Archive it in the pull request that completes it.
- **The archive is history:** search `openspec\changes\archive` only when asked or when checking why something was decided, never to orient yourself, and never read an archived design as the current code.
- **TDD:** red, green, refactor, a commit per step; no untested code except the tool project's wiring (`Program.cs` and `Composition`). Sociable tests; doubles only at boundaries: a hand-written fake from `TestDoubles` (one per port) by default, NSubstitute where a fake would be worse.
- **Fixtures:** made-up Northwind.* repositories and `C:\Users\me` paths, never real ones. Never read or write the real `%LOCALAPPDATA%\Cader\config.json`, Terminal's Fragments folder, `settings.json` or `state.json`, or `~\.claude\settings.json` from a test or a session: use `InMemoryState`, `TestSettings` and a temporary root. Tests never reach GitHub (`FakePackageVersions` or a stub `HttpMessageHandler`).
- **Project files:** a `.csproj` carries no comments; what is worth recording goes in the project's `README.md`.
- **New facts:** a newly verified fact is one bullet with its date and version in its rule; its evidence goes in `docs\verified-facts`. `Assert-ClaudeContextBudget.ps1` limits each rule, its lines, and what reading one file loads.
- **Ownership:** Cader is the owner's personal project; every account, subscription and certificate used for it is the owner's or the project's.
- **Commit only when asked.**
- **Pull requests** open with **Why** (the problem or risk today), then **Benefit**, then **What changed**, each change saying which benefit it delivers; "stricter" or "cleaner" is not a reason. Write it as a normal pull request, not a record of how it was decided.

## Code rules

Analysers and architecture tests hold most of the style, and their failure says the rest (`.editorconfig`, `src\BannedSymbols.txt`, `LayeringShould`, `SourceConventionsShould`, `OneTypePerFileShould`, `SealedTypesShould`, `SentenceLiteralsShould`, `NullFreeModelsShould`, `ClosedHierarchiesShould`). What to know before writing:

- **Style:** concrete types, primary constructors, records, collection expressions, target-typed `new`; sealed unless derived from; braces always; a one-line method body is expression-bodied (test projects keep block bodies); British English.
- **No parameter default values** under `src`, but for the state-file records' `= null`.
- **Null:** no guards inside the solution and never `!`; a null from outside is handled on the line that receives it, and absence is a named case (`values-and-null.md`). Range and blank-text checks stay.
- **Closed switches:** a switch expression over a closed enum or `closed` record names every case with no discard.
- **Banned:** the clock (use `TimeProvider`), blocking calls, `Volatile` (use `Application\SharedSnapshot<T>`), `ArgumentNullException`, `Process.Start(string)`.
- **Disposal:** whoever creates a disposable disposes it, and a handle a call opens is released when it ends; `HandleCounts` and the allocation budgets (`TestDoubles\Allocations`) guard the hot paths.
- **Invariant culture:** parsing and formatting name `CultureInfo.InvariantCulture`, comparisons `Ordinal` or `OrdinalIgnoreCase` (`locale.md`).
- **User-facing text** lives only in `Application\Wording`, never from an exception message (`wording.md`).
- **One home per fact:** settings in `Application\CurrentSettings`, read per use so a save applies at once; git's worktree facts in `WorktreeInspector`; every tab's script, title, folder and colour in `TabScripts`; the Claude CLI's state words in `Adapters\Claude\ClaudeStates`, `gh`'s and `az`'s in their pull request adapters; pull requests reach rows only through `PullRequestCatalogue`, which never makes a row wait; every cadence in `Domain\RefreshTimes`.

## Security and privacy

The detail is in `security.md`; these hold everywhere:

- **Programs** are found once by `ProgramLocator` on the PATH's full-path folders, as an `.exe`, and run by full path.
- **No batch file** is given text from a person, a repository or a listing (`BatchFileArgument.IsSafe` for `az.cmd`).
- **PowerShell:** user text is never interpolated into source; a tab's script is built by `TabScripts`, every value through `PowerShellScript.Quote`, and reaches `wt.exe` Base64-encoded with every semicolon escaped.
- **Processes** are ended only as a `ConfirmedProcess`, made only by its three doors; **folders** are deleted only through `IFolderDeleter`, which only `WorktreeRemover` holds, strictly inside a root, never one whose `.git` file points at a live checkout.
- **Nothing personal is recorded:** a diagnostic fact is a `DiagnosticEvent` of numbers, durations, versions, enums, `CodeName`, `ExceptionSummary` or `ChildCommand`; a command line never leaves `ProcessRegistry.UsageOf`. Never log an effect's `ToString()`, an exception's message, program output or anything typed.

## Claude Code CLI

Never run `claude --bg --resume --help` (it starts a session); resuming a *listed* background job with flags starts a copy, so `claude rm <id>` it first (the transcript stays); and never script edits to Claude Code's trust records on a developer machine (only CI's throwaway runners seed them).
