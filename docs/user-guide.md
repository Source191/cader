# Cader user guide

Everything Cader does, in more detail than the [README](../README.md). In the console itself, `?` on any tab lists every key, column and detail line, and every column header and key in the key bar has a tooltip.

## Contents

- [Installing](#installing)
- [The console](#the-console)
- [Sessions](#sessions)
- [Worktrees](#worktrees)
- [Configuration](#configuration)
- [Notifications and profiles](#notifications-and-profiles)
- [Every key](#every-key)
- [Privacy](#privacy)
- [Troubleshooting](#troubleshooting)

## Installing

It runs on Windows 10 or 11. Install it from Windows PowerShell or PowerShell 7, with no administrator rights:

```powershell
irm https://github.com/Source191/cader/releases/latest/download/install.ps1 | iex
```

Restart Windows Terminal, run `claude` once to sign in, then open Cader from Windows Terminal's new-tab menu, or run `cader`.

- **What the script brings:** it checks for Windows Terminal, PowerShell 7, git and Claude Code 2.1.309 or later and offers, once, to install any that is missing (Claude Code with its own installer); git's and PowerShell 7's installers may ask for an administrator. With no one to answer, or when you say no, it says how to install each and installs Cader anyway. Cader carries its own .NET runtime.
- **Where it goes:** `%LOCALAPPDATA%\Programs\Cader`, added once to your user PATH. The script picks the build for your machine, checks the download's SHA-256 against the release, and changes nothing while a Cader from that folder runs.
- **Windows Terminal profiles:** on a first install the script offers to run `cader setup-terminal --yes` for you (Enter accepts), which adds the Cader profiles and turns on Claude Code's terminal bell ([notifications and profiles](#notifications-and-profiles)). An update never runs it, so profiles you removed stay removed and sounds you chose stay. After a winget install, or if you said no, run `cader setup-terminal` yourself.
- **Skipping the check:** `& ([scriptblock]::Create((irm https://github.com/Source191/cader/releases/latest/download/install.ps1))) -SkipPrerequisites`, for when you install the prerequisites yourself: [Windows Terminal](https://learn.microsoft.com/windows/terminal/install), [PowerShell 7](https://learn.microsoft.com/powershell/scripting/install/installing-powershell-on-windows), [git](https://git-scm.com/downloads/win), and Claude Code with `irm https://claude.ai/install.ps1 | iex` (then add `~\.local\bin` to your PATH).
- **Pull requests:** the GitHub CLI (`gh auth login`) or the Azure CLI (`az extension add --name azure-devops`, `az login`) fills in the PR column. Both are optional and each serves one host: the install script asks about each that is missing (No unless you say yes; their installers ask for an administrator), the Config tab's GitHub CLI and Azure CLI rows say where Cader found them, and without one the column stays blank, some BRANCH flags do not show and the Worktrees tab's pane says why. Restart Cader after installing one.
- **Upgrading:** it tells you when a newer release is out; `U` shows what changed and Update now (or Enter) updates it in a tab of its own, which runs the install script that came with your copy. With nothing newer, `U` shows what's new in the version you run. With Cader closed, running the install command again does the same, and Cader says so on its next start.
- **Uninstalling:** `& ([scriptblock]::Create((irm https://github.com/Source191/cader/releases/latest/download/install.ps1))) -Uninstall` removes Cader's Windows Terminal profiles, the program and its PATH entry, and asks once whether to remove your settings and history in `%LOCALAPPDATA%\Cader` too (No unless you say yes; adding `-RemoveSettings` says yes). Your Claude Code sessions are never touched.
- **Several copies:** copies installed in different ways share the settings, the history and the Windows Terminal profiles, so keep one; the Cader row under the Config tab's Setup heading names this copy and turns amber when it finds another. The install script stops when winget has already installed Cader, naming `winget uninstall --id Source191.Cader --exact --source winget`, and only warns when it updates a copy it installed before. The uninstall lists every copy it finds (its own, winget's, a local build) and asks once whether to remove them all; on No it removes only its own, keeping the settings and the profiles another copy uses. `-Uninstall -Everything` removes every copy, the profiles, the settings and the history without asking. winget removes its own copy, and the script says so when it could not. Claude Code, its settings and sessions, the prerequisites and a copy you extracted by hand are never touched.
- **By hand:** download `cader_<version>_win-x64.zip`, or `cader_<version>_win-arm64.zip` on an Arm machine, from the [latest release](https://github.com/Source191/cader/releases/latest), check it with `gh attestation verify <zip> --repo Source191/cader`, extract it to a folder of your own and add that folder to your PATH. The prerequisites are then yours to install, and `U` can only show what changed and the release page.
- **Previews:** each preview is a [GitHub prerelease](https://github.com/Source191/cader/releases) with the same zip; extract it to any folder and run `cader.exe` from there. It never replaces your installed copy.

Start Cader from an ordinary Windows Terminal tab, not inside a Claude Code session, which turns colour off in every tab Cader opens.

## The console

One Windows Terminal tab with three tabs of its own; Left and Right step between them.

- **Settings row:** Cader's version and memory, and Claude Code's version, with a warning when it is below 2.1.309. A newer release shows here too. Cader remembers Claude Code's version and shows it at once while Claude Code is unchanged; after an update it reads `reading` until `claude --version` answers.
- **Status line:** under the settings row while an action runs or has something to say; ✕ closes it, and a success clears itself after ten seconds.
- **Counts:** beside the tab titles, how many sessions are in each state, and the automated runs (Agent SDK and `claude -p`) with their memory.
- **Detail pane:** under the table, what the selected row does not show, read once the selection stops on a row.
- **Key bar:** the keys for the selected row; click one to press it.

### The Sessions tab

Every Claude Code session on the machine, whether it was started here or not, grouped by where it runs: an orange heading names each repository (or, outside a repository, the folder's label, after folder gone: when the folder no longer exists), with a faint rule across the line, and its sessions sit beneath it. Repositories run A to Z, ignoring case, and folders outside any repository come after them. Within a group the sessions needing input come first, then working, idle, completed, failed and stopped, the most recently started first within each. A session needing input in a repository late in the alphabet can sit below the visible rows, so the counts beside the tabs still say how many need input. The arrow keys step over the headings, and a filter keeps a heading only while one of its sessions matches.

| Column | What it shows |
| --- | --- |
| NAME | The session name given at launch, or the folder name for an unnamed one; it takes the width the other columns leave, and a long name is cut at its end |
| TAB | A block in the tab's colour while a Cader tab shows the session; ▯ grey for a plain `claude` in its own terminal |
| STATE | ◐ needs input (amber), ● working (cyan), ○ idle (white), ✓ completed (green), ✗ failed (red), ■ stopped (grey), ? unknown (grey) |
| PR | Its pull request: #123 on GitHub (open, draft, merged, closed), !123 on Azure DevOps (active, draft, completed, abandoned); a finished one from before the branch was created (as git's reflog records it) is not shown, so a reused branch name starts blank |
| ACCOUNT | The label of the Claude account the session belongs to: ● before it for the account logged in now, ? for one Cader has not yet seen logged in, blank when Claude Code did not record it (sessions from before Claude Code 2.1.325) |
| AGE | Time since the session started |

The detail pane shows, in its left column, what the session is waiting for, its folder, worktree, branch and changes (changed files, unpushed commits, the last commit), and in its right column when it started and was last prompted, its session id, its tab and its memory (`m` for the breakdown). Beneath them the Account line gives the session's account in full (label, email and organisation) and says whether it is logged in now, or which email to log in as (`/login` in any Claude Code session) before you resume, rename or adopt it, and the Description line what you said it is for.

### The Worktrees tab

Every git worktree under your repository roots, with or without a session, grouped under an orange heading for each repository, A to Z ignoring case (a leftover under the repository it belonged to, an empty leftover under its root); within a group the worktrees come first, then the repository's branches that have no worktree. The arrow keys step over the headings, and a filter keeps a heading only while one of its rows matches:

- **Branch rows (⑂ branch):** a local branch checked out neither in the main checkout nor in any worktree, except the one that tracks origin's default branch.
- **Origin rows (○ origin):** a branch only on origin, with no local branch of its name, whose newest commit is yours (by your git `user.email`) and which is flagged left behind or closed. It appears a scan after its pull request has been looked up.

The first scan fills the table from the top: a repository's rows show once it and every repository before it by name have been read, and the waiting words count the repositories read (`Scanning worktrees: 23 of 55 repositories`). A later scan that reads more than one repository again, such as F5's, counts them in the table's title and leaves the rows as they are until it returns.

| Column | What it shows |
| --- | --- |
| WORKTREE | The folder's slug, or its label when not named after its repository; on a branch or origin row, the branch. The heading above names the repository |
| HEALTH | ✓ ok, ◆ locked (by another tool), △ orphan (a folder git has forgotten), ✗ broken (registration or owner gone), □ empty (a leftover folder), ↗ elsewhere (a worktree of a repository outside the roots), ⑂ branch (no worktree), ○ origin (only on origin) |
| BRANCH | The branch's most urgent flag: ▲ left behind (red: work after its pull request merged that main lacks), ✗ gone (amber: deleted on origin), ✗ closed (amber: its pull request closed without merging), · no PR (grey: none on its host); blank when none applies or the pull request is not yet known |
| LAST COMMIT | Time since the last commit |
| SESSION | The session running in it, if any |

Gone and origin rows are read from git's records as of the last fetch, and the scan itself never fetches. When a repository shows an origin row, Cader prunes its records of origin's branches afterwards (`git remote prune origin`, at most once an hour per repository, never prompting), so a branch deleted on GitHub leaves the tab by itself within a refresh or two, and a local branch whose upstream was deleted then reads ✗ gone. A branch is left behind only when its shown pull request has merged and the branch has commits that the pull request's head commit does not contain and whose changes origin's default branch lacks, so a squash merge, a branch rebased before its merge and a branch moved forward to main after it are judged correctly. Merge commits never count. In a repository that records no default branch for origin (no `origin/HEAD`; `git remote set-head origin -a` sets it), every commit after the head counts. Nothing reads · no PR or ✗ closed while the pull request cannot be looked up (no origin, the CLI missing or signed out).

The detail pane gives the health's reason in full, the branch and whether it is merged into origin's default branch (or, when BRANCH flags it, the flag's reason, such as `1 commit after #298 merged`), the pull request, the folder and when Cader created it. For a branch or origin row it gives the repository instead of the folder, and the branch's unpushed commits.

### The Config tab

The settings (see [Configuration](#configuration)), then a Setup heading with what the console reads but does not change: how this copy of Cader was installed and any other copy, the settings file, the Windows Terminal profiles, Claude Code's terminal bell, the GitHub and Azure CLIs and the last update check. Enter on a setup row says how to change it. Once Cader has seen a Claude login, an Accounts heading lists each account (see [Accounts](#accounts)).

## Sessions

- **Start one:** `n` opens the new-session wizard. The list is grouped: Recent (the repositories you used last), Folders (no repository) (each repository root, for work across repositories) and Repositories (the rest, alphabetically); the selection steps over the headings. Type to filter the list and press Enter, type a name and, if you like, a description beside it, choose where (a new worktree, or the repository's current branch) and, for a worktree, what it branches from and what happens before it does (Fetch origin, Pull default branch or Nothing; see Before branching under [Configuration](#configuration)). A folder choice starts the session in the folder itself, whatever Where says, and fetches nothing. A repository or folder Claude Code does not trust yet is listed with `(not trusted yet)`, and with it selected F7 (Trust in Claude Code) opens a Claude Code tab there for its trust prompt while the wizard stays open with what you typed; accept the prompt, exit Claude Code and come back, and the mark goes within a few seconds. Cader reads this from Claude Code's own records and never changes them, and F5 still tries, as Claude Code has the last word. Enter moves between the fields; F5 starts the session and opens it in a coloured tab named after it, where it waits at its own prompt for your first message.
- **While it starts:** the status line names the step the launch is on and how many it has, such as `Starting fix-123: starting Claude Code (3 of 4)...`: fetching or pulling origin's default branch (`fetching origin/main`), creating the worktree, starting Claude Code and opening its tab, so a slow step shows as itself. A launch with nothing to fetch counts three steps, and one with no new worktree two. The tab opens as soon as Claude Code has started the session, before the session is listed; its row appears with the tab's colour once the sessions are listed again, straight after the launch. Cader's own timed refreshes and the refreshes for changes it notices wait until the launch ends, then run once, so they never slow it down; F5 still refreshes at once.
- **Fetched early:** once you press Enter on a repository, or move on from the list, and the form says a new worktree from origin's default branch with Fetch origin or Pull default branch, Cader starts that branch's fetch while you type the name. F5 waits for it when it is still running, uses it when it finished within the last minute, and fetches again otherwise. It only updates `origin/main` (or whatever origin's default branch is); Pull's fast-forward still waits for F5, and moving the cursor through the list fetches nothing.
- **Where it runs:** a new worktree goes to `<worktree root>\<repository>-<name>` on a branch named after the session, so sessions never trip over each other's changes. The gitignored files a `.worktreeinclude` at the repository's root names are copied in, as Claude Code does.
- **Open it:** Enter opens the session in its own tab, or switches to that tab when it is already open.
- **Run several:** each `n` is a new session in its own worktree and tab. They are all in one list, with the ones waiting for you in amber.
- **Close the terminal, keep the sessions:** sessions Cader starts are background sessions under Claude Code's own supervisor, so closing a tab, Cader or Windows Terminal stops nothing. Start Cader again and every session is listed; Enter reattaches.
- **After a reboot:** sessions show as stopped; `R` resumes every stopped or failed session shown, each in its own tab. Filter first with `/` to resume only some.
- **Stop:** `x` stops a session; it stays listed and can be resumed.
- **Describe:** `i` says what a session is for, changes that or, left blank, takes it away, without restarting anything; the wizard's Description box does the same for a new one. It is one line of at most 200 characters, shown whole when the pointer rests on the row and on the detail pane's Description line, and `/` finds it. It stays with the session through a stop, a rename, a resume and `b`, and goes with `d`, or once the session has not been listed for 30 days; `/bg` gives a session a new id, so a description does not follow it there. It is kept in `%LOCALAPPDATA%\Cader\session-descriptions` and nowhere else: never logged, reported or given to Claude Code.
- **Rename:** `r` gives a session a new name. It restarts under the new name and keeps its conversation.
- **Delete:** `d` deletes a session, and its worktree too when no work would be lost: never one with uncommitted changes, unpushed commits, a lock or another live session.
- **When its folder has gone:** a session whose folder was deleted sits under a heading reading folder gone: and the folder's label, after the repositories, and its detail pane says so too, and resting the pointer on its row says so. Enter (on one without a process), `r` and `R` leave it alone, because a resume cannot land in a folder that no longer exists; `d` deletes it.
- **Adopt:** `b` moves a plain `claude` started in its own tab under Cader's supervision, so it survives the tab closing.
- **Jump to a waiting session:** `w` selects the next shown session that needs input after the selected row, wrapping to the top, so Enter then opens it; with none, the selection stays and the status line says so. The filter narrows which rows it steps through.
- **Close empty tabs:** `C` closes the tabs of terminal sessions that were never sent a message.
- **From a folder you are already in:** `cader here [name] [--description <text>]` (`-d` for short) starts a supervised session there, on the current branch, in the same tab, and lists it on the Sessions tab with its description. Ctrl+Z detaches; the session keeps running.

## Worktrees

- **Remove:** `d` removes a worktree, refused when it holds work that would be lost. `D` removes it whatever it holds, after you type its name.
- **Delete a branch row's branch:** `d` asks before deleting the local branch when every commit on it is on a remote branch or inside its merged pull request, and otherwise says how many commits would be lost. `D` deletes it whatever it holds, after you type the branch's name. Neither ever deletes a branch on origin, so both refuse on an origin row.
- **Keys on a branch or origin row:** `p` opens its pull request, `c` copies the repository's folder and `P` prunes the repository, as on any row; `n`, `o`, `f`, `s` and Enter only say the branch has no worktree.
- **Folder in use:** when a tab or program still has the worktree's folder open, Cader waits a few seconds for it, then removes the worktree and deals with its branch anyway. A folder still held is left behind, empty, and listed as □ empty, so `d` deletes it once that tab or program is closed.
- **Prune:** `P` prunes the stale worktree registrations of the row's repository.
- **New session here:** `n` starts a session in the worktree, on the branch checked out there.
- **Shell:** `o` opens a PowerShell tab in the worktree's folder.
- **Open its session:** Enter opens the worktree's session in its own tab, or switches to it.

### Tidying up

`T`, on the Sessions or Worktrees tab, lists in one dialog everything that looks finished, whatever the filter: worktrees and branches whose branch is gone, closed or merged, leftover folders, and stopped sessions whose folder has gone. Removing the ticked lines takes one Enter.

- **Ticked to start with:** only lines that lose nothing. A line that would delete a stopped session, lose ignored files outside build output (bin, obj, .vs, TestResults) or that finished within the last day says so and starts unticked; Space ticks it.
- **No box:** a line that would lose changes, commits on no remote branch or files git no longer tracks needs `D` on the Worktrees tab, and a locked worktree or one with a session running cannot go, so neither can be ticked.
- **What goes with a worktree:** its stopped sessions are deleted first, then the worktree, then its branch. Branches on origin are never touched.
- **Checked again:** each line is judged again as it is removed, so one that changed since the scan is kept, and the status line names it and says why.

## Configuration

The Config tab edits the settings, which are kept in `%LOCALAPPDATA%\Cader\config.json` and read again on every scan and refresh, so a change applies at once.

- **Repository roots:** the folders searched for git repositories; `~\source\repos` until you change it. Enter edits every root, one per line, and F3 browses for a folder.
- **Worktree root:** where new worktrees go; a `worktrees` folder beside the first root until you change it.
- **Open folder with:** the program `f` opens a row's folder with: VS Code, Visual Studio, Rider or a program of your own (F3 browses for it).
- **Default base:** new worktrees branch from origin's default branch or from HEAD. A branch from origin's default branch is updated first, as Before branching says.
- **Before branching:** what happens before a new worktree branches from origin's default branch; the wizard's Before branching choice starts on it and changes it for that one session. It does nothing for a base of HEAD or a session on the current branch, and `cader here` never updates anything.
  - **Fetch origin (the default):** fetches that one branch, so the session starts on an up-to-date base. It never prompts: a remote that needs signing in fails at once, and an SSH key that needs a passphrase waits for up to a minute, so use an SSH agent.
  - **Pull default branch:** fetches, then fast-forwards your local branch of the same name too. It only ever fast-forwards, and git refuses when your local changes or commits are in the way, but it does change the files of the checkout that has the branch, so it can change files under a session running there. A branch checked out in another worktree is left alone and the status line says so.
  - **Nothing:** the old behaviour; the worktree branches from origin's default branch as of your last `git fetch`.
  - **When it does not work:** the session still starts, from the branch as last fetched, and the status line says what failed. If origin's default branch has been renamed, run `git remote set-head origin --auto` in the repository.
- **Default place:** where the wizard starts a session: a new worktree, or the repository's current branch.
- **PowerShell profile:** whether a session's tab and the trust tab run your PowerShell profile before Claude Code; Enter turns it on or off at once. Off opens them sooner, and a session loses nothing, as its environment comes from Claude Code, not the tab; a tab whose attach fails is left at a plain prompt. Shell and update tabs always run the profile. It is off for a new install, and on for a Cader that ran before until you turn it off.
- **Sessions refresh:** how often the Sessions tab lists the sessions on its own, in whole seconds from 0 to 3600; every 30 seconds until you change it (a value you saved earlier is kept; `r` resets it). The list also refreshes within about two seconds of Claude Code recording a session starting, ending or changing state, whichever tab is shown, so the timer is only a safety net and the longer default costs nothing you can see. 0 turns the timer off: the list still refreshes as the console opens, when Claude Code records a change, after an action and on F5.
- **Worktrees refresh:** how often the Worktrees tab rescans while it is shown, in whole seconds from 0 to 3600; every 15 seconds until you change it. The worktrees are also rescanned within about two seconds of a worktree being added or removed, a branch being checked out, or a folder appearing in or leaving a repository root, even while the tab is hidden, so the tab is up to date when you show it; the timer is a safety net for what that cannot see, such as commits and fetches. 0 turns the timer off: it still rescans when shown, when git records such a change, after an action and on F5. A slow scan of many repositories is never joined by another, and changes in a burst start at most one scan a second.
- **Check for updates:** whether to ask GitHub for a newer release, once a day (while Cader is open too) and when you press `U`.
- **Diagnostic log:** whether Cader also writes its diagnostic log to a file, named on the Diagnostic log file row; Enter turns it on or off at once. It is off until you turn it on.

**Resetting:** `r` puts the selected setting back to its default (any repository root resets them all) and `R` every setting, each after asking with the value now and the default. The accounts, recent repositories and created worktrees stay. By hand: quit every Cader, copy `%LOCALAPPDATA%\Cader\config.json` somewhere, then delete a setting's line, or the whole file for every default. `config.json` leaves out each setting that is its default, but for the roots, the worktree root, the editor and the PowerShell profile, so a later default reaches you unless you chose another value; one saved by an earlier Cader still names them all until you reset it.

Saving a changed Sessions refresh or Worktrees refresh asks first, saying what the new interval costs or what would show later, with Save and Keep editing.

Under the Setup heading the grey rows are read, not edited. **Claude folder** names the folder Cader reads Claude Code's transcripts and settings from, `~\.claude` unless Cader was started with `CLAUDE_CONFIG_DIR` set to a full path (the row says when it came from there, and when the value was not a full path, such as a relative or `~` one, and so was not used); the Claude bell row and `cader setup-terminal` read and write that folder's `settings.json`. **Settings file** and **Diagnostic log file** show the full path of `config.json` and of `%LOCALAPPDATA%\Cader\cader.log` as plain text you can select and copy from the terminal; the log row also says whether the log is on or off and the file's size (KB below 1 MB, then MB to one decimal), or that nothing has been written to it yet. When `cader.log` reaches 10 MB it becomes `cader.log.1` and a new one starts; while that older file exists a **Diagnostic log file (older)** row after the log row shows its size and path. Every row answers `c` (copy the path) and `f`: on the Settings file and both diagnostic log file rows `f` opens the file itself in the editor chosen above (a log that does not exist yet is reported, and Diagnostic log turns it on), and on any other row it opens the folder. `d` on either diagnostic log file row clears the log: it asks first, naming each file and its size, then deletes `cader.log` and `cader.log.1` and says how much went. The events a problem report carries are kept, and while Diagnostic log is on a new `cader.log` starts with the next event; a file another program has open is kept, and the status line says to try again.

### Accounts

Cader reads who is logged in to Claude Code with `claude auth status` when it starts and then at most once every 15 minutes (once a minute while a listed session's account is not yet seen, or after a failed read), and remembers each account it sees in `%LOCALAPPDATA%\Cader\accounts.json` under a short label: `1` for the first, `2` for the next, and so on. Each session's transcript records the account it was started under, which the Sessions tab's ACCOUNT column shows by that label.

The Config tab's Accounts rows are the legend: each shows the label, the account's email and organisation, and logged in now for the current one. Enter on a row renames its label (1 to 8 characters, and no two accounts may share one in any case), for example to `work` or `personal`.

- **Two logins in one organisation:** Claude Code names only the organisation of the current login, so two seats in the same Team or Enterprise organisation share one label.
- **Not seen yet:** a session whose account Cader has never seen logged in shows `?`; log in as that account once (`/login` in any Claude Code session) and Cader names it within a minute.
- **Forgetting an account:** edit or delete `accounts.json` while Cader is closed.

## Notifications and profiles

`cader setup-terminal` is the one step that sets up both bells and the profiles; the install script offers to run it on a first install:

- **The Cader profile:** a Windows Terminal profile that starts Cader, with its own bell and icon. Choose it from the new-tab menu, or make it Windows Terminal's startup profile to have Cader open every time.
- **The Cader session profile:** the profile every session tab opens with, with a different bell, so you can tell Cader's bell from a session's.
- **Claude Code's terminal bell:** it sets `preferredNotifChannel` to `terminal_bell` in `~\.claude\settings.json`, so a session's tab rings when it finishes or pauses for permission while you are away.
- **Cader's own bell:** the console's tab rings when a background session starts waiting for you, and its row turns amber.

Restart Windows Terminal afterwards. It shows what it will write and asks first; `--sound` and `--session-sound` choose your own `.wav` files, `--yes` writes without asking and `--remove` removes the profiles and the entries setup added to Terminal's settings file. There are no toasts and no Claude Code hooks.

It leaves Windows Terminal's own settings file alone, with one exception: if you deleted a Cader profile in Windows Terminal's settings, Terminal keeps it hidden however often the profiles are written, so `setup-terminal` shows the one-line entry that brings it back and, if you agree, adds it to Terminal's profile list, leaving everything else in the file, comments included, as it was. Terminal shows the profile again as soon as it reads the file, with no restart.

Before it changes Terminal's settings file, setup keeps a copy of it as it was beside it, named `settings.json.<date>T<time>.cader.backup` with the UTC time, and names the copy; copy it back over `settings.json` to undo the change. It writes nothing, and says why, when:

- **The file is a link or read-only:** as a dotfiles set-up or a locked-down machine makes it; setup gives the entries to add or take out by hand.
- **Terminal changed the file meanwhile:** most likely you saved Terminal's settings while setup was writing; run the command again.
- **The new file does not check out:** setup reads the new file back first, and its profile list was not exactly the old one with the entries added or taken out, as happens when the file names `profiles` twice.

`--remove` also takes out of Terminal's settings file each entry setup added, after showing them and asking (`--yes` answers for you), and only an entry that still has exactly the four properties setup wrote: if you customised the profile in Terminal, its entry has more and is left alone.

## Every key

The key bar shows the keys for the selected row. Left and Right switch tabs on every tab, `<` and `>` scroll a table too wide for the terminal, F5 refreshes the shown tab now (Sessions lists the sessions, Worktrees rescans, Config rereads the setup; nothing starts while that tab is already refreshing, which a dim ↻ after its counts shows), and `U` (update) and `!` (report a problem) work everywhere.

| Key | Sessions | Worktrees | Config |
| --- | --- | --- | --- |
| Enter | Open in its own tab, or switch to it | Open its session's tab | Edit the setting, or say how to set up |
| n | New session | New session in this worktree | |
| r | Rename (restarts the session) | | |
| x | Stop | | |
| d | Delete, and its worktree if nothing is lost | Remove, or delete a branch row's branch (refused when work would be lost) | |
| D | | Force remove, or delete a branch row's branch, after typing its name | |
| R | Resume every stopped or failed session shown | | |
| P | | Prune stale registrations | |
| w | Select the next session that needs input | | |
| C | Close tabs of unused terminal sessions | | |
| T | Tidy up whatever looks finished | Tidy up whatever looks finished | |
| b | Adopt a terminal session | | |
| o | | Open a PowerShell tab there | |
| m | What its memory is made of | | |
| c | Copy the folder path | Copy the folder path | Copy the path |
| f | Open the folder in your editor | Open the folder in your editor | Open the folder, or the settings or log file |
| s | Open its solution | Open its solution | |
| p | Open its pull request | Open its pull request | |
| / | Filter | Filter | Filter |
| Esc | Clear the filter | Clear the filter, or back to sessions | Clear the filter, or back to sessions |
| ? | Help | Help | Help |
| q | Quit; sessions keep running | Quit | Quit |

## Privacy

It sends nothing but a daily, anonymous request (and one when you press `U` with no newer release known) to GitHub for Cader's newest release and that release's changelog (turn it off with Check for updates), and the problem reports you choose to submit. It stores no credential and records nothing personal: its diagnostics are numbers, durations, versions and names of its own, never a path, a prompt or program output. The accounts it remembers (email, organisation and label) stay in `accounts.json` on your machine and never reach the diagnostic log or a problem report.

## Troubleshooting

- **Report a problem:** `!` previews the diagnostics it would send, then opens a GitHub issue with them filled in; nothing is sent until you submit it. A report holds the latest diagnostic events kept in memory (whether or not Diagnostic log is on), the last crash and the counts: the child programs, the refreshes, the stalls and how many handles and how much private memory Cader holds now. Cader never attaches cader.log to a report. cader.log is a separate, longer history that rolls at 10 MiB: open it with f on the Diagnostic log file row (Config tab), then give it to Claude or attach it to the issue by hand.
- **After a crash:** `%LOCALAPPDATA%\Cader\last-crash.log` is written; the next problem report includes it.
- **A diagnostic log:** turn on Diagnostic log on the Config tab to keep one in `%LOCALAPPDATA%\Cader\cader.log`; the Diagnostic log file row shows its path and size, `f` opens it, and `d` clears it and `cader.log.1` when you want a log that holds only the problem you are about to reproduce. Every 10 minutes, and when Cader exits, it also writes its counts, ending with a process now line that gives the handles and private memory Cader holds at that moment, so a console that grows over a day shows it between two marks.
- **The Cader profiles do not appear after `cader setup-terminal`:** they were deleted in Windows Terminal's settings, and Terminal keeps a deleted profile hidden. The Config tab's Windows Terminal profiles row says so; run `cader setup-terminal` again and it offers to show them.
- **Monochrome tabs:** Cader was started inside a Claude Code session; start it from an ordinary tab.
- **"Workspace not trusted":** Claude Code asks for trust once per repository, and only in a session you start yourself, so Cader starts nothing and opens no session tab. A Not trusted yet dialog names the repository and its full path (a new worktree inherits the repository's trust, so the repository is what to trust) and lists the steps; **Open a tab there** opens a green Trust tab in the repository running `claude`. Accept the trust prompt, exit Claude Code, then come back to Cader and press `n` again. Close (Esc) leaves the same advice on the status line in red. A new worktree Cader already made is kept and used by the next start.
- **Security:** to report a vulnerability, see [SECURITY.md](../SECURITY.md).
