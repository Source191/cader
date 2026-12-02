---
paths:
  - "src/Source191.Cader/**"
  - "src/**/CommandLine*.cs"
  - "test/**/CommandLine*.cs"
  - "**/CommandActions*.cs"
  - "**/LayeringShould.cs"
  - "**/ScreenLoop*.cs"
  - "**/HereCommand*.cs"
  - "**/ClaudeVersionMemory*.cs"
  - "**/ClaudeVersionWatch*.cs"
  - "**/StartFacts*.cs"
  - "**/RequiredPrograms*.cs"
  - "**/HeaderSettingsRow*.cs"
---

# Layers, composition and the command line

What each layer holds and how the commands are wired.

## The parts

- **Wiring:** the tool project is the one composition root, untested and wired by hand with no container; one namespace for each of `Domain`, `Ports`, `Application`, `Adapters` and `Tui`, held by `LayeringShould`.
- **The README scene:** `SceneHost` copies `ConsoleComposition`'s wiring, so a change to the console's composition is made there too.
- **What each layer holds:** `Domain` rules and value objects, depending on nothing; its one boundary interface is `IProcessRegistry`, beside `ITextValue<T>` (`LayeringShould.DeclareNoDomainInterfaceButTheTwoNamed`). `Ports` the boundary interfaces and their records. `Application` the use cases (`Actions`, `Launch`), `Effects`, read models, `Views`, `Detail`, `Diagnostics`, `Reporting`, `TerminalSetup`, `ScreenLoop`, `CommandLine` and `Wording`.
- **Adapters and Tui:** `Adapters` are git, the Claude CLI, Windows Terminal, processes, files, state, pull requests, package versions and diagnostics; `Tui` is Terminal.Gui only. `LayeringShould` also holds `KeepPortsFreeOfApplication` and `KeepSystemCommandLineInsideCommandLine`; `SourceConventionsShould` reads the syntax trees under `src`.
- **The composition root:** `Program.cs` keeps the process-wide start (`Composition\SharedParts`, Terminal.Gui's logger, the crash hooks, the command line); `Composition\LaunchParts` the console's and `here`'s shared preamble (`RequiredPrograms`, then `ClaudeCli`, `GitCli` and `LaunchService` once).
- **Each command's wiring:** `ConsoleComposition`, `HereComposition` and `TerminalSetupComposition` construct each command and call `ScreenLoop`, `HereCommandRunner` or `TerminalSetupRunner`; `HereComposition.RunDraftAsync` runs the hidden `start-draft`; `claim-tab` is a lambda calling `TabClaimer`. Every decision the wiring needs is a tested `Application` class (`ConsoleLoads`, `StartFacts`, `UpdateCheckSwitch`, `HeaderSettingsRow`, `RequiredPrograms`).
- **Console start-up:** after the settings, `ConsoleComposition` recalls Claude Code's version (`ClaudeVersionMemory`) and starts the first listing (`LatestSessions.StartFirst`, which the Sessions tab's first load takes), never awaits the version (`ClaudeVersionWatch`; the refresh ticker redraws the frame when `ScreenContext.ClaudeVersion` changes) and records `Started` in the background through `StartFacts`, within five seconds.
- **The command line:** one `RootCommand` in `Application\CommandLine.Build` (the console as the root action, `here`, `setup-terminal`, hidden `claim-tab` and `start-draft`); `Program.cs` hands it a `CommandActions` record of lambdas and runs `CommandLine.InvokeAsync`, which sets `ProcessTerminationTimeout = null` because the library would otherwise force an exit two seconds after a Ctrl+C, even under an attached session.
- **Its defaults:** help, `--version`, parse errors and option syntax are the library's; parse errors exit 1; only the console and `here` locate Claude Code. A new option is a symbol with a `Description` in `Build` and a value read in its action; `CommandLineShould` invokes the root with recording actions and `StringWriter`s.
