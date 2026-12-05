# Design

## Decisions

- **Name each failure the port can throw, not `Exception`:** `ProcessTimedOutException` and `Win32Exception` join the catches that named only git's or the disc's, so a bug of Cader's own still surfaces.
- **`ClaudeCli.StartBackgroundAsync` answers `StartResult.Failed`** for a time-out or a start failure, as `IClaudeCli` promises that the start answers a result. A timed-out start may still have started a job; the failure's words say it ran out of time, and the next refresh lists any job that did start.
- **`StartSessionHandlerShould.ReleaseTheHoldWhenTheLaunchThrows`** made the launch throw with a time-out, which is now an outcome; it throws an `InvalidOperationException` instead, which still escapes.
- **`UiAutomationTabs` is left as it is:** the row is unverified (`proposal.md`).

## Risks

None beyond the rows' own.
