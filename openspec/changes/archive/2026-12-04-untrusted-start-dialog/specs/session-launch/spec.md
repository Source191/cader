## MODIFIED Requirements

### Requirement: An untrusted workspace is reported, not opened
When starting the session fails because the repository's workspace is not trusted, Cader SHALL open no session tab and start nothing, and the status line SHALL say the repository, not a worktree made for the session, is not trusted yet and how to trust it.

#### Scenario: Workspace not trusted
- **WHEN** the user starts fix-tests with a description in Northwind.Orders, which Claude Code does not trust yet
- **THEN** no session tab opens, no session starts, and the status line reads `Could not start: Northwind.Orders is not trusted yet. Run claude in it and accept the trust prompt, then press n in Cader.` in red

#### Scenario: A new worktree made before the refusal
- **WHEN** the untrusted start was for a new worktree fix-tests, which git had already created
- **THEN** the status line names the repository Northwind.Orders, not the worktree, the worktree stays, and once the repository is trusted the next start of fix-tests from the wizard reuses it

## ADDED Requirements

### Requirement: An untrusted start shows how to trust the repository
While Cader's screen is in front, an untrusted start SHALL also show a Not trusted yet dialog naming the session and the repository, giving the repository's full path and three steps: open a tab there and run `claude`, accept the trust prompt and exit Claude Code, then come back to Cader and press `n`. Its Open a tab there SHALL open a Claude Code tab in the repository that starts no session; Close (Esc) SHALL leave the status line as it is.

#### Scenario: The dialog
- **WHEN** the start of fix-tests in Northwind.Orders is refused as not trusted while the console is in front
- **THEN** the Not trusted yet dialog shows `C:\Users\me\source\repos\Northwind.Orders` and the three steps

#### Scenario: Open a tab from the dialog
- **WHEN** the user presses Open a tab there
- **THEN** a green Trust Northwind.Orders tab opens in the repository running `claude`, with a message to accept the trust prompt, exit Claude Code and press n in Cader, and the status line says the same

#### Scenario: Close the dialog
- **WHEN** the user presses Esc
- **THEN** the dialog closes and the status line keeps the red line

#### Scenario: The console is not in front
- **WHEN** the refusal arrives while another dialog is open or another screen is shown
- **THEN** no dialog opens and the status line alone reports it
