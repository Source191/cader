# session-launch Specification

## Purpose
Starts a named Claude Code session in a chosen repository, either on the branch already checked out or in a new sibling worktree, so that every session Cader starts can be found again by name.

## Requirements

### Requirement: A session name is mandatory
The wizard SHALL require a non-blank name, SHALL accept any other name, including one holding a semicolon or a double quote, and SHALL use the name as typed, with any blank characters at its start and end dropped, as the session name, the tab title and the Remote Control name. A refused name SHALL be explained in a plain sentence, in the wizard and by `cader here`, with nothing after it.

#### Scenario: Blank name
- **WHEN** the user submits a blank name
- **THEN** the wizard refuses to continue and explains that a name is required

#### Scenario: Name with a semicolon
- **WHEN** the user submits the name `fix a;b` and opens the session in a tab
- **THEN** the session is named `fix a;b`, exactly one tab opens, and it is titled `fix a;b`

#### Scenario: Name with a double quote
- **WHEN** the user submits the name `say "hi"` and opens the session in a tab
- **THEN** the session is named `say "hi"` and its tab is titled `say "hi"`

#### Scenario: A stray space before the name
- **WHEN** the user presses `n` on a worktree row, a space lands in the name box with it, and the user types `fix-login` and starts the session
- **THEN** the session is named `fix-login` and its tab is titled `fix-login`

#### Scenario: Spaces inside the name are kept
- **WHEN** the user submits the name ` fix the login ` (with a space at each end)
- **THEN** the session is named `fix the login`

#### Scenario: The explanation is only the sentence
- **WHEN** the wizard or `cader here` refuses a blank name
- **THEN** the explanation is exactly "A session name is required.", with no parameter name or other technical text after it, and it fits on the wizard's problem line on a 120-column terminal

#### Scenario: A blank name given to cader here
- **WHEN** `cader here ""` is run
- **THEN** it prints exactly "A session name is required." and starts nothing

#### Scenario: A name of only spaces given to cader here
- **WHEN** `cader here "   "` is run
- **THEN** it prints exactly "A session name is required." and starts nothing

### Requirement: A new worktree is the default launch mode
The wizard opened from the overview SHALL start on the default place setting, a new worktree unless the user has chosen the current branch, and SHALL offer the other as the alternative: a new worktree, or the repository's main checkout on whatever branch is checked out. The wizard opened on a fixed folder SHALL offer no choice and start on that folder's current branch, whatever the setting.

#### Scenario: Accepting the defaults
- **WHEN** the default place is New worktree and the user opens the wizard with `n`, chooses Northwind.Orders, names the session "Fix 123" and accepts the other defaults
- **THEN** the session starts in a new worktree Northwind.Orders-fix-123 under the worktree root, on branch fix-123

#### Scenario: Choosing the current branch
- **WHEN** the user opens the wizard with `n`, chooses Northwind.Orders and switches Where to "Current branch"
- **THEN** the session starts in the repository's main checkout and no worktree is created

#### Scenario: Current branch by default
- **WHEN** the default place is Current branch and the user opens the wizard with `n`, chooses Northwind.Orders and names the session
- **THEN** Where reads Current branch and the session starts in the main checkout unless the user switches it

#### Scenario: Default left in place for a folder that is not a repository
- **WHEN** the default place is New worktree and the user chooses C:\Users\me\source\repos, names the session "cross-repo notes" and presses F5 without changing Where
- **THEN** the session starts in C:\Users\me\source\repos and no worktree is created

#### Scenario: Wizard on a fixed folder
- **WHEN** the default place is New worktree and the user starts a session with `n` on a worktree row
- **THEN** the session starts in that worktree on its current branch and no new worktree is created

#### Scenario: Fixed folder without a tab
- **WHEN** the user starts a session with `n` on a worktree row, types a name and presses F5
- **THEN** the session starts in that worktree and opens in its own tab, as on Enter, because the wizard has no way to start without one

#### Scenario: Fixed folder dialog is compact
- **WHEN** the wizard opens from a worktree row
- **THEN** the dialog shows the directory, the name, the preview and the prompt from its left edge, with no empty repository column, and its hint line says Enter or F5 starts and opens in a tab

### Requirement: A new worktree goes under the worktree root
When the user chooses a worktree, Cader SHALL create it at `<worktree root>\<repository>-<slug>` on a new branch named `<slug>`, creating the worktree root when it does not exist, where the slug is the name lower-cased with every run of characters other than a-z and 0-9 replaced by one hyphen and leading and trailing hyphens removed.

#### Scenario: Slug derivation
- **WHEN** the session name is "Fix #123: flaky tests!" and the worktree root is C:\Users\me\source\worktrees
- **THEN** the worktree is created at C:\Users\me\source\worktrees\Northwind.Orders-fix-123-flaky-tests on branch fix-123-flaky-tests

#### Scenario: Worktree root does not exist yet
- **WHEN** the worktree root C:\Users\me\source\worktrees does not exist and the user starts a session in a new worktree
- **THEN** the folder is created and the worktree is made inside it

#### Scenario: Name yields an empty slug
- **WHEN** the session name contains no letters or digits
- **THEN** the wizard refuses the worktree option and explains why

#### Scenario: Worktree already exists
- **WHEN** a folder already exists at the worktree path under the worktree root
- **THEN** the wizard offers to start the session in the existing worktree instead of creating one

#### Scenario: Preview names the place
- **WHEN** the user types the name fix-123 with the worktree option chosen
- **THEN** the wizard's preview names the folder Northwind.Orders-fix-123 under the worktree root and the branch fix-123

### Requirement: Worktree base branch is configurable
The worktree SHALL branch from the remote default branch by default, or from the repository's current HEAD when the user chooses that in the wizard.

#### Scenario: Default base
- **WHEN** the user does not change the base
- **THEN** the new branch starts at origin's default branch

### Requirement: Gitignored local files are copied into a new worktree
When the repository contains a `.worktreeinclude` file, Cader SHALL copy the gitignored files it matches into the new worktree before starting the session. When the copy fails because a file cannot be read or written, the session SHALL NOT start, the worktree SHALL be kept and remain recorded as Cader's own, and the status line SHALL say the session could not start and give the reason.

#### Scenario: Include file present
- **WHEN** `.worktreeinclude` lists appsettings.Development.json and that file is gitignored in the main checkout
- **THEN** the file exists in the new worktree before the session starts

#### Scenario: Names with non-ASCII characters, spaces and apostrophes
- **WHEN** `.worktreeinclude` matches the gitignored files Café.local.json, my app.local.json and it's.local.json
- **THEN** all three exist in the new worktree under the same names, and the copy reports all three

#### Scenario: A file cannot be copied
- **WHEN** `.worktreeinclude` matches a file that another program holds locked, so the copy fails
- **THEN** no session starts, the worktree stays on disc and in Cader's records, and the status line says the session could not start and why

### Requirement: cader here says how to detach
Before attaching, `cader here` SHALL print one line saying that Ctrl+Z detaches and the session keeps running, and SHALL erase that line when the attach exits, whether it exited because the user detached, because it could not start, or because it was interrupted. In every one of those cases the terminal SHALL be put back in order (focus reporting off, the cursor shown, late replies discarded) before `cader here` returns.

#### Scenario: The line before attaching
- **WHEN** cader here starts a session and attaches
- **THEN** the last line printed before handing over is exactly "Ctrl+Z detaches; the session keeps running.", and it is gone from the terminal once the attach exits

#### Scenario: The attach cannot start
- **WHEN** cader here has started a session and the attach command cannot be started, for example because the Claude executable was removed between the start and the attach
- **THEN** the "Ctrl+Z detaches" line is gone from the terminal, and the cursor is shown and focus reporting is off when the shell prompt returns

### Requirement: Untrusted workspaces are handled
When starting the session fails because the directory's workspace is not trusted, Cader SHALL open a Claude Code tab in that directory so the trust prompt can be accepted, and the status line and the tab SHALL say what happens next. When the launch's draft could not be saved, the tab SHALL only run Claude Code and say to retry from the console.

#### Scenario: Workspace not trusted
- **WHEN** the user starts fix-tests with an opening prompt and a description in Northwind.Orders, which Claude Code does not trust yet
- **THEN** a Claude Code tab opens in the launch's directory, the status line reads `Northwind.Orders is not a trusted workspace yet. Accept the trust prompt in the new fix-tests tab, and the session starts there with your prompt and description.`, and the draft is kept

#### Scenario: Folder name with an apostrophe
- **WHEN** the untrusted folder is named with a straight or curly apostrophe, such as `Bob's tools`
- **THEN** the trust tab shows its message with the folder name exactly as it is and starts Claude Code there

#### Scenario: The draft could not be saved
- **WHEN** the workspace is not trusted and the state folder refused the launch's draft
- **THEN** a Claude Code tab titled `Trust Northwind.Orders` opens in green, says to accept the trust prompt and then press n in Cader to retry, and the status line reads `Northwind.Orders is not a trusted workspace yet. A Claude tab was opened there: accept the trust prompt, then retry.`

### Requirement: Cader records what it created
Cader SHALL record each worktree and branch it created and each launched repository in its own state folder, and SHALL keep every record when two Cader processes write at the same time. A new worktree SHALL be recorded as soon as git has created it, before its include files are copied, so a worktree that exists is never one Cader does not know it made. A list of created worktrees saved by an earlier version SHALL be read once, kept as records and removed.

#### Scenario: Worktree recorded
- **WHEN** the wizard creates a worktree
- **THEN** the state folder records the worktree path, branch, repository and creation time

#### Scenario: Recorded before the includes are copied
- **WHEN** the wizard creates a worktree in a repository with a `.worktreeinclude` file
- **THEN** the worktree is recorded before any include file is copied, and a failed copy leaves it recorded

#### Scenario: Two processes record at once
- **WHEN** `cader here` records a recent repository while the console records another recent repository and a created worktree
- **THEN** all three records are present on the next read

#### Scenario: Two processes record created worktrees at once
- **WHEN** `cader here` records the worktree it created at C:\Users\me\source\worktrees\Northwind.Orders-fix-123 while the console records the one it created at C:\Users\me\source\worktrees\Northwind.Billing-invoice-pdf
- **THEN** both worktrees are recorded as created by Cader on the next read

#### Scenario: A worktree is forgotten while another is recorded
- **WHEN** the console removes the worktree Northwind.Orders-fix-123 and forgets it while `cader here` records the worktree Northwind.Billing-invoice-pdf it has just created
- **THEN** Northwind.Billing-invoice-pdf is recorded as created by Cader, Northwind.Orders-fix-123 is not, and every other created worktree is still recorded

#### Scenario: The same worktree recorded again
- **WHEN** a worktree already recorded at C:\Users\me\source\worktrees\Northwind.Orders-fix-123 is recorded again under the spelling c:\users\me\source\worktrees\northwind.orders-fix-123
- **THEN** one record holds that worktree, with the newer branch and creation time

#### Scenario: Existing state is kept
- **WHEN** Cader starts with recent repositories saved by an earlier version
- **THEN** the recent repositories are still listed first in the wizard

#### Scenario: Old state files are ignored
- **WHEN** the state folder holds a `descriptions` folder, a `sessions.json` or a `created.json` written by an earlier version
- **THEN** Cader neither reads nor deletes them

### Requirement: The session starts under the supervisor
Cader SHALL start the session as a named background session in the chosen directory, passing the opening prompt when one was given and starting an idle session when none was. An opening prompt that starts with a dash SHALL be refused before anything starts, in the wizard and by `cader here`, with a sentence saying the CLI would read it as options and to start it with a word.

#### Scenario: No opening prompt
- **WHEN** the user leaves the opening prompt blank
- **THEN** the session starts idle and waits for input under the given name

#### Scenario: Prompt that starts with a dash
- **WHEN** the user types the opening prompt "- fix the tests" or "--dangerously-skip-permissions" and starts
- **THEN** nothing starts and the wizard says an opening prompt cannot start with a dash because Claude Code would read it as options

#### Scenario: Prompt with a dash inside it
- **WHEN** the user types the opening prompt "Fix the tests - all of them"
- **THEN** the session starts with that prompt

### Requirement: A session started from the wizard opens in its own tab
A session started from the wizard SHALL be opened in its own Windows Terminal tab as soon as Claude Code reports the new session's job, whether or not the supervisor lists it yet, and the wizard SHALL have no way to start one without a tab; `cader here` attaches in its own tab instead.

#### Scenario: Start and open in a tab
- **WHEN** the user starts a session from the wizard
- **THEN** Cader starts the session, opens it in a new Windows Terminal tab titled with the session name as the open-in-tab key does, and the sessions view stays on screen with the status line naming the tab's colour

#### Scenario: No start without a tab
- **WHEN** the user presses F6 in the wizard
- **THEN** nothing starts and the wizard stays open

#### Scenario: Started session not listed yet
- **WHEN** the user starts a session from the wizard and the supervisor has not yet listed the new session when the start returns
- **THEN** the tab opens all the same, and the session's row shows that tab's colour once the session is listed

#### Scenario: No listing to open the tab
- **WHEN** the user starts a session from the wizard
- **THEN** no `claude agents` process runs between `claude --bg` answering and the tab opening

### Requirement: Copied local files stay inside the new worktree
The `.worktreeinclude` copy SHALL only read files inside the repository and only write files inside the new worktree; a listed path that is parent-relative, rooted or a network path SHALL be skipped, and nothing SHALL be written outside the worktree.

#### Scenario: Parent-relative path in git's listing
- **WHEN** git's ignored-file listing names ../outside.local.json and `.worktreeinclude` matches every file
- **THEN** that path is not copied and no file appears next to the worktree

#### Scenario: Rooted and network paths in git's listing
- **WHEN** git's ignored-file listing names C:/Users/me/secrets.local.json and //server/share/secrets.local.json
- **THEN** neither is copied, and only the in-repository matches reach the worktree

### Requirement: The wizard's keys move through the form in order
Tab and Enter SHALL move focus through the wizard in its reading order: from the repository list to the name, from the name to the description, from the description to Where when it is shown and otherwise to the prompt, from Where to the base, and from the base to the prompt. Enter SHALL never close the wizard or start a session, except in a fixed folder's name field, and only F5 and the Start button SHALL start one.

#### Scenario: Tab from the list
- **WHEN** the user presses Tab on the repository list
- **THEN** focus moves to the name field, as it does on Enter

#### Scenario: Enter on Where
- **WHEN** the user presses Enter on the Where selector
- **THEN** focus moves to the worktree base and the wizard stays open

#### Scenario: Enter on the base
- **WHEN** the user presses Enter on the worktree base selector
- **THEN** focus moves to the opening prompt and the wizard stays open

#### Scenario: Enter in the prompt
- **WHEN** the user presses Enter in the opening prompt
- **THEN** the prompt gains a new line and the wizard stays open

#### Scenario: The hint names F5
- **WHEN** the user opens the wizard with n
- **THEN** the hint line names F5 as starting the session and opening it in a tab, and does not name F6

#### Scenario: Enter in the name
- **WHEN** the user presses Enter in the name of the wizard opened with n
- **THEN** focus moves to the description and the wizard stays open

### Requirement: The wizard reads as one form
The wizard opened from the overview SHALL lay its controls out in one column in reading order: the repository filter with its list beneath, the session name with the description beside it, Where, the worktree base, the preview, the opening prompt, the problem line, the hint, and the buttons Start (F5) and Cancel. The dialog SHALL fit a 120 by 36 terminal with at least four repository rows visible, and Enter SHALL never start a session in it.

#### Scenario: Reading order
- **WHEN** the user opens the wizard with n
- **THEN** the filter is above the repository list, which is above the name and, on the same row, the description, then Where, the base, the preview and the prompt, in one column

#### Scenario: Fits the laptop screen
- **WHEN** the wizard opens on a 120 by 36 terminal with twelve repositories under the roots
- **THEN** every control and the buttons are on screen and at least four repositories are listed

#### Scenario: One start button
- **WHEN** the user opens the wizard with n
- **THEN** the buttons are Start (F5) and Cancel, and no button starts a session without opening its tab

#### Scenario: Enter in the prompt
- **WHEN** the user presses Enter in the opening prompt
- **THEN** the prompt gains a new line and nothing starts

#### Scenario: The compact form is unchanged
- **WHEN** the user presses n on a worktree row
- **THEN** the compact fixed-folder dialog opens as before, and Enter in its name starts the session and opens its tab

### Requirement: A damaged record is skipped
A record of a created worktree or a recent repository that leaves out one of its values, holds `null` for one, or names the same key twice SHALL be skipped as a corrupt record is, and every other record SHALL still be read. A record that also holds a key Cader does not know SHALL still be read.

#### Scenario: A created worktree with no branch
- **WHEN** the state folder records C:\Users\me\source\worktrees\Northwind.Orders-fix-123 with its path, repository and creation time but no branch, and records C:\Users\me\source\worktrees\Northwind.Billing-invoice-pdf in full
- **THEN** Northwind.Billing-invoice-pdf reads as created by Cader and Northwind.Orders-fix-123 does not

#### Scenario: A created worktree whose branch is null
- **WHEN** the state folder records C:\Users\me\source\worktrees\Northwind.Orders-fix-123 with `branch` of `null`
- **THEN** Northwind.Orders-fix-123 does not read as created by Cader, and Cader does not exit

#### Scenario: A recent repository with a key given twice
- **WHEN** a recent-repository record names `path` twice, and another records C:\Users\me\source\repos\Northwind.Billing
- **THEN** the wizard lists Northwind.Billing among the recent repositories and nothing from the damaged record

#### Scenario: A record holding a key Cader does not know
- **WHEN** the record of C:\Users\me\source\worktrees\Northwind.Billing-invoice-pdf holds every value and a `note` key no version of Cader writes
- **THEN** Northwind.Billing-invoice-pdf reads as created by Cader

### Requirement: The base is fetched before a new worktree branches from it
When a new worktree is created from origin's default branch and Before branching is Fetch origin or Pull default branch, Cader SHALL fetch that one branch from origin before creating the worktree, and SHALL branch the worktree from the updated remote-tracking branch. The fetch SHALL NOT show a prompt or a sign-in window, and a fetch still running at the time limit for git commands SHALL be ended and treated as failed.

#### Scenario: Fetch by default
- **WHEN** `config.json` has no Before branching, origin's default branch is main, and the user starts a session named fix-123 in a new worktree of Northwind.Orders with the base origin's default branch
- **THEN** Cader fetches main from origin, then creates the worktree on branch fix-123 at the commit origin's main has after the fetch

#### Scenario: Nothing
- **WHEN** Before branching is Nothing and the user starts a session in a new worktree with the base origin's default branch
- **THEN** no fetch is made and the branch starts at origin's main as last fetched

#### Scenario: Origin has no default branch recorded
- **WHEN** the repository has no `origin/HEAD` and Before branching is Fetch origin
- **THEN** no fetch is made, the branch starts at HEAD as it does today, and the session starts without a warning

#### Scenario: A remote that needs signing in
- **WHEN** fetching from an HTTPS origin needs credentials that are not already stored
- **THEN** no prompt or sign-in window appears, the fetch fails, and the launch carries on as for any failed fetch

#### Scenario: A fetch that does not finish
- **WHEN** the fetch is still running when the time limit for git commands passes, for example waiting on an SSH key's passphrase
- **THEN** it is ended, and the launch carries on as for any failed fetch, the status line naming the limit

### Requirement: Nothing is fetched or pulled outside a new worktree from origin
Cader SHALL NOT fetch or pull for a session started on the current branch, in a fixed folder, in a folder choice, with `cader here`, in an existing worktree the wizard offered instead of creating one, or in a new worktree whose base is HEAD. The one exception is a fetch the wizard started early because its form then said a new worktree from origin's default branch with Fetch origin or Pull default branch; it SHALL NOT be followed by a fast-forward or any other branch update.

#### Scenario: Current branch
- **WHEN** Before branching is Pull default branch and the user starts a session on Current branch
- **THEN** no git fetch, merge or branch update is run before the session starts

#### Scenario: Changed to Current branch after the early fetch
- **WHEN** the early fetch started for Northwind.Orders and the user then chooses Current branch and starts the session
- **THEN** no further fetch is made, and no merge or branch update is run

#### Scenario: HEAD base
- **WHEN** Before branching is Fetch origin and the user starts a session in a new worktree with the base HEAD
- **THEN** no fetch is made and the branch starts at HEAD

#### Scenario: cader here
- **WHEN** Before branching is Pull default branch and the user runs cader here fix-tests
- **THEN** no fetch or pull is made

#### Scenario: A folder choice
- **WHEN** Before branching is Pull default branch and the user starts a session in the folder choice C:\Users\me\source\repos while Where reads New worktree
- **THEN** no fetch or pull is made

### Requirement: Pull also fast-forwards the local default branch
When Before branching is Pull default branch, Cader SHALL, after a successful fetch, fast-forward the local branch of the same name to origin's: in the main checkout when it has that branch checked out, or without a checkout when no worktree has it checked out. It SHALL never merge, rebase or create the branch, and the new worktree SHALL still branch from origin's default branch.

#### Scenario: Checked out in the main checkout
- **WHEN** Before branching is Pull default branch, the main checkout of Northwind.Orders is on main with no local changes, and origin's main is two commits ahead
- **THEN** the main checkout's main is fast-forwarded by those two commits, its files updated, and the new worktree branches from origin's main

#### Scenario: Checked out nowhere
- **WHEN** Before branching is Pull default branch, the main checkout is on fix-99 and no worktree has main checked out
- **THEN** the local main branch is moved to origin's main and no worktree's files change

#### Scenario: No local default branch
- **WHEN** Before branching is Pull default branch and the repository has no local main
- **THEN** no branch is created, the worktree branches from origin's main, and the session starts without a warning

#### Scenario: Local changes git leaves alone
- **WHEN** the main checkout is on main with an uncommitted change to a file the incoming commits do not touch
- **THEN** main is fast-forwarded and the uncommitted change is kept

### Requirement: A failed update warns and the launch carries on
When the fetch fails or times out, or the fast-forward is refused, Cader SHALL still create the worktree from origin's default branch as it stands, start the session and open its tab, and the status line SHALL say the session started and, as a notice, what was not updated and why.

#### Scenario: Offline
- **WHEN** Before branching is Fetch origin and origin cannot be reached
- **THEN** the worktree branches from origin's main as last fetched, the session starts and opens, and the status line says it started and that origin could not be fetched, with git's reason

#### Scenario: Local commits on main
- **WHEN** Before branching is Pull default branch and the local main has a commit origin's main does not
- **THEN** main is left as it was, the session starts from origin's main, and the status line says main could not be fast-forwarded

#### Scenario: Local changes in the way
- **WHEN** the main checkout is on main with an uncommitted change to a file the incoming commits change
- **THEN** main and the change are left as they were, the session starts from origin's main, and the status line says main could not be fast-forwarded and why

#### Scenario: Checked out in another worktree
- **WHEN** Before branching is Pull default branch and main is checked out in the linked worktree C:\Users\me\source\worktrees\Northwind.Orders-main
- **THEN** main is left as it was, the session starts from origin's main, and the status line says main is checked out in that worktree and was not fast-forwarded

### Requirement: The wizard chooses what happens before branching
The wizard opened with `n` SHALL offer Before branching, with the choices Fetch origin, Pull default branch and Nothing, under Worktree base and before the opening prompt in Tab order, starting on the saved setting. A choice made there SHALL apply to that launch only and SHALL NOT change `config.json`. The wizard opened on a fixed folder SHALL NOT show it.

#### Scenario: Starts on the setting
- **WHEN** Before branching is saved as Pull default branch and the user opens the wizard with `n`
- **THEN** Before branching reads Pull default branch

#### Scenario: One launch only
- **WHEN** the setting is Fetch origin, the user chooses Nothing in the wizard and starts the session, then opens the wizard again
- **THEN** that launch makes no fetch, `config.json` still says Fetch, and the new wizard reads Fetch origin

#### Scenario: Fixed folder
- **WHEN** the user presses `n` on a worktree row
- **THEN** the wizard shows no Before branching choice

#### Scenario: The base choice no longer says it is stale
- **WHEN** the user opens the wizard with `n`
- **THEN** the Worktree base choice reads origin's default branch, without "as last fetched"

### Requirement: A repository or a root folder is chosen from configured roots
The wizard SHALL offer every git repository's main checkout found directly under the configured repository roots, and each root that exists as a folder choice shown by its full path, grouped under the headings Recent (the most recently used repositories, most recent first), Folders (no repository) (the roots) and Repositories (the rest, alphabetically), in that order. It SHALL NOT offer a linked worktree directly under a root, and SHALL leave out a group with no choices, heading and all.

#### Scenario: Filtering the picker
- **WHEN** the user types part of a repository name
- **THEN** the picker narrows to repositories whose names contain that text, case-insensitively

#### Scenario: Recently used first
- **WHEN** the picker opens
- **THEN** the ten most recently launched repositories appear under Recent, before the rest

#### Scenario: Old sibling worktree under a root
- **WHEN** the root holds Northwind.Orders and its linked worktree Northwind.Orders-fix-123
- **THEN** the picker offers Northwind.Orders and does not offer Northwind.Orders-fix-123

#### Scenario: Roots are folder choices
- **WHEN** the picker opens with the roots C:\Users\me\source\repos and D:\work, and Northwind.Templates was used recently
- **THEN** it lists Recent with Northwind.Templates, then Folders (no repository) with C:\Users\me\source\repos and D:\work, then Repositories with the other repositories

#### Scenario: A root that does not exist
- **WHEN** a configured root folder does not exist
- **THEN** it is not offered as a folder choice

#### Scenario: A group the filter empties
- **WHEN** the user types "Billing" and only Northwind.Billing matches
- **THEN** the picker shows only the Repositories heading and Northwind.Billing

#### Scenario: Filtering by a root's path
- **WHEN** the user types "work" with the root D:\work
- **THEN** D:\work stays listed under Folders (no repository)

### Requirement: The picker's headings are never selected
The wizard SHALL never rest its selection on a heading: it SHALL open, and reselect after the filter changes, on the first choice, and a move or click that lands on a heading SHALL move on to the nearest choice in the direction of the move, or back to the nearest choice the other way when there is none.

#### Scenario: Opening on the most recent repository
- **WHEN** the wizard opens with Northwind.Templates used recently
- **THEN** Northwind.Templates is selected, not the Recent heading

#### Scenario: Stepping down over a heading
- **WHEN** the last Recent choice is selected and the user presses Down
- **THEN** the first folder choice is selected

#### Scenario: Stepping up over the first heading
- **WHEN** the first choice is selected and the user presses Page Up
- **THEN** the first choice stays selected

#### Scenario: Clicking a heading
- **WHEN** the user clicks the Repositories heading while a Recent choice is selected
- **THEN** the first repository under Repositories is selected

### Requirement: A folder choice starts in the folder whatever Where says
A session started in a folder choice SHALL start in that folder, with no worktree made, whatever Where, the worktree base and Before branching say; they SHALL keep their values for the next choice, and the preview SHALL say the folder is not a repository and that Where does not apply.

#### Scenario: The preview for a folder choice
- **WHEN** the user selects C:\Users\me\source\repos
- **THEN** the preview says it runs in C:\Users\me\source\repos, which is not a repository, so Where does not apply

#### Scenario: Moving back to a repository
- **WHEN** Where reads New worktree, the user selects C:\Users\me\source\repos and then Northwind.Orders
- **THEN** Where still reads New worktree and the preview names the new worktree

### Requirement: The picker ignores blank characters before the filter
The repository filter SHALL ignore whitespace, control and format characters at its start when choosing which repositories to list, so a filter holding only such characters lists every repository. Characters after the first visible one, spaces included, SHALL still count. The filter's text SHALL be kept exactly as received.

#### Scenario: A stray space as the wizard opens
- **WHEN** the wizard lists Northwind.Orders and Northwind.Billing and the filter receives a single space
- **THEN** the filter still holds the space, both repositories are listed, and the problem line says nothing about the filter

#### Scenario: An invisible character in the filter
- **WHEN** the filter receives a zero-width space (U+200B) or an escape character (U+001B)
- **THEN** every repository is listed

#### Scenario: A space before the text
- **WHEN** the filter holds a space followed by "orders"
- **THEN** the list shows Northwind.Orders, as it would for "orders"

#### Scenario: A space inside the text still counts
- **WHEN** the wizard lists Northwind Orders and Northwind.Orders and the user types "d o"
- **THEN** only Northwind Orders is listed

#### Scenario: A filter that matches nothing visibly
- **WHEN** the user types "zzz" and no repository name contains it
- **THEN** the list is empty and the problem line says nothing about the filter

### Requirement: The status line names the launch's current step
While a session started from the wizard is being launched, the status line SHALL read `Starting <name>: <step> (<n> of <count>)...`, where the count is the number of steps that launch runs, in order: fetching or pulling origin's default branch (as `fetching origin/main` or `pulling origin/main`), creating the worktree, starting Claude Code and opening its tab. Until the first step begins it SHALL read `Starting <name>...`.

#### Scenario: A new worktree fetched from origin
- **WHEN** the user starts fix-123 in a new worktree from origin's default branch main with Before branching Fetch origin
- **THEN** the status line reads, in turn, `Starting fix-123: fetching origin/main (1 of 4)...`, `creating the worktree (2 of 4)`, `starting Claude Code (3 of 4)` and `opening its tab (4 of 4)`, each after `Starting fix-123: `

#### Scenario: Pull default branch
- **WHEN** Before branching is Pull default branch for the same launch
- **THEN** the first step reads `pulling origin/main (1 of 4)`

#### Scenario: No fetch
- **WHEN** the user starts fix-123 in a new worktree with Before branching Nothing, or with the base HEAD, or in a repository with no `origin/HEAD`
- **THEN** the steps are counted out of 3, starting with `creating the worktree (1 of 3)`

#### Scenario: No new worktree
- **WHEN** the user starts fix-123 on the current branch, in a folder choice or in an existing worktree
- **THEN** the steps are counted out of 2, starting with `starting Claude Code (1 of 2)`

#### Scenario: The spinner stays
- **WHEN** a step begins
- **THEN** the status line's words change and its spinner keeps turning until the launch's outcome replaces the words

#### Scenario: The launch ends early
- **WHEN** the workspace is not trusted or the start fails
- **THEN** the step words are replaced by that outcome's words as today, and no later step is shown

### Requirement: Refreshes wait while a session starts from the console
While a session started from the wizard is being launched, the Sessions and Worktrees tabs SHALL start no refresh on their timers or for a change on disc. A change seen meanwhile SHALL be kept, and each tab SHALL refresh after the launch ends, whatever its outcome. F5 and showing a tab SHALL still refresh at once, and a refresh already running SHALL run to its end.

#### Scenario: The new worktree's record
- **WHEN** creating the worktree writes its record under the repository's `.git\worktrees` folder
- **THEN** no worktrees scan starts until the launch ends, and a scan starts after it

#### Scenario: The Sessions timer
- **WHEN** Sessions refresh is 5 seconds and the launch takes 9 seconds
- **THEN** no listing starts during the launch, and the sessions are listed after it

#### Scenario: F5 during a launch
- **WHEN** the user presses F5 on the Worktrees tab while a launch runs
- **THEN** a scan starts at once

#### Scenario: A failed launch
- **WHEN** the launch fails at any step, or throws
- **THEN** the hold ends and the tabs refresh as after any action

### Requirement: The base is fetched while the wizard is open
Once a repository is chosen in the wizard, by Enter on it or by moving on from the list, and the form says a new worktree from origin's default branch with Fetch origin or Pull default branch, Cader SHALL start fetching that one branch, at most once per repository each time the wizard opens. At F5 the launch SHALL wait for that fetch when it is still running or finished within the last minute without failing, and SHALL fetch again otherwise. The fetch SHALL change no local branch or worktree.

#### Scenario: Fetched while the name is typed
- **WHEN** the user presses Enter on Northwind.Orders, takes five seconds to type fix-123 and presses F5
- **THEN** one fetch of origin's main is made, started when Enter was pressed, and the launch's first step passes as soon as it is shown

#### Scenario: Still fetching at F5
- **WHEN** the user presses F5 while that fetch is still running
- **THEN** the launch shows `fetching origin/main (1 of 4)` until the fetch ends and starts no second fetch

#### Scenario: An early fetch that failed
- **WHEN** the early fetch failed because origin could not be reached
- **THEN** F5 fetches again, and if that fails too the status line says origin could not be fetched, with git's reason, as for any failed fetch

#### Scenario: Left open
- **WHEN** the early fetch finished two minutes before the user presses F5
- **THEN** the launch fetches again

#### Scenario: Moving through the list
- **WHEN** the user moves the cursor over five repositories with the arrow keys without pressing Enter or moving on from the list
- **THEN** no fetch is started

#### Scenario: Pull default branch
- **WHEN** Before branching is Pull default branch and the early fetch has finished
- **THEN** the local default branch is fast-forwarded only after F5, as today

#### Scenario: The wizard cancelled
- **WHEN** the user presses Esc after the early fetch started
- **THEN** no session starts, the fetch runs to its end or the time limit for git commands, and nothing is shown about it

#### Scenario: Nothing chosen in the wizard
- **WHEN** the setting is Fetch origin and the user chooses Nothing in the wizard before choosing the repository
- **THEN** no fetch is made

### Requirement: A started session is never reported as a failed launch
Once the supervisor has started a session, the launch SHALL be reported as started, and a recent repository that cannot be recorded SHALL NOT stop the launch.

#### Scenario: The listing fails after the start
- **WHEN** the user starts fix-123 from the wizard, the supervisor starts it, and the sessions listing that follows exits with an error
- **THEN** fix-123's tab is open, the status line says fix-123 was started with no "Failed:" line, and the listing's failure shows only as any listing failure does on the Sessions tab

#### Scenario: The recent repository cannot be recorded
- **WHEN** the user starts fix-123 in Northwind.Orders and Cader's state folder refuses the recent-repository record
- **THEN** fix-123 is started and opened in its own tab as usual, and the refusal is recorded only in the diagnostic log

### Requirement: The wizard fits a smaller terminal or says it is too small
The new-session wizard SHALL fit the terminal it opens in, its repository list taking the rows its form leaves, with no control drawn over another. When the terminal is too small for every control and one repository row, the wizard SHALL NOT open, and the status line SHALL name the size the wizard needs and the size the terminal is.

#### Scenario: Windows Terminal's default size
- **WHEN** the user presses n on a 120 by 30 terminal with twelve repositories under the roots
- **THEN** the filter, at least one repository row, every form control and the buttons are on screen, and no control is drawn over another

#### Scenario: Four repositories at 120 by 36
- **WHEN** the user presses n on a 120 by 36 terminal with twelve repositories under the roots
- **THEN** at least four repository rows are listed whole, none of them under the Session name caption

#### Scenario: A narrow pane
- **WHEN** the user presses n on a 70 by 24 terminal
- **THEN** no dialog opens and the status line says the new-session window needs at least 80 columns and its rows, and that this terminal is 70 x 24

#### Scenario: The fixed-folder wizard on a narrow pane
- **WHEN** the user presses n on a worktree row on a 70 by 24 terminal
- **THEN** no dialog opens and the status line says the window needs at least 84 x 23 and this terminal is 70 x 24

### Requirement: A launch carries on while a dialog is open
A session being started SHALL carry on through every step whatever dialog the user opens meanwhile, and its tab SHALL open without waiting for that dialog to close; the status line SHALL show the launch's latest step once the dialog closes.

#### Scenario: Memory breakdown during a launch
- **WHEN** the user starts fix-123 from the wizard and, while it is creating its worktree, presses m on fix-456 and leaves the memory breakdown open
- **THEN** fix-123 is started and its tab opens while the breakdown is still open

#### Scenario: A branch question during a launch
- **WHEN** the user starts fix-123 and, while it is starting, removes a worktree whose branch Cader asks about
- **THEN** fix-123 is started and its tab opens while the question is still open

### Requirement: A new session's tab is found before the session is listed
Until a listing names a session started from the wizard, its tab SHALL be found by the session's job id wherever a session's tab is found (the TAB block, Enter, stop, rename, delete), and once a listing names it and its tab has claimed its registration, the tab SHALL be found by its session id as for any other session.

#### Scenario: Stopped straight after starting
- **WHEN** the user starts fix-123 from the wizard and presses x on its row as soon as it is listed
- **THEN** the session is stopped and its tab closes

#### Scenario: Enter on the new row
- **WHEN** the user presses Enter on fix-123's row while its tab is open
- **THEN** Cader switches to that tab rather than opening a second

#### Scenario: The new row's colour
- **WHEN** the first listing after the start names fix-123 before its tab has claimed its registration
- **THEN** fix-123's row shows the tab's colour all the same

### Requirement: A session can be started from the shell in the current folder, with a description
`cader here [name] [-p prompt] [-d description]` SHALL start a supervised session in the current folder on its current branch, named after the folder unless a name is given, with the opening prompt and the description when given, record the recent repository and the description, attach in the same tab, and exit 0 after a detach, 1 when the start failed or the command line could not be parsed, and 2 when the name, the opening prompt or the description is refused.

#### Scenario: Start here with a prompt
- **WHEN** the user runs cader here fix-tests -p "Fix the tests" in a trusted repository
- **THEN** a background session named fix-tests starts there with that opening prompt and the shell is attached to it until Ctrl+Z

#### Scenario: Start here with a description
- **WHEN** the user runs cader here fix-tests -d "Flaky orders suite" in a trusted repository
- **THEN** a background session named fix-tests starts there, and the console shows Flaky orders suite as its description

#### Scenario: A refused name
- **WHEN** the user runs cader here "a;b"
- **THEN** it exits 2 with the sentence for the refused name, and starts nothing

#### Scenario: A refused prompt
- **WHEN** the user runs cader here fix-tests -p "-fix the tests" in a trusted repository
- **THEN** it exits 2 with the sentence that an opening prompt cannot start with a dash, and starts nothing

#### Scenario: A refused description
- **WHEN** the user runs cader here fix-tests -d with a description the wizard would refuse
- **THEN** it exits 2 with the wizard's sentence for that description, and starts nothing

### Requirement: The trust tab starts the session from its draft
When the untrusted launch's draft was saved, the trust tab SHALL open with the session's name as its title and the colour a new session tab would get, and Claude Code SHALL leave by itself once the trust prompt is answered, with no step by hand; the tab SHALL then start the session from the draft in the same tab with the draft's name, opening prompt and description, attach to it, and forget the draft once it has started. Only the draft's id SHALL be on the tab's command line.

#### Scenario: Trust accepted
- **WHEN** the user accepts the trust prompt in that tab
- **THEN** Claude Code exits by itself, fix-tests starts as a background session in that directory with the opening prompt and description from the draft, the tab attaches to it, and the draft is forgotten

#### Scenario: The tab is the session's from the start
- **WHEN** the trust tab opens for fix-tests while the only live tab Cader opened is Red
- **THEN** the tab is titled `fix-tests` and coloured Blue, the next palette colour, and keeps that title and colour once the session is attached

#### Scenario: Trust declined or the start fails again
- **WHEN** the user declines the trust prompt in that tab
- **THEN** the tab says the workspace is not trusted, no session starts, and the draft is still offered by n

#### Scenario: The draft is gone
- **WHEN** the tab's draft was used or discarded before the trust prompt is answered there
- **THEN** the tab says the draft is gone and to start the session from Cader's wizard, and no session starts

#### Scenario: A long prompt
- **WHEN** the opening prompt is 20,000 characters long
- **THEN** the trust tab opens and the session starts with the whole prompt
