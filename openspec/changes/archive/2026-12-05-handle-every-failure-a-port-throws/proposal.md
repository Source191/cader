# Proposal

## Why

Step 6 of `openspec\implementation-plan.md`: six places where the 5 December 2026 review found a port's time-out or start failure escaping a catch that names only some of its failures. Five were confirmed with a failing test:

- **A launch:** `LaunchService` caught git's and the disc's failures but not git running out of time or failing to start, and `claude --bg` running out of time escaped `ClaudeCli` too, against the port's promise to answer a result. The wizard showed a generic failure, and `cader here` crashed.
- **The early fetch:** `BaseFetches` promises its task never faults, but git failing to start faulted it, which then failed the launch that joined it.
- **The hourly prune:** `OriginPruner` recorded only git's refusals, so a time-out faulted the scan's prune task every hour.
- **Finding Visual Studio:** vswhere running out of time or failing to start escaped `EditorLocator`, so f failed instead of saying Visual Studio was not found. A vswhere exiting with an error was already read as not found.

The sixth, `UiAutomationTabs` catching only `COMException`, is left unverified: Windows maps a refused window's `E_ACCESSDENIED` to `UnauthorizedAccessException`, but no test here can make UI Automation refuse.

**Implement with:** Sonnet 5.5 at high effort.

## What Changes

- **A launch that runs out of time, or whose git or claude will not start, fails with the reason,** in the wizard and in `cader here` (exit 1).
- **The early fetch never faults,** whatever git does.
- **A prune's time-out or start failure is recorded once,** like a refusal.
- **A vswhere that will not start or never answers means Visual Studio is not found.**

## Capabilities

### New Capabilities

None.

### Modified Capabilities

- `session-launch`: a time-out or start failure fails the launch with its reason.
- `folder-actions`: vswhere failing means Visual Studio is not found.
- `worktree-management`: a prune's time-out is recorded once and never faults.

## Out of scope

- `UiAutomationTabs`, until the owner sees an elevated Terminal refuse.
- Every other row of the implementation plan.

## Impact

- **Implement with:** Sonnet 5.5 at high effort.
- **Code:** `Application\Launch\LaunchService`, `Application\Launch\BaseFetches`, `Application\OriginPruner`, `Infrastructure\Claude\ClaudeCli`, `Infrastructure\Processes\EditorLocator`.
- **Release:** `Version` 0.27.0-preview.8 and a CHANGELOG line.
