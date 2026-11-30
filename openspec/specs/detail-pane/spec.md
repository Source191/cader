# detail-pane Specification

## Purpose
A pane under the Sessions and Worktrees tables that shows the selected session or worktree in full, so the tables keep only what is worth scanning down and the user reads why a session waits and what a worktree holds without leaving the console.

## Requirements

### Requirement: The pane shows the selected session
On the Sessions tab the pane SHALL show what the selected row does not, titled with its name: what it waits for, when it started and was last prompted, the full folder, the session id, the worktree, the branch, its tab, the folder's changes, its memory, its account and its description. A fact that cannot be read SHALL show as unavailable without hiding the rest.

#### Scenario: A session at a permission prompt
- **WHEN** fix-123 is selected, listed as waiting for a permission prompt, started at 14:02 today in a Cader tab coloured yellow, in the worktree Northwind.Orders-fix-123 on branch fix-123 with three changed files
- **THEN** the pane is titled fix-123 and reads Waiting permission prompt, Started 14:02 (5m ago), Worktree fix-123, Branch fix-123, Tab open, yellow, and Changes 3 changed files · 0 unpushed commits with the last commit's age

#### Scenario: Facts in two columns of five rows
- **WHEN** a session is selected
- **THEN** the pane's left column reads, top to bottom, Waiting, Folder, Worktree, Branch and Changes, and its right column Started, Prompted, Session, Tab and Memory, each fact beside the one in the same row, and Account follows on a sixth row under the left column with nothing beside it, and Description on a seventh

#### Scenario: A session never sent a prompt
- **WHEN** a session that needs input and has no transcript is selected
- **THEN** the pane's Waiting line reads a first prompt

#### Scenario: A working session
- **WHEN** a working session is selected
- **THEN** the pane's Waiting line reads nothing

#### Scenario: The main checkout
- **WHEN** a session running in C:\Users\me\source\repos\Northwind.Orders on branch main is selected
- **THEN** the pane reads Worktree main checkout and Branch main

#### Scenario: Memory in the pane
- **WHEN** a running session whose tree uses 903 MB is selected
- **THEN** the pane's Memory line reads 903 MB and names m for the breakdown

#### Scenario: A stopped session
- **WHEN** a stopped session is selected
- **THEN** the pane shows its folder and branch and reads nothing to measure for its memory

#### Scenario: A terminal session
- **WHEN** a plain claude session in its own terminal is selected
- **THEN** the pane shows its facts and its Tab line reads its own terminal

#### Scenario: A session under the current login
- **WHEN** a session owned by the account labelled work, me@northwind.example in Northwind Traders, is selected while that account is logged in
- **THEN** the pane's Account line reads work · me@northwind.example · Northwind Traders · logged in now

#### Scenario: A session under another account
- **WHEN** a session owned by the account labelled personal, me@home.example, is selected while another account is logged in
- **THEN** the pane's Account line reads personal · me@home.example, followed by its organisation and log in as me@home.example to resume it

#### Scenario: An owner not seen yet
- **WHEN** a session whose owner Cader has never seen logged in is selected
- **THEN** the pane's Account line says the account has not been seen logged in, and that logging in as it once lets Cader name it

#### Scenario: No recorded owner
- **WHEN** a session whose transcript has no `session-owner` line is selected
- **THEN** the pane's Account line says Claude Code did not record the account for this session

#### Scenario: A description
- **WHEN** a session described as Chase the flaky stock import is selected
- **THEN** the pane's Description line reads Chase the flaky stock import, cut with an ellipsis where the pane is too narrow

#### Scenario: No description
- **WHEN** a session without a description is selected
- **THEN** the pane's Description line reads none (i adds one)

### Requirement: The last prompt is the transition Cader saw
The pane's Prompted line SHALL show the most recent time, while this Cader ran, that the session left needs input or idle for working, which is when a prompt or an answer reached it. When Cader has not seen such a transition for the session, the line SHALL say so rather than guess, and the transcript SHALL NOT be read for it.

#### Scenario: An answer reaches the session
- **WHEN** fix-123 was needs input at one refresh and working at the next, at 14:03
- **THEN** its Prompted line reads 14:03 and the minutes since

#### Scenario: Not seen
- **WHEN** a session has been idle since Cader started
- **THEN** its Prompted line reads not seen since the console started

### Requirement: The pane shows the selected worktree
On the Worktrees tab the pane SHALL show, for the selected row and titled with its folder's name: the health with its reason in full, the branch and its merge state against origin's default branch (or the branch's flag's reason in place of the merge state when the branch is flagged), the pull request, the full folder, whether and when Cader created it, and its changed files and unpushed commits.

#### Scenario: A worktree with unpushed commits
- **WHEN** Northwind.Billing-invoice-pdf, created by Cader on 23 October, with twelve unpushed commits on invoice-pdf, is selected
- **THEN** the pane reads Health ok, Branch invoice-pdf, not merged into origin/main, Created by Cader, 23 Oct 09:14, Changes 0 changed files · 12 unpushed commits, lists the five newest commits with hash, age and subject, and ends with 7 more

#### Scenario: A broken leftover
- **WHEN** a broken leftover folder is selected
- **THEN** the pane's Health line gives the reason in full, and the git lines read unavailable

#### Scenario: A locked worktree
- **WHEN** a worktree git reports as locked with a reason is selected
- **THEN** the pane's Health line reads locked and the reason

#### Scenario: A flagged worktree
- **WHEN** the worktree Northwind.Orders-fix-123, whose branch's upstream is gone, is selected
- **THEN** the pane reads Branch fix-123 · origin no longer has it, as of the last fetch

### Requirement: The pane lists a worktree's unpushed commits or changed files
Beneath the worktree's details the pane SHALL list its unpushed commits as far as five, or its changed files when none are unpushed, then how many more.

#### Scenario: A worktree with changes and nothing unpushed
- **WHEN** a worktree with two changed files and no unpushed commits is selected
- **THEN** the pane lists the two changed files in place of commits

### Requirement: The pane shows a branch row or an origin row
For a branch row or an origin row the pane SHALL be titled with the branch, SHALL read no git, and SHALL show the health with its reason, the branch with its flag's reason, the pull request, the repository's folder in place of the folder and Created, and the branch's unpushed commits (or that an origin row has no local branch), with nothing listed beneath.

#### Scenario: A branch row
- **WHEN** the branch row spike-refunds of Northwind.Orders, with two commits on no remote branch and no pull request, is selected
- **THEN** the pane is titled spike-refunds and reads Branch spike-refunds · no pull request on its host, Repository C:\Users\me\source\repos\Northwind.Orders and Changes 2 unpushed commits, and lists no commits or changed files of the main checkout

### Requirement: The pane fits its facts
The pane SHALL sit under the table, behind a divider titled with the selected row's name, and SHALL be exactly as tall as its tab's facts can be: five rows on the Sessions tab and eleven on the Worktrees tab, whatever row is selected, so the table's height never changes with the selection. The Config tab SHALL have no pane. The spinner shown while a table waits for its first rows SHALL sit in the table, above the pane.

#### Scenario: Moving between rows
- **WHEN** the user moves from a worktree with twelve unpushed commits to one with none
- **THEN** the table keeps the same number of rows on screen

#### Scenario: The first worktrees scan
- **WHEN** the Worktrees tab is first shown and its scan has not finished
- **THEN** the waiting spinner and its words are drawn in the middle of the table's area, not in the pane

### Requirement: Detail never delays the listing
Reading a row's detail SHALL run off the UI thread, for the selected row only and only while its tab is shown, once the selection has rested on the row for 150 ms, and at once after each refresh and when its tab is shown again, and SHALL NOT delay a refresh of the table; a detail that arrives after the selection has moved on, or after a newer detail has been shown, SHALL be dropped. A worktree's facts that do not depend on each other SHALL be read at the same time.

#### Scenario: Slow git
- **WHEN** the merge check for the selected worktree takes four seconds
- **THEN** the table refreshes on time and the pane's Branch line fills in when the answer arrives

#### Scenario: Selection moves while loading
- **WHEN** the user moves the selection before the previous row's detail has arrived
- **THEN** the pane shows the new row's detail only

#### Scenario: Moving through rows
- **WHEN** the user holds Down across ten worktree rows, resting under 150 ms on each, and stops on spike
- **THEN** detail is read for spike only

#### Scenario: Facts read together
- **WHEN** the selected worktree's merge check takes two seconds and its unpushed commits take one second
- **THEN** the pane has both about two seconds after the selection rests on it

### Requirement: The pane's times are local
Every time of day and date the pane shows (Started, Prompted and Created) SHALL be in the user's local time zone, using the offset that zone had at that moment, not the offset it has now. A time SHALL be shown as today, by hour and minute alone, only when it falls on the current local date. How long ago a time was SHALL NOT depend on the time zone.

#### Scenario: A summer start in the UK
- **WHEN** the local time zone is the UK's, it is 14:37 local time on 15 July and fix-123 started at 13:32 UTC that day
- **THEN** the pane reads Started 14:32 (5m ago)

#### Scenario: Before the clocks went back
- **WHEN** the local time zone is the UK's, it is 1 November and a worktree was created by Cader at 08:14 UTC on 23 October
- **THEN** the pane reads Created by Cader, 23 Oct 09:14

#### Scenario: Today is the local date
- **WHEN** the local time zone is Nairobi's (UTC+3), it is 03:30 local time on 2 November (00:30 UTC) and a session started at 21:30 UTC on 1 November
- **THEN** the pane reads Started 00:30 (3h00m ago), as a time today, though the two times fall on different UTC dates

### Requirement: Changed files are listed by their names
When the pane lists a worktree's changed files, each SHALL be shown by its path as named, whatever letters it holds, never as git's quoted escape of the name.

#### Scenario: An accented file name
- **WHEN** a worktree with no unpushed commits has the new file naïve.txt
- **THEN** the pane lists naïve.txt

### Requirement: A tab reads one row's detail at a time
A tab SHALL read at most one row's detail at a time; a selection that rests on a row while a read runs SHALL wait for it, and SHALL then read only the row selected by then. A read SHALL NOT be stopped part-way for the selection moving on.

#### Scenario: Stepping slowly down
- **WHEN** the user steps down twenty worktrees, resting over 150 ms on each, while the first one's detail is being read
- **THEN** no more than one row's detail is read at once on that tab, and once the user stops the pane shows the row it rests on

#### Scenario: Passed rows are never read
- **WHEN** the selection rests on fix-456 and then on fix-789 while fix-123's detail is being read
- **THEN** fix-456's detail is never read and fix-789's is read next

### Requirement: The pane says why a pull request is not shown
On the Worktrees tab the pane's PR line SHALL name the reason when a row's pull request could not be looked up, and SHALL read none only when the host listed none for the branch.

#### Scenario: gh is not installed
- **WHEN** a worktree of a GitHub repository is selected and `gh` was not found
- **THEN** the PR line reads needs the GitHub CLI (gh)

#### Scenario: Not signed in
- **WHEN** the lookup answered that the user must sign in to the Azure CLI
- **THEN** the PR line reads sign in with az login

#### Scenario: No pull request
- **WHEN** the host lists no pull request for the branch
- **THEN** the PR line reads none
