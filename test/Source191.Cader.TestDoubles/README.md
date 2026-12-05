# Source191.Cader.TestDoubles

The fakes both test projects share, hand-written, one per boundary: the process runner, process registry, Windows Terminal, terminal console and console screen, transcripts, folders, state and settings, clipboard, desktop, editor locator, package versions, pull requests, Claude settings, crash file, the diagnostic log's files, terminal fragment and a diagnostic sink. They are the default double for a port; a test uses NSubstitute only where a fake would be worse (`.claude\rules\test-quality.md`). No test framework here.

- **Allocations:** Allocations.Of answers the bytes a synchronous call allocates on the current thread after a warm-up run, for the allocation-budget facts beside HandleCounts.

- **References Infrastructure:** `TemporaryGitRoot`, a real throwaway repository for the adapter tests, is built through the real process runner.
