# Cader

![Cader: every agent session in one tab, still there after a reboot. Beside it, the icon: two branches curving from one node into a C, with a star in its opening](https://raw.githubusercontent.com/Source191/cader/main/assets/header/readme-banner.png)

<a href="https://buymeacoffee.com/simonvane"><img src="https://cdn.buymeacoffee.com/buttons/v2/default-orange.png" alt="Buy me a coffee" height="40"></a> &nbsp; [![Built by Simon Vane](https://img.shields.io/badge/Built_by-Simon_Vane-0A66C2?style=for-the-badge)](https://www.linkedin.com/in/simonvane/)

Cader is said KAY-der. It is named after Cader Idris, the mountain where the giant Idris sat to watch the stars.

Five Claude Code sessions. A dozen terminal tabs. One of them finished ten minutes ago, another has been waiting for your permission since lunch, and you cannot remember which tab is which.

**Cader keeps every Claude Code session on Windows in one place:** one tab that lists every session on the machine, rings when one needs you, and opens any of them in its own coloured tab.

![The Sessions tab in Windows Terminal, with five coloured session tabs beside it. Eight sessions are listed in Northwind repositories and Cader's own: one needs input, two are working, two are idle, one completed, one failed and one stopped, with GitHub and Azure DevOps pull requests beside them. The detail pane shows that the selected session is waiting for permission to run dotnet test.](https://raw.githubusercontent.com/Source191/cader/main/assets/readme/sessions.png)

- **See every session at once:** grouped by repository, with its state and pull request, on GitHub or Azure DevOps, whether it was started here or not.
- **Start each in a fresh worktree:** sessions never trip over each other's changes.
- **One coloured tab per session:** Enter opens it, or switches to it when it is open.
- **Hear when one needs you:** the bell rings and its row turns amber; `w` selects it, and Enter opens it.
- **Close the terminal, keep the sessions:** they run under Claude Code's own supervisor, so they carry on with no terminal showing them, are still listed after a reboot and resume with one key.

## Why I built it

I wanted a tool that worked the way I work. I tried [Orca](https://github.com/stablyai/orca) and [Kepler](https://gitkraken.com/kepler) first, and there is a lot I like about both, but I live in the terminal, I want to stay there, and both do a great deal I was not interested in. By all means try the others, but give Cader a go too 😊

Built by [Simon Vane](https://www.linkedin.com/in/simonvane/).

## Support Cader

It is built in the gaps between rate limits. If it saves you ten minutes a day, a coffee now and then keeps it moving: every one goes towards the Claude plan it is built with, and if you use it every day, a small monthly membership is there too.

<a href="https://buymeacoffee.com/simonvane"><img src="https://cdn.buymeacoffee.com/buttons/v2/default-orange.png" alt="Buy me a coffee" height="40"></a>

<img src="https://raw.githubusercontent.com/Source191/cader/main/assets/support/buy-me-a-coffee-qr.png" alt="QR code for buymeacoffee.com/simonvane" width="120">

## Install

In Windows PowerShell or PowerShell 7, on Windows 10 or 11, with no administrator rights:

```powershell
irm https://github.com/Source191/cader/releases/latest/download/install.ps1 | iex
```

It first checks for what Cader needs (Windows Terminal, PowerShell 7, git and Claude Code 2.1.309 or later) and offers, once, to install any that is missing; git's and PowerShell 7's installers may ask for an administrator, but Cader's own install never does. It also asks about two optional tools, the GitHub CLI and the Azure CLI, which show pull requests from each host: say no to one you do not need. Then it installs the newest release in `%LOCALAPPDATA%\Programs\Cader`, the build for your machine (native on both x64 and Arm Windows 11), checks the download against the release and adds that folder to your PATH. On a first install it also offers to add Cader's Windows Terminal profiles and turn on Claude Code's terminal bell: press Enter to accept. Cader carries its own .NET; on x64 it needs a processor with the x86-64-v2 instructions (SSE4.2 and POPCNT, which Windows 11 already requires), as .NET 11 does.

To install the prerequisites yourself instead, use each one's own installer: [Windows Terminal](https://learn.microsoft.com/windows/terminal/install), [PowerShell 7](https://learn.microsoft.com/powershell/scripting/install/installing-powershell-on-windows), [git](https://git-scm.com/downloads/win) and Claude Code:

```powershell
irm https://claude.ai/install.ps1 | iex
[Environment]::SetEnvironmentVariable('Path', [Environment]::GetEnvironmentVariable('Path', 'User') + ";$HOME\.local\bin", 'User')   # puts claude on the PATH
```

Then skip the check:

```powershell
& ([scriptblock]::Create((irm https://github.com/Source191/cader/releases/latest/download/install.ps1))) -SkipPrerequisites
```

Restart Windows Terminal, run `claude` once to sign in, then open Cader from Windows Terminal's new-tab menu. It tells you when a newer release is out, and `U` shows what changed and updates it; running the install command again does the same. The [user guide](https://github.com/Source191/cader/blob/main/docs/user-guide.md#installing) covers the rest.

## Uninstall

```powershell
& ([scriptblock]::Create((irm https://github.com/Source191/cader/releases/latest/download/install.ps1))) -Uninstall
```

It removes Cader's Windows Terminal profiles, the program and its PATH entry, and asks once whether to remove your settings and history too: they stay unless you say yes. If it finds another copy of Cader it lists them and asks whether to remove them all. Add `-Everything` to that line to remove every copy, the settings and the history without a question. Your Claude Code sessions are never touched.

## Getting started

1. **Create a session:** open Cader from Windows Terminal's new-tab menu and press `n`. Choose a repository (the default is `~\source\repos`; change that on the Config tab), give the session a name and, if you like, a description, then press F5. It gets its own worktree and opens in a coloured tab named after it.

   ![Starting a session: n opens the new-session wizard, Northwind.Inventory is chosen, add-stock-alerts is typed as the name with a description, F5 opens the session in a purple tab, and back on the Sessions tab the new session is listed as working.](https://raw.githubusercontent.com/Source191/cader/main/assets/readme/new-session.gif)

2. **See your sessions:** the Sessions tab lists every session with what it is doing. Amber means it needs you, and the console's tab rings. Enter switches to a session's tab.
3. **Run several:** press `n` again for each piece of work; each gets its own worktree and tab, all in the one list.
4. **Close the terminal; your sessions stay:** closing tabs, Cader or Windows Terminal stops nothing. Start Cader again and every session is still listed, and Enter takes you back. After a reboot they show as stopped, and `R` resumes them all.
5. **Use the Cader profiles:** choose Cader from Windows Terminal's new-tab menu, or make it Terminal's startup profile so Cader opens every time. Session tabs open in the Cader session profile, with a bell of their own, so you can tell which one rang. See [notifications and profiles](https://github.com/Source191/cader/blob/main/docs/user-guide.md#notifications-and-profiles).

`?` on any tab lists every key, and the key bar shows the ones for the selected row.

Got your first session running? Buy me a slice of a Claude Max plan:

<a href="https://buymeacoffee.com/simonvane"><img src="https://cdn.buymeacoffee.com/buttons/v2/default-orange.png" alt="Buy me a coffee" height="40"></a>

## Learn more

- **User guide:** [docs/user-guide.md](https://github.com/Source191/cader/blob/main/docs/user-guide.md), every key, column, setting and command.
- **In the tool:** `?` on any tab, and a tooltip on every column header and key; `cader --help` for the commands.
- **What changed:** [CHANGELOG.md](https://github.com/Source191/cader/blob/main/CHANGELOG.md).
- **Privacy:** it sends nothing but a daily, anonymous request (and one when you press `U` with no newer release known) to GitHub for Cader's newest release and that release's changelog (turn it off on the Config tab), and the problem reports you choose to submit. It stores no credential and records nothing personal.
- **Security:** to report a vulnerability, see [SECURITY.md](https://github.com/Source191/cader/blob/main/SECURITY.md).
- **Contributing:** [CONTRIBUTING.md](https://github.com/Source191/cader/blob/main/CONTRIBUTING.md).
