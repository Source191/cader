# Changelog

What changes in each release of Cader, written for the people who use it. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and versions follow [Semantic Versioning](https://semver.org/). Internal lists changes nobody using Cader can see; Cader never shows it in its What's new dialog, and shows the Unreleased section only before an update to a preview.

## Unreleased

### Added

- T, on the Sessions or Worktrees tab, opens a tidy-up dialog listing everything that looks finished: worktrees and branches whose branch is gone, closed or merged, leftover folders and stopped sessions whose folder has gone. What loses nothing starts ticked, and one Enter removes the ticked lines, each checked again as it goes; a worktree's stopped sessions and its branch go with it, and branches on origin are never touched (#493)
- A PowerShell profile setting on the Config tab: turn it off and a session's tab, and the trust tab, open without running your PowerShell profile first, so they open sooner; a session loses nothing, as Claude Code gives it its environment. It is off for a new install and stays on for a Cader that ran before until you turn it off; shell and update tabs always run the profile (#482)
- The new-session wizard marks a repository or folder Claude Code does not trust yet with (not trusted yet), and with it selected the hint line says how to trust it, so you know before typing a name. Cader only reads Claude Code's own trust records and never changes them; F5 still tries, as Claude Code has the last word (#441)
- F7 (Trust in Claude Code) in the new-session wizard opens a Claude Code tab in a marked repository for its trust prompt, while the wizard stays open with what you typed; once the prompt is accepted the mark goes within a few seconds (#442)

### Changed

- The Config tab shows each account by its label alone, as the Sessions tab does: Home or 1 rather than Account Home or Account 1 (#489)

### Fixed

- Installing or updating to a preview now takes the newest preview, not whichever one GitHub happens to list first, so a preview install no longer lands on an older preview (#486)
- The diagnostic log names a failure from an async lambda without a stray `<`, a problem report's count lines keep their own order of leaving out while runs are counted, and a report whose crash line alone is too long is cut to fit the page address rather than failing to open (#465)
- An emoji is no longer cut in half where a name or commit is shortened, a new worktree's folder and branch take at most 40 characters of the session's name and never a Windows device name such as `con`, `cader here` at a drive root names the session for the drive, the detail pane labels its more line when no commit is listed, and a prerelease Claude Code version is recorded in the diagnostic log (#464)
- Questions, the rename prompt and the force warning now wrap a long branch, repository or session name instead of cutting it, Enter in a question presses its first button as intended, a line break in a status message starts a new row, and the selected row stays on screen when rows arrive above it (#463)
- A newer release found while the screen redraws is no longer lost, the daily update check runs again after the clock is moved back, f picks the newest Rider by its build wherever it is installed, and a session in a git submodule is placed in the submodule rather than its superproject's `.git` folder (#462)
- A logged-out Claude Code now reads as logged out rather than unknown, a fork's pull request no longer shows on a branch of the same name, an Azure DevOps branch with an unusual name and no pull request says so, and a branch whose own pull request lookup failed is tried again after three minutes rather than fifteen (#461)
- A session whose tab Windows Terminal refuses is now reported as started or renamed, so a retry no longer starts a second session; Enter opens its tab at once instead of saying it cannot be found for a minute, a release found is offered when its record cannot be written, and a resume that fails silently names claude's exit code (#460)
- A git or claude that runs out of time or will not start now fails a launch with its reason instead of a crash in `cader here` or a generic failure in the wizard; the early fetch, the hourly prune of origin's branches and finding Visual Studio no longer let a time-out or a start failure escape (#459)
- Untidy data no longer crashes Cader or empties a listing: two sessions under one session id, a loop of parent process ids, a `null` or wrongly typed row from `claude agents`, a wrongly typed pull request row, a projects folder Windows will not list and a repository root that cannot be read (#458)
- Cader ends a process only while it is the one it confirmed, never another given its id; `.worktreeinclude`'s `!` lines now keep files out of a new worktree, and nothing is copied through a link in it; a child keeps a `CLAUDE_CODE_*` or other variable the user set for their account; and a custom editor named with a trailing dot, such as `edit.cmd.`, is refused as the batch file Windows runs it as (#457)
- Saving a setting no longer changes another: a custom editor's argument holding a double quote, or an empty one, is kept through any save; a toggle or reset still being written when a setting's dialog opened is no longer undone by its save; and a repository root listed twice in `config.json` is read once, so it no longer stops every setting's dialog saving (#456)
- A `config.json` Cader cannot read, such as one with a typo from a hand edit, is no longer overwritten with every default by the next save: the save is refused and the status line says to fix or remove the file; one bad entry in `accounts.json` no longer loses every remembered account; forgetting a record whose file is read-only no longer fails; and turning on the terminal bell no longer leaves `settings.json.cader-tmp` beside Claude Code's settings when the file cannot be replaced (#455)
- Removing a worktree keeps work it used to lose: deleting a session keeps its worktree while another session is working in it (or when the sessions cannot be listed), a worktree of another repository under `.claude\worktrees` is no longer an orphan that force-remove deletes, a locked worktree whose drive is not plugged in stays locked instead of being pruned, force-remove is refused when a session appeared while you typed the name, and a leftover folder that was deleted is reported as deleted when the prune after it fails (#454)
- The install script no longer stops when a copy of Claude Code it finds will not start, such as a winget copy Windows refuses to run: it checks the copy Cader runs, the one Claude Code's own installer puts in your profile first, and lists one that will not start as missing, with its path, and offers Claude Code's installer (#451)

### Internal

- A full mutation run's gaps are closed: tests for what it showed untested, plainer code where no test could tell a change apart, and the hidden `claim-tab` command without the description nothing showed (#476)
- Every multi-line text Cader shows is written as it reads, in one raw string literal normalised to line feeds, and two facts keep it so; no text changes (#447)
- Bump Microsoft.Extensions.FileSystemGlobbing and 5 others (#484)

## 0.26.0 - 2026-12-04

### Changed

- U opens What's new at once with Update now as the default, so Enter updates; with no newer release known it shows what's new in the version you run while it asks GitHub, and the answer goes on the status line (#448)
- After an update made outside Cader, such as running the install command again or winget, the sessions load straight away and the status line says Cader was updated and to press U to see what's new, rather than What's new opening first; an update made with U says nothing more on its first start (#448)
- The update tab clears the shell's start-up text and says which version it updates to which while it waits for Cader to close (#448)
- On a copy installed by hand, Update now opens the release page to download the new version (#448)

### Removed

- The Release page button in What's new: a copy that cannot update itself opens the page from Update now, and notes that could not be read give the page's address (#448)

## 0.25.1 - 2026-12-04

### Changed

- When Claude Code does not trust the repository yet, a Not trusted yet dialog now says so, giving the repository's full path and the steps to trust it, and its Open a tab there opens a Claude Code tab in the repository for the trust prompt; the status line names the repository rather than a new worktree's folder, and both say to come back to Cader and press n (#446)

## 0.25.0 - 2026-12-03

### Removed

- The new-session wizard has no opening prompt, and cader here no longer takes -p or --prompt: a session starts waiting at its own prompt, so type your first message in its tab. Launch drafts, F6 and F8 in the wizard, and the trust tab are gone with it; a launch-drafts folder an earlier version left in %LOCALAPPDATA%\Cader is no longer read and can be deleted (#440)

### Changed

- When Claude Code does not trust the repository yet, Cader starts nothing and opens no tab; the status line says to open a tab there, run claude and accept the trust prompt, then press n again. A new worktree it already made is kept and used by that next start (#440)
- The new-session wizard is four rows shorter, so its repository list shows more rows, and it opens on a terminal 26 rows tall (17 for a fixed folder) (#440)
- What's new for a release that changed only Cader's internals says it brought tests, build and code quality improvements and that Cader works as before, rather than "No changes you would notice" (#439)

## 0.24.3 - 2026-12-03

### Internal

- The launch drafts, the wizard's drafts, the start-draft command and the checked-age wording are held by facts that kill every mutant the 0.24.0 and 0.24.1 release runs left, and the conditions no fact could tell apart are gone (#438)

## 0.24.2 - 2026-12-03

### Fixed

- When Claude Code does not trust the repository yet, the tab Cader opens is the session's own, titled with its name and in a session colour, and the session starts there as soon as you accept the trust prompt: Claude Code closes by itself, so there is no need to exit it (#437)

## 0.24.1 - 2026-12-02

### Added

- cader here takes a description with -d or --description, as the wizard's Description box does (#436)

### Fixed

- An opening prompt and description typed in the new-session wizard are no longer lost when Claude Code does not trust the repository yet: accept the trust prompt in the tab Cader opens and exit Claude Code, and the session starts in that tab with them. What the wizard held is kept as a draft until its session starts, so n after a failed start opens on it, filled in and titled with when it was saved; F8 discards it and F6 steps through several (#436)

## 0.24.0 - 2026-12-01

### Added

- A first install with the install script offers to add Cader's Windows Terminal profiles and turn on Claude Code's terminal bell, so cader setup-terminal is no longer a separate step; an update never runs it, so profiles you removed stay removed (#432)

### Fixed

- Every question now shows in full: the Delete branch question after a removal, and Quit, showed only their title and buttons, and longer questions lost their last line. The branch questions name the repository and what deleting loses, a forced removal names the repository and branch and what Esc keeps, and a branch name with an underscore keeps it (#432)
- cader --help asks for a slice of a Claude Max plan, an easier word than sliver (#432)

## 0.23.0 - 2026-11-30

### Added

- The GitHub CLI and the Azure CLI, which pull requests are read through, are offered and explained: the install script asks about each that is missing (No unless you say yes), the Config tab shows where Cader found each and how to install and sign in, and the Worktrees tab's pane says why a row shows no pull request instead of none. Both stay optional (#416)
- r on the Config tab puts the selected setting back to its default and R every setting, each after asking with the value now and the default (#418)
- A session can have a description, for what it is for: an optional box beside the name in the new-session wizard, or i on the Sessions tab, which changes it or takes it away without restarting anything. It shows whole when the pointer rests on the row and on a new Description line of the detail pane, / finds it, and it stays with the session through a stop, a rename and a resume; it is kept only on your machine (#420)

### Changed

- Saving a changed Sessions refresh or Worktrees refresh asks first, saying about how many runs an hour it means and what each costs, what shows later, or what still refreshes with the timer off (#418)
- config.json leaves out each setting that is its default, but for the roots, the worktree root and the editor, so a later default reaches everyone who never chose another value; a file saved earlier keeps its values until you reset them (#418)
- The key bar shows F5 Refresh on every tab, which refreshes it now (#419)

### Fixed

- The What's new dialogue wraps each change instead of cutting it at the edge, is at most 100 columns wide, and scrolls with the arrow keys, PageUp, PageDown, Home, End and the mouse wheel as soon as it opens, with a scroll bar when there is more (#428)
- The Sessions refresh tooltip says what off does: a change Claude Code records still lists the sessions and rings the bell (#418)
- U asks GitHub for the newest release, unless it was asked in the last five minutes, before it answers, so a release published since the day's check is offered; the answer says when it was checked, and a request that fails is said rather than taken for the newest. A console left open checks once a day as well, not only as it starts (#426)

### Internal

- Every time that decides how often Cader refreshes or reuses something is in one class, with a check that keeps new ones there, and a health's word is made without boxing (#417)

## 0.22.0 - 2026-11-30

### Added

- Install, upgrade and uninstall Cader with one line of PowerShell from its GitHub releases, no administrator rights needed: irm https://github.com/Source191/cader/releases/latest/download/install.ps1 | iex checks for Windows Terminal, PowerShell 7, git and Claude Code and offers once to install any that is missing, installs the build for your machine in %LOCALAPPDATA%\Programs\Cader after checking its SHA-256, and adds it to your PATH. The same script with -Uninstall removes it and its Windows Terminal profiles and asks before removing your settings; when it finds another copy (from winget, or a local build) it offers to remove them all, and -Uninstall -Everything removes every copy, the profiles and the settings without asking. A first install stops beside a winget copy, as two copies share one set of settings. Cader knows how it was installed, and the Config tab's Cader row says so and names any other copy: a script install is told of new releases from GitHub and U updates it in a tab of its own, a copy extracted by hand is pointed at the release page, and a local build says to rerun tools\install-local.ps1 (#399, #409, #413, #414)
- A native build for Arm Windows 11: each release carries cader_<version>_win-arm64.zip beside the x64 one, and an install takes the one that matches your machine (#253)
- Branches with no worktree are listed on the Worktrees tab: a local branch checked out nowhere is a ⑂ branch row, and a branch of yours only on origin a ○ origin row once its pull request shows it left behind or closed. A BRANCH column flags each row's branch: ▲ left behind when it has commits after its pull request merged that main lacks, ✗ gone when origin no longer has it, ✗ closed when its pull request was closed without merging, and · no PR when its host has none; the detail pane gives the reason in full, and the table's title counts worktrees and branches apart. On a branch row d asks before deleting the local branch and refuses when it would lose commits, D deletes it after you type its name, and an origin row is never deleted; n, o, f, s and Enter say the branch has no worktree, while p, c and P work as on any row. Cader prunes its records of branches origin has deleted in the background, at most once an hour and never prompting, so those rows leave by themselves (#309, #312, #313, #325, #365, #384)
- Both tabs refresh within about two seconds of a change: the Sessions tab when Claude Code records a session starting, ending or changing state, so the bell for a session that starts waiting rings promptly, and the Worktrees tab, even while hidden, when a worktree is added or removed, a branch is checked out, or a folder appears in or leaves a repository root; Cader only notices which files changed and never reads them. The timers stay as a safety net, and the Sessions refresh and Worktrees refresh settings choose how often they run, in whole seconds from 0 to 3600, where 0 turns one off: the sessions are listed every 30 seconds by default where it was every 5, so Claude Code runs far less in the background, and the shown Worktrees tab rescans every 15. F5 refreshes the shown tab now on every tab (#346, #347, #392)
- Before a new worktree branches from origin's default branch, Cader brings it up to date: a Before branching setting, and a choice in the new-session wizard, of Fetch origin (the default), Pull default branch (which fast-forwards your local one too) or Nothing, as before. When the fetch fails or the remote needs signing in, the session still starts and the status line says why (#270, #273)
- The Sessions tab shows which Claude account each session belongs to, so you know which one to log in as before resuming it: an ACCOUNT column gives the account's label, with ● for the one logged in now and ? for one Cader has not yet seen logged in, and the detail pane's Account line gives its email and organisation and says whether to log in as another. The Config tab lists the accounts under an Accounts heading, and Enter on one renames its label, for example to work or personal. Sessions from before Claude Code 2.1.325 show no account, and two logins in one Team or Enterprise organisation share a label (#337)
- A Diagnostic log setting on the Config tab turns the log file on or off at once, in place of CADER_LOG and its setup row, which are gone. A Diagnostic log file row shows its path and size, which you can copy, f opens it (and Settings file) in your editor and d clears it after asking, and a row shows the older cader.log.1 while it exists; each file is at most 10 MB. The log now names the Cader process on every line, so two consoles can be told apart, records a program that cannot start once per folder with Windows' error number, names the Terminal.Gui method behind a warning and what froze the screen, how long the garbage collector paused and how often the console drew, gives the handles and private memory Cader holds, and records how the wizard's list was first filtered, never what was typed; the help says what a problem report holds and that cader.log is never attached to it (#254, #274, #298, #303, #304, #330, #394)
- w on the Sessions tab selects the next session that needs input after the selected row, wrapping to the top, so after the bell the way to it is w then Enter; with none waiting the status line says so, and a filter narrows which rows it steps through (#393)
- The new-session wizard lists each repository root under Folders (no repository), so a session for work across repositories can be started from the console, not only with cader here; the list is grouped under Recent, Folders (no repository) and Repositories, and a folder choice starts the session in the folder whatever Where says, fetching nothing (#335)
- The Config tab marks a repository root whose folder is not found as (not found), and its tooltip says to create the folder or remove the root, so a root the new-session wizard leaves out no longer just disappears (#336)

### Changed

- The worktrees appear sooner and rescans take a fraction of the time: the first scan starts at once instead of waiting for the sessions, up to eight git commands run at a time, a rescan reads again only the repositories whose git folders recorded a change (and every repository every five minutes, on F5 and after an action), fewer commands are run for each, and none locks a worktree's index, so a session committing while Cader scans is no longer refused. The rows and their order are as before (#308, #391, #400, #401)
- You can see a refresh at work: the first scan fills the Worktrees tab from the top, the waiting words and the table's title count the repositories read, and a dim ↻ follows the shown tab's counts while it refreshes, whatever started the refresh (#402)
- Starting a session from the new-session wizard is quicker and says which step it is on, such as Starting fix-123: starting Claude Code (3 of 4)..., so a slow step shows as itself. Its tab opens as soon as Claude Code has started the session, without waiting for a listing; Cader's own refreshes wait until the launch ends; and once a repository is chosen, its default branch is fetched while you type the name (#366, #406)
- The console opens without waiting for Claude Code's version, and the sessions appear sooner: the version is remembered while Claude Code is unchanged, the settings row reads Claude reading until an update's answers, and the first sessions listing starts as Cader opens (#405)
- The detail pane fills faster and holding an arrow key no longer floods git: it reads a row only once the selection has stopped on it for 150 ms, each tab reads one row at a time, and a worktree's facts are read together (#403)
- Pull requests are looked up once a minute per repository instead of once per branch, so a repository with several branches on screen costs one gh or az run; a branch missing from the latest 100 is still looked up on its own, at most every 15 minutes, and on Azure DevOps a branch whose name az cannot be given now shows its pull request when the listing holds it (#395)
- Both tables group their rows by repository under an orange heading, folders outside any repository last, and the arrow keys step over the headings. On the Sessions tab the REPOSITORY column has gone and NAME takes the spare width; within a group needs input still comes first, but a session needing input is no longer always at the top of the table, so check the needs input count beside the tabs. On the Worktrees tab the WORKTREE cell no longer repeats the repository (#348)
- The Sessions tab's detail pane sets a session's facts in two columns, so related facts line up, and is one row taller (#311)
- A session's tab keeps the session's name as its title while it works, instead of a spinning glyph before it, for sessions that Cader starts or resumes from now on, which also stops Claude Code asking a small model for a title; and Enter finds a working session's tab with or without the glyph, instead of saying it could not be found (#326, #331)
- After an update Cader opens in a fresh tab with its own title and colour (in the Cader profile when that profile starts this copy) and the update tab closes, rather than Cader carrying on under the Update Cader title (#409, #414)
- Cader runs on .NET 11, which it carries itself: the download grows from 33.6 to 36.0 MiB zipped (the program from 38.5 to 41.2 MiB) and start-up is unchanged at about 550 ms; on x64 it needs a processor with the x86-64-v2 instructions, which Windows 11 already requires (#280)
- A state file holding null where a value must be, leaving a value out or naming a key twice is read as corrupt, as an unreadable file already is (#248)
- The Config tab's Enter tooltip is one short sentence, like every other key's (#307)

### Fixed

- A Cader profile deleted in Windows Terminal's settings no longer stays hidden after cader setup-terminal: setup shows the one entry Terminal needs and, if you agree, adds it to Terminal's settings file and changes nothing else there, keeping a copy beside it and the file's permissions. A file that is a link, is read-only or was saved by Terminal meanwhile is never written, and you are given the entry to add by hand; --remove takes out the entries setup added, leaving any you customised, and the Config tab says when Terminal is hiding a profile (#275, #294)
- Cader follows CLAUDE_CONFIG_DIR: when it is set to a full path, adopt, rename, resume and Enter look for transcripts there, the Claude bell and cader setup-terminal use that folder's settings.json, and a Claude folder row on the Config tab names the folder (a relative or ~ value is not used, and the row says so) (#276)
- A session being started no longer waits while a dialog such as the memory breakdown is open; pressing a key twice no longer runs its action twice, so two Enters on a session open one tab, and the status line says the first is still running; q while an action runs asks before quitting; and two quick toggles on the Config tab both stick (#383)
- The new-session wizard fits Windows Terminal's default 120 by 30, its list taking the rows its form leaves; on a terminal too small for it (under 80 by 30, or 84 by 23 for n on a worktree row) it does not open, and the status line names both sizes. On a narrow pane the counts beside the tabs stay readable and the key bar drops keys from the end of a row but keeps ? Help and q Quit (#382)
- Removing a merged worktree whose branch origin has deleted no longer reports a failure and keeps the branch; if git still refuses, the status line says the worktree was removed and the branch kept, with git's reason. A session that has started is never reported as a failed launch (#381)
- Removing a worktree whose folder a tab or program still had open no longer leaves an empty folder Cader cannot see: Cader waits a few seconds for it, finishes the removal and its branch either way, and the Worktrees tab lists any empty folder under the worktree root as empty, which d deletes (#261)
- Saving a setting on the Config tab no longer crashes Cader, or is refused, because a repository root's folder or a custom editor's program has gone; each is checked only in the dialog that edits it (#364)
- A refresh no longer throws a long table back to its top: the tables keep the rows you were looking at on screen, and moving the selection past the last row scrolls to keep it in view (#351, #355)
- A stray space typed along with n no longer empties the new-session wizard's list: the wizard's filter and the tables' / filter ignore spaces and invisible characters before the text, and a new session's name loses spaces at either end (#345)
- A branch name reused for new work no longer shows the earlier branch's merged or closed pull request: one that finished before the branch was created, as git's reflog records it, is left out, so the PR column starts blank; an open one is always shown (#384)
- A session no longer shows as outside its repository for 30 seconds after one failed git read: Cader asks git again on the next refresh, and shows the folder's last good answer meanwhile (#398)
- A session whose folder has been deleted reads folder gone:, with a tooltip saying d deletes it; Enter, rename and resume-all leave it alone, and Cader no longer starts git in that folder every 30 seconds (#301)
- Renaming a session just moved to the background with /bg no longer loses it: Claude Code gives such a session a transcript with no messages until its next turn, so rename now says to send it something first (#327)
- A console left open no longer grows in handles and memory: each git and claude command Cader ran left its two output pipes open, so one open for 16 hours held over 100,000 handles and twice its usual memory (#318)
- Opening a folder in VS Code with f no longer writes VS Code's start-up messages, such as a Node.js warning, over the screen (#252)

### Internal

- The licence notices name the versions shipped, after the dependency updates since 0.21.1 (#386, #389)
- Every project targets net11.0 and its packages and breaking changes are checked; .NET 11's process APIs are checked against how Cader starts and ends programs, of which TryGetProcessById is taken; and every type hierarchy with a fixed set of cases is a closed record, so a new case fails the build (#277, #278, #279, #408)
- Mutation testing: the weekly run's survivors are gone, pinned by new facts or by simpler code, release runs leave static mutants to the weekly run and fail when one of 20 or more survives, and only true equivalents keep a mark (#282, #283, #284, #285, #286, #296, #305, #319, #340, #354, #372, #410)
- Each refresh allocates less: names as spans, transcripts read as bytes, shared table paints, and allocation-budget facts over each path (#369)
- Process handles are SafeHandles closed as each read ends, UI Automation objects are released after each search, and the build fails on a disposable left undisposed outside the Terminal.Gui layer (#320)
- No parameter has a default value any more, so every call states the values it passes, and a convention check fails for a new one (#267)
- Every changelog entry ends with its pull requests, held by the pull request check (#415)

## 0.21.1 - 2026-11-13

### Internal

- System.CommandLine 3.0.0, Microsoft.Extensions.Logging.Abstractions and Microsoft.Extensions.FileSystemGlobbing 11.0.0, SonarAnalyzer.CSharp 10.36.0.15337 and Microsoft.Extensions.TimeProvider.Testing 11.0.0 (#246)

## 0.21.0 - 2026-11-13

### Changed

- Vantage is now Cader: run cader, cader here and cader setup-terminal; install with winget install Source191.Cader; settings and state live in %LOCALAPPDATA%\Cader, the Windows Terminal profiles are Cader and Cader session, the variables are CADER_LOG and CADER_NO_UPDATE_CHECK, and the icon is a C with a star. Nothing is carried over from %LOCALAPPDATA%\Vantage (#219)
- U upgrades with winget, and the daily update check asks the winget community repository, so a release is offered only once winget can install it (#206)
- The Worktrees table's LAST COMMIT column is right-aligned, as AGE is on the Sessions tab, so the durations line up (#190)
- Removing a worktree on a detached head, or whose head git could not name, deletes no branch and asks about none; the folder's name no longer stands in for a branch (#186)
- The update notice in the settings row is amber (#180)
- The header is one grey settings row with the console's version and memory and Claude Code's version; the repository roots and worktree root moved to the Config tab, so every table gains rows (#117)
- A status line appears under the settings row only when there is something to say, marked by its tone (✓ done, ! refused, ✗ failed, a spinner while working), wraps up to three rows and can be closed with ✕ (#129)
- Enter on a session opens it in its own Windows Terminal tab, or switches to that tab; the console never attaches in its own tab, and F5 in the wizard starts the session and opens its tab (#128)
- cader here says "Ctrl+Z detaches; the session keeps running." before it attaches (#128)
- f opens a row's folder and s its solution on every tab; on Worktrees n starts a session in the worktree and Enter opens the session already running there (#161)
- The Sessions table reads NAME, TAB, STATE, REPOSITORY, PR, AGE and the Worktrees table WORKTREE, HEALTH, LAST COMMIT, SESSION; the other facts moved to the detail pane (#119)
- The new-session wizard is one column read top to bottom and fits a 120 x 36 terminal (#122)
- The wizard's Tab and Enter follow the form's order, Enter never closes it, repository roots are no longer offered as choices, and the wizard for a worktree is compact; the solution chooser is a list (#105)
- R resumes every stopped or failed session the table shows, each in its own tab, without a dialog; a / filter narrows it (#163)
- A session's tab closes when its attach ends, and stop, delete, rename and adopt close or move the tab; opening a tab checks the old one is still alive (#102)
- Pull requests are looked up per branch for the rows on screen, refresh within about 75 seconds, run at most four lookups at once, and the Azure DevOps link is built from the remote (#99)
- Session names may hold any character, including ; and " (#84)
- The tab palette is reordered so the console's tab and the first session tabs stay apart under red-green colour blindness, and dialog fields are easier to read (#165)
- Grey text is lighter, for contrast (#164)
- The TAB swatch is drawn in the shade Windows Terminal shows for that tab while another is selected (#124)
- The Visual Studio preset opens the newest install found by vswhere (#125)
- A missing editor or solution application is reported in plain words and points to the Config tab (#178)
- cader --version prints exactly the package version, without the commit (#86)
- The package holds only Windows native assets and English resources (#92)

### Added

- Installs with winget install Source191.Cader as a self-contained program, with no .NET to install first; winget brings Windows Terminal, PowerShell 7 and git when they are missing, and every release carries the zip for a machine without winget (#206)
- U opens a What's new dialog listing the changes in every release since the running one, with Update now, Release page and Later; a newly found release is announced once in the status line, and the first start after an update shows what changed, once (#180)
- Sessions, Worktrees and Config are tabs of one screen, each title carrying its count with the state counts and glyphs beside it, and a two-line key bar at the bottom (#114)
- A Config tab lists every setting and the setup it reads (settings file, terminal profiles, Claude's bell, diagnostic log, last update check); Enter edits a setting in a small dialog and saves at once, and setup that needs attention says what to run (#117)
- Left and Right, or a click on a title, move between the tabs; Esc on Worktrees or Config with no filter returns to Sessions (#117, #183)
- A detail pane under the Sessions and Worktrees tables shows the selected row's facts: what a session is waiting for, when it started and was last prompted, folder, session id, worktree, branch, tab, changed files, unpushed commits, last commit, memory and health with its reason (#119)
- The Config tab describes the selected setting, and a Setup heading separates the settings from the setup rows (#165)
- Browse (F3) in the repository roots and worktree root dialogs opens a folder picker inside the terminal (#125)
- A Default place setting, New worktree or Current branch, chooses where the new-session wizard starts (#125)
- m on a running session opens a breakdown of its memory: Claude Code, then each program it started (MCP servers, shells), largest first (#106)
- ! opens Report a problem: a preview of privacy-safe diagnostics that can be opened as a pre-filled GitHub issue in the browser or copied; nothing is sent automatically (#101)
- Recent diagnostic events are kept in memory and written to last-crash.log in %LOCALAPPDATA%\Cader after a crash (#100)
- Automated Claude runs (claude -p, the Agent SDK) are kept out of the Sessions table and shown in grey in its counts with their memory (#121)
- Every key and column has a tooltip, the help dialog scrolls, and < and > scroll a wide table sideways so every column can be reached (#98)
- The STATE column shows a glyph beside each state, and the TAB column a swatch in the tab's colour (solid for a session tab, hollow for a plain claude) (#113)
- The Worktrees table gains a HEALTH column with a glyph and word per health, and an unknown session state reads ? so it differs from stopped by shape (#164)
- The Worktrees tab is scanned as the console opens and rescanned quietly each time it is shown, so its rows are usually ready at once (#139)
- cader --help carries a support line (#88)
- Rider installed by JetBrains Toolbox 2.x is found; presets that cannot be found are marked (not found) in the Open folder with dialog; F3 there browses for a Custom editor executable (#178)
- With CADER_LOG set, the log records refresh timing by part, UI stall counts, and typical durations and counts every 10 minutes (#179)

### Fixed

- A stop, removal or listing Claude Code refuses is reported in its own words: x keeps the tab, r, R and d resume, close and remove nothing after a refused removal, and cader here erases its detach hint and restores the terminal when the attach fails (#187)
- Deleting a session whose worktree's repository has gone, or that git cannot inspect, keeps the worktree and says why; a leftover folder a tab or program holds open is reported as in use; a junction or an unreadable subfolder inside a leftover no longer fails the Worktrees scan; a new worktree is recorded before its include files are copied, so a failed copy leaves it known to Cader; adopt and close-empty finish when part of a process tree has already gone, and close-empty closes a tab whose root process is claude (#186)
- State files are written beside and moved over and created worktrees are one file each, so an interrupted save keeps the previous settings and two running copies cannot lose each other's records; a config.json that cannot be read, or one holding a number for the default base or place, starts with the defaults instead of ending it (#185)
- A GitHub remote with a user name before github.com, as Git Credential Manager writes it, shows its branches' pull requests (#188)
- A session just stopped or deleted no longer comes back for a few seconds, rows that arrive while a dialog is open are kept when it closes, the spinner keeps turning until every action has reported and stays through a filter typed before the first listing, Esc clears the status message with the filter, and a child program that has not answered after 60 seconds is ended and reported instead of running on (#184)
- R continues each session in its own row instead of leaving a duplicate, and a session just started or resumed shows as starting rather than /blocked (#162)
- Times in the detail pane and the Config tab are shown in the local time zone; Rider's newest install is chosen by version number; changed files with non-ASCII names are listed as typed (#159)
- Ignored files with non-ASCII names, spaces or apostrophes are copied into a new worktree (#82)
- A folder holding a semicolon opens its tab correctly (#84)
- Quitting restores the tab's own colour, and the return hint before an attach is erased afterwards (#95)
- cader here -d x names -d as the unknown option (#95)
- A NUL character in a state file is read as a bad value rather than crashing at start-up (#166)
- Several status messages that named retired keys now name the current ones (#174)

### Removed

- No longer a dotnet tool on nuget.org: install with winget, and try a preview from the zip on its GitHub prerelease, which tools\install-local.ps1 -FromArtifact extracts (#206)
- The a key (native agent view); run claude agents in any shell instead (#95)
- The w and , keys and the settings dialog, replaced by the Config tab (#117)
- o on the Sessions tab, F6 in the wizard and starting a session without a tab (#128)
- The e and v keys, replaced by f and s (#161)
- The Cursor editor preset; a config.json naming Cursor reads as VS Code (#125)

### Security

- git, gh, wt.exe and pwsh.exe are found once on the PATH and run by full path, never from the current directory; the console exits when git is missing (#110)
- Claude Code must be claude.exe (a claude.cmd or claude.bat alone is refused), a custom editor must be a full path, and an opening prompt starting with - is refused (#110)
- Only safe branch names reach az, pull request links open only over https, close-empty and adopt check a process is still the session's, and the update tab installs from nuget.org only (#110)
- Deleting a leftover folder refuses a relative path, a drive root or a share root (#83)
- Leftover folders are deleted only inside a repository root or the worktree root, a prunable worktree that still holds files is refused, and a .git file pointing at a live checkout is never treated as a leftover (#166)
- Relative PATH entries are never searched, the tab shell is found only through real ancestors, and session ids from outside the program must have the CLI's shape (#166)
- Diagnostics never record paths, names, prompts or program output, and the CADER_LOG file no longer carries free text (#100)

### Internal

- Guard rule: no null guards inside the solution, since nullable reference types carry null, and ArgumentNullException banned in src so the build keeps it that way (#207)
- Small repetition removed: one home each for the crash-line test, tab ownership, palette colours, the pull-request parse and the escape scanner; failed scans recorded once per folder (#199)
- RemovalDecision, WorktreeObservation, Session and RemoteRepository are closed hierarchies with their cases nested, held by an Architecture fact for Domain and Ports (#198)
- Ports take Domain values where one exists, a folder is deleted only through IFolderDeleter held by WorktreeRemover, and IDesktop.OpenAsync names what it throws, each guarded by a fact (#197)
- Every process read opens one limited handle, a process is ended only as a ConfirmedProcess its three checks mint, and a command line never leaves ProcessRegistry.UsageOf (#196)
- A session's listed name is a typed value, named or unnamed, decided once as the listing is parsed, and the Claude CLI port has one resume method (#195)
- TableBody's column sizing, tooltips and detail reading each in a class of their own, one middle ellipsis in TextFit, IScreenDefinition slimmed to a Tab and a TabRefresh, and the key bar's removed labels disposed (#194)
- Each view state holds its ListSelection directly; SelectionKey and the With copies are gone (#193)
- Every dialog title and button, the waiting words, the STATE words and the wizard's preview are declared in Wording and pinned by a fact, and a source fact keeps sentences out of the rest of Application (#191)
- Convention nets: a banned-symbols list for src, layering, reducer, handler, diagnostic-line, key-parity and source-text facts, and UnreachableException in the closed discards (#189)
- Smoke test of the packed tool in CI, its script built from Wording (#75)
- Prerelease versions are published as GitHub prereleases (#78)
- Repository guards for going public: code owner and approval for nuget.org publishing (#80)
- Faster CI checks and a documentation-only fast path (#96)
- Dependabot pull requests raise Version automatically (#107)
- CONTRIBUTING.md added as the contributor's guide (#115)
- C# 14 idioms held in .editorconfig (#116)
- The null programme: no null in Domain, Ports and Application, guarded by NullFreeModelsShould (#148)
- One MaybeNullWhen(false) shape for every Try method's out parameter (#175)
- Every class that can be sealed is sealed, guarded by SealedTypesShould (#158)
- One top-level type per file, guarded by OneTypePerFileShould (#167)
- Program.cs's decisions moved into tested Application classes (#177)
- CLAUDE.md split into path-scoped rule files, and comments citing external APIs link to their documentation (#152)
- README, CONTRIBUTING and CLAUDE.md corrected and trimmed before going public (#174)
- System.CommandLine 2.0.14 (#108)
- One ViewUpdate record and one RowAction for every tab reducer, and the console keys q, ?, U and ! answered once in SharedKeys (#192)

## 0.16.1 - 2026-10-27

Release notes start with the next release; earlier releases keep their notes on their GitHub Releases.
