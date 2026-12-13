# Proposal

## Why

Every session tab Cader opens starts `pwsh` with the user's PowerShell profile before it runs `claude attach`, and a profile can take a second or more (the owner's takes up to 1.5 s). The profile adds nothing to the session: Cader starts and resumes sessions from its own process, and a background session takes its environment from Claude Code's supervisor, never from the tab. So every new, resumed or reopened session waits for work that is thrown away.

## What Changes

- **A Run PowerShell profile setting** (`runPowerShellProfile` in `config.json`, a PowerShell profile row on the Config tab, Enter turns it on or off and saves at once, `r` resets it). While it is off, a session's tab and the trust tab start PowerShell with `-NoProfile`.
- **Off for a new install, on for an upgrade:** a file without the setting is decided once at the console's start and saved: on when `last-run.json` records an earlier run (the install was used before, so nothing changes under its owner), off otherwise. A saved file always names it from then on, so the choice is never made again and a reset puts back off.
- **Unchanged:** the shell tab (a plain PowerShell in a worktree is the user's own shell) and the update tabs keep the profile; `cader here` opens no tab.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `settings`: a new setting kept in `config.json`, its default decided once by whether Cader ran before.
- `config-tab`: the PowerShell profile row, toggled by Enter.
- `session-attach`: a session's tab skips the profile while the setting is off.

## Impact

- **Implement with:** Opus at medium effort; a toggled setting copies the Diagnostic log row's path end to end, and the one new rule is the start's decision.
- **Code:** `Domain\Settings`, `Ports\UserConfig`, `Ports\IUserConfig` (whether a file is there but unreadable), `Ports\TabLaunch`, `Application\SettingsFile`, `SettingsReset`, `TabScripts`, a start-up decision class, the Config rows, view, wording and a toggle handler; `Infrastructure\JsonFileStore` and `Terminal\WindowsTerminalArguments`; `ConsoleComposition`.
- **A first start writes `config.json`:** a new install, or one whose file lacks the setting, saves it at its first start of this version; a hand-broken `config.json` is left as it is.
- **Release:** `Version` to 0.27.0-preview.3 and a `CHANGELOG.md` line; the user guide's Config tab section names the row.
- **Out of scope:** dropping the profile from the shell or update tabs; changing the "Cader session" Windows Terminal profile's own command line (Cader's tabs name their command, so it is never used for them); multiple Claude accounts.
