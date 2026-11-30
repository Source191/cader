# Verified facts: the evidence

The rules in `.claude\rules` hold each verified fact about Claude Code, Terminal.Gui, Windows Terminal, Windows, winget and the checks as one short bullet: what is true, the date and version it was checked, and what Cader does because of it. Claude Code loads a rule whenever a file its paths match is read, so the rules stay small (`.github\scripts\Assert-ClaudeContextBudget.ps1`: 12 KB a file, 600 characters a line, 28 KB for the rules one file loads and 9 KB on average under `src`).

This folder holds what those bullets rest on: the measurements, run ids, probes, what was tried and ruled out, and the history of a decision. It loads only when read.

- **One file per area:** `docs\verified-facts\<area>.md` pairs with the rule or rules the table names, under headings that match their bullets or sections. Those rules were split from one each on 30 November 2026 (slim-claude-context), their bullets as they stood.
- **A new fact:** its bullet goes in the rule, with its date and version; anything more (the run, the numbers, the narrative) goes here under a heading the bullet names.
- **Moved, not rewritten:** the text here was moved from the rules on 22 November 2026 (slim-claude-context) as it stood, so its dates and versions are those of the original checks.

| File | Pairs with |
|---|---|
| [checks.md](checks.md) | CI workflows, the hand-off, smoke and contract checks |
| [mutation-testing.md](mutation-testing.md) | Stryker, the mutation workflow, the break score and the close-mutation-gaps ledger |
| [windows.md](windows.md) | `windows`, `terminal-settings`, `shell-execute` and `removing-worktrees`: Windows Terminal and ShellExecute |
| [windows-processes.md](windows-processes.md) | Windows processes, git fetches, .NET 11's process APIs |
| [winget.md](winget.md) | winget, wingetcreate and Arm Windows |
| [installing.md](installing.md) | `installing` and `updating`: the install script, the install kinds and the update tab |
| [terminal-gui.md](terminal-gui.md) | `terminal-gui`, `terminal-gui-dialogs` and `terminal-gui-drawing`: Terminal.Gui 2.5.0 and 2.6.0 |
| [console-screen.md](console-screen.md) | `console-screen`, `detail-pane`, `console-dialogs`, `worktree-rows`, `config-tab`, `console-refreshing`, `worktree-scanning` and `launch-progress`: the console |
| [claude-code.md](claude-code.md) | `claude-code`, `claude-accounts` and `claude-files`: the Claude Code CLI |
