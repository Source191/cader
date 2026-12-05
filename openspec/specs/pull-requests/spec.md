# pull-requests Specification

## Purpose
Shows the pull request for each listed branch, from GitHub or Azure DevOps, in the sessions and worktrees tables, and opens it in the browser, so the user can see where a branch stands without leaving Cader.

## Requirements

### Requirement: Rows show their branch's pull request
The sessions view and the worktrees view SHALL show a PR column naming the pull request for the row's branch in its repository: `#` and the number for GitHub, `!` and the number for Azure DevOps, followed by its state. The column SHALL be blank when the row has no branch, the branch has no pull request, or it cannot be looked up.

#### Scenario: Open GitHub pull request
- **WHEN** a session runs on branch fix-123 of a GitHub repository whose pull request 123 from that branch is open
- **THEN** its row shows #123 open

#### Scenario: Azure DevOps draft
- **WHEN** a worktree's branch has Azure DevOps pull request 4521 as a draft
- **THEN** its row shows !4521 draft

#### Scenario: Merged and abandoned
- **WHEN** the only pull requests for two branches are a merged GitHub one numbered 88 and an abandoned Azure DevOps one numbered 4400
- **THEN** the rows show #88 merged and !4400 abandoned

#### Scenario: No pull request
- **WHEN** a row's branch has no pull request
- **THEN** its PR column is blank

### Requirement: The host comes from the origin remote
Cader SHALL decide where to look from the repository's origin remote URL: a GitHub HTTPS or SSH URL names an owner and repository; an Azure DevOps URL on dev.azure.com, visualstudio.com or their SSH hosts names an organisation, project and repository. A user name before the host in an HTTPS URL SHALL be accepted on either host and never kept. A repository with no origin remote, or one on any other host, SHALL have no pull requests looked up.

#### Scenario: GitHub over SSH
- **WHEN** origin is git@github.com:northwind/Northwind.Orders.git
- **THEN** pull requests are looked up in northwind/Northwind.Orders on GitHub

#### Scenario: GitHub over HTTPS with a user name
- **WHEN** origin is https://northwind@github.com/northwind/Northwind.Orders.git
- **THEN** pull requests are looked up in northwind/Northwind.Orders on GitHub, and the user name is not part of what is looked up

#### Scenario: Azure DevOps with a space in the project
- **WHEN** origin is https://northwind@dev.azure.com/northwind/Northwind%20Trading/_git/Northwind.Orders
- **THEN** pull requests are looked up in organisation northwind, project Northwind Trading, repository Northwind.Orders

#### Scenario: Other host
- **WHEN** origin is https://gitlab.com/northwind/Northwind.Orders.git
- **THEN** no lookup runs and the PR column is blank for that repository

### Requirement: Lookups never delay the listing
Looking up pull requests SHALL run off the UI thread and SHALL NOT delay a refresh of either table: rows SHALL appear with a blank PR column until the repository's first answer arrives, and a later refresh SHALL show it.

#### Scenario: First refresh after start
- **WHEN** Cader starts and the pull request lookup for a repository takes four seconds
- **THEN** the sessions in that repository are listed at once with a blank PR column, and the refresh after the answer arrives shows their pull requests

### Requirement: An open pull request wins over older ones
When a branch has more than one pull request, the row SHALL show the open (or active) one, counting drafts as open; when none is open it SHALL show the most recent.

#### Scenario: Reopened work
- **WHEN** branch fix-123 has closed pull request 90 and open pull request 97
- **THEN** the row shows #97 open

#### Scenario: Nothing open
- **WHEN** branch fix-123 has abandoned pull request 4400 and completed pull request 4460
- **THEN** the row shows !4460 completed

### Requirement: The pull request key opens it in the browser
The pull request key SHALL open the selected row's pull request in the default browser, without passing Cader's Claude Code session markers to it, and the status line SHALL name it, in both views. An Azure DevOps pull request's page SHALL be built from the organisation, project and repository of the origin remote, URL-encoded, and the pull request's number, never from a URL in the host's answer.

#### Scenario: Open from the sessions view
- **WHEN** the user presses the pull request key on a row whose pull request is !4521
- **THEN** that pull request's page opens in the default browser, without Cader's Claude Code session markers in the browser's environment, and the status line says !4521 was opened

#### Scenario: Azure DevOps page from the remote
- **WHEN** origin is https://dev.azure.com/northwind/Northwind%20Trading/_git/Northwind.Orders and the row's pull request is !4521, listed by az with no web URL
- **THEN** the page https://dev.azure.com/northwind/Northwind%20Trading/_git/Northwind.Orders/pullrequest/4521 opens

### Requirement: A missing pull request is explained
When the selected row shows no pull request, the pull request key SHALL open nothing and the status line SHALL say why: no row is selected, the row has no branch, the repository has no origin remote, the host is not GitHub or Azure DevOps, the `gh` or `az` CLI is not installed, the user is not signed in to it, the lookup is still running, it failed, the branch has no pull request at all, or the branch name holds a character the Azure CLI cannot be given.

#### Scenario: Not signed in
- **WHEN** the user presses the pull request key on a row of an Azure DevOps repository and `az` reports that the user must sign in
- **THEN** nothing opens and the status line says to sign in to the Azure CLI

#### Scenario: CLI missing
- **WHEN** the user presses the pull request key on a row of a GitHub repository and `gh` is not installed
- **THEN** nothing opens and the status line says the GitHub CLI is needed to show pull requests

#### Scenario: Still looking
- **WHEN** the user presses the pull request key before the branch's first lookup has answered
- **THEN** nothing opens and the status line says the pull request is still being looked up

#### Scenario: No pull request
- **WHEN** the user presses the pull request key on a row whose branch has no pull request
- **THEN** nothing opens and the status line says no pull request was found for the row's branch, with no mention of a limit

#### Scenario: Branch not given to az
- **WHEN** the user presses the pull request key on a row of an Azure DevOps repository whose branch is feature/x&calc
- **THEN** nothing opens and the status line says the branch name holds a character the Azure CLI cannot be given

### Requirement: Remote names never run as commands
Names taken from a remote URL, and the branch name, SHALL reach the `gh` or `az` CLI only as arguments, never as command text.

#### Scenario: Ampersand in a project name
- **WHEN** origin names an Azure DevOps project called Northwind&Trading
- **THEN** no lookup runs and the PR column is blank for that repository

#### Scenario: Ampersand in a branch name
- **WHEN** a worktree of an Azure DevOps repository is on the branch feature/x&calc
- **THEN** az is not started for it, its PR column is blank, and the pull request key says the branch name holds a character the Azure CLI cannot be given

#### Scenario: Slash in a branch name
- **WHEN** a worktree of an Azure DevOps repository is on the branch feature/refund-retry
- **THEN** az is asked for that branch

#### Scenario: Any branch name on GitHub
- **WHEN** a worktree of a GitHub repository is on the branch feature/x&calc
- **THEN** gh is asked for that branch, since gh is an executable and reads its arguments as given

### Requirement: Pull request links are https
A pull request SHALL be shown and opened only when its page address uses https; a listed pull request with any other address SHALL be left out of the answer as if the host had not listed it.

#### Scenario: A link with another scheme
- **WHEN** the GitHub listing gives a pull request whose url is file:///C:/Users/me/notes.html
- **THEN** that pull request is not shown and the pull request key does not open it

#### Scenario: An https link
- **WHEN** the GitHub listing gives a pull request whose url is https://github.com/northwind/Northwind.Orders/pull/123
- **THEN** the row shows it and the pull request key opens that address

### Requirement: Lookups are made per repository and cached
Cader SHALL ask a host for a repository's latest 100 pull requests at a time, only for repositories that have a row on screen, SHALL reuse a repository's answer for 60 seconds and a failed or unavailable answer for three minutes, SHALL NOT start a second lookup for a repository while one runs, and SHALL run at most four lookups at once.

#### Scenario: Several sessions in one repository
- **WHEN** three sessions run on three branches of the same repository, which has 40 pull requests
- **THEN** one lookup is made for the repository and each row takes its pull request from that answer

#### Scenario: Repositories without a row are left alone
- **WHEN** forty repositories sit under the roots and the worktrees view shows rows for three of them
- **THEN** lookups run for those three repositories and for no other repository

#### Scenario: Within the window
- **WHEN** the tables refresh every five seconds for 50 seconds after a repository was looked up
- **THEN** no further lookup is made for that repository

#### Scenario: Window passed
- **WHEN** a refresh happens more than 60 seconds after a repository's last lookup
- **THEN** a new lookup starts and the rows keep the previous answer until it arrives

#### Scenario: Unavailable answer kept longer
- **WHEN** the host CLI reported the user is not signed in and the tables refresh for two minutes
- **THEN** no further lookup is made for that repository until three minutes have passed

#### Scenario: Older open pull request
- **WHEN** a branch's open pull request is older than the repository's latest 100 pull requests
- **THEN** its row still shows that pull request

#### Scenario: A pull request just opened
- **WHEN** a pull request is opened for fix-123 and the repository is looked up again a minute later
- **THEN** fix-123's row shows the new pull request

#### Scenario: Bounded burst
- **WHEN** twelve repositories need a lookup at the same moment
- **THEN** four lookups run at once and the rest follow as each finishes

### Requirement: An Azure DevOps name that is not plain text is an unknown host
An Azure DevOps organisation, project or repository name that is not plain text for a batch file (the external-tools rule says which characters are) SHALL be treated as an unknown host: no lookup SHALL run for that repository and its rows' PR column SHALL be blank.

#### Scenario: Percent sign in an organisation name
- **WHEN** origin names an Azure DevOps organisation called north%wind
- **THEN** az is not started for that repository and its PR column is blank

### Requirement: A branch name that is not plain text is not given to az
A branch name that is not plain text for a batch file SHALL NOT be given to az: no lookup of that branch on its own SHALL run, and its row SHALL show a pull request only when the repository's answer holds one for it. Otherwise the row's PR column SHALL be blank, and the pull request key SHALL say the branch name was not given to the Azure CLI.

#### Scenario: Percent sign in a branch name
- **WHEN** a worktree of an Azure DevOps repository is on the branch fix/50%-off and the repository's answer holds no pull request for it
- **THEN** az is not started for that branch, its PR column is blank, and the pull request key says the branch name was not given to the Azure CLI

#### Scenario: Found in the repository's answer
- **WHEN** a worktree of an Azure DevOps repository is on the branch fix/50%-off and the repository's answer holds pull request 42 for it
- **THEN** its PR column shows pull request 42, and the branch name was never part of an az command

### Requirement: A pull request records its head commit
Each pull request a lookup finds SHALL carry the commit its source branch pointed at as the host last recorded it: GitHub's head commit, or Azure DevOps's last merge source commit. A pull request whose head commit is missing or is not a commit id SHALL still be shown, with no head commit.

#### Scenario: GitHub head commit
- **WHEN** the GitHub CLI lists merged pull request #298 with the head commit d6ed49cf…
- **THEN** the pull request is shown as #298 merged and its head commit is d6ed49cf…

#### Scenario: Azure DevOps last merge source
- **WHEN** az lists completed pull request 4521 whose last merge source commit is 9c923515…
- **THEN** the pull request is shown as !4521 completed and its head commit is 9c923515…

#### Scenario: Unreadable head commit
- **WHEN** a listed pull request's head commit is blank
- **THEN** the pull request is still shown, and its branch is never flagged left behind

### Requirement: A reused branch name does not show an earlier branch's pull request
A merged, closed, completed or abandoned pull request that finished before the row's local branch was created SHALL be left out of the branch's answer, as if the host had not listed it. The branch's creation time SHALL be git's own record of creating it, the oldest entry of its reflog; with no such record nothing SHALL be left out. An open, active or draft pull request SHALL never be left out.

#### Scenario: Branch name reused after a merge
- **WHEN** branch c-status was created from origin/main at 09:12 on 22 November 2026 and its only pull request, #371, merged at 14:28 on 21 November
- **THEN** its row's PR column is blank, the Worktrees tab flags it · no PR, and the pull request key says no pull request was found for the branch

#### Scenario: Merged after the branch was created
- **WHEN** branch fix-123 was created at 09:00 and its pull request #123 merged at 16:00 the same day
- **THEN** its row shows #123 merged

#### Scenario: A newer pull request after an old one
- **WHEN** branch c-status was created after #371 merged and has since had pull request #380 merged
- **THEN** its row shows #380 merged

#### Scenario: Open pull request older than the local branch
- **WHEN** the user creates a local branch fix-123 to review a colleague's pull request #123, opened the day before and still open
- **THEN** its row shows #123 open

#### Scenario: Abandoned on Azure DevOps before the branch was created
- **WHEN** branch fix-4400 was created after its only pull request, !4400, was abandoned
- **THEN** its row's PR column is blank

#### Scenario: No record of the branch's creation
- **WHEN** a branch's reflog has expired, or the branch came with a clone, and its only pull request merged a week ago
- **THEN** its row shows that pull request merged, as before

### Requirement: A pull request records when it finished
Each finished pull request a lookup finds SHALL carry when it finished as its host recorded it: GitHub's closed time (set for a merged pull request too) or Azure DevOps's closed date. A finished pull request whose time is missing or unreadable SHALL still be shown, and SHALL never be left out as an earlier branch's.

#### Scenario: GitHub merged pull request
- **WHEN** the GitHub CLI lists merged pull request #371 closed at 2026-11-21T14:28:23Z
- **THEN** the pull request is shown as #371 merged and finished at 14:28:23 UTC on 21 November 2026

#### Scenario: Azure DevOps completed pull request
- **WHEN** az lists completed pull request 4521 with the closed date 2026-11-20T10:05:00Z
- **THEN** the pull request is shown as !4521 completed and finished at 10:05 UTC on 20 November 2026

#### Scenario: Unreadable finish time
- **WHEN** a listed merged pull request's closed time is missing
- **THEN** the pull request is still shown, whenever its branch was created

### Requirement: A branch older than the latest 100 is looked up on its own
When a repository's answer holds exactly 100 pull requests and none for a branch with a row on screen, Cader SHALL look that branch up on its own and reuse that answer for 15 minutes; when the answer holds fewer than 100, a branch missing from it SHALL have no pull request and SHALL NOT be looked up on its own.

#### Scenario: An old branch in a busy repository
- **WHEN** a repository's answer holds 100 pull requests, none for spike, whose pull request is older
- **THEN** spike is looked up on its own, its row shows that pull request, and spike is not looked up on its own again for 15 minutes

#### Scenario: A branch with no pull request in a small repository
- **WHEN** a repository's answer holds 12 pull requests, none for fix-123
- **THEN** fix-123 is not looked up on its own and its row shows no pull request

### Requirement: A pull request row of the wrong shape is skipped
A pull request listing row with a property of the wrong type SHALL be left out, as one missing the property is, and the other rows SHALL be listed.

#### Scenario: A number given as text
- **WHEN** `az repos pr list` answers one row whose `pullRequestId` is text and one well-formed row
- **THEN** the well-formed row's pull request is shown

### Requirement: A fork's pull request is not a branch's
Cader SHALL leave out of every GitHub listing a pull request whose head is in another repository, so a fork's branch of the same name never shows its pull request on this repository's row.

#### Scenario: A fork opens a pull request from its own fix-123
- **WHEN** the repository's branch fix-123 has no pull request and a fork's fix-123 has one
- **THEN** the row for fix-123 shows no pull request

### Requirement: A short listing answers every branch
When the repository's listing holds fewer than 100 pull requests, a branch missing from it SHALL have no pull request, whatever its name, and is never looked up on its own.

#### Scenario: An unsafe Azure DevOps branch with no pull request
- **WHEN** an Azure DevOps repository lists 12 pull requests and none is from fix/50%-off
- **THEN** the row for fix/50%-off shows no pull request

### Requirement: A branch's failed lookup is tried again after three minutes
A branch's own lookup that failed SHALL be kept for three minutes, as a repository's failure is; one that answered SHALL be kept for fifteen.

#### Scenario: gh fails once
- **WHEN** an old branch's own lookup fails and the branch is still on screen three minutes later
- **THEN** Cader looks it up again
