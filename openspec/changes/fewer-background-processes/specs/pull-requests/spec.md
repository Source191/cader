## MODIFIED Requirements

### Requirement: Lookups are made per repository and cached
Cader SHALL ask a host for a repository's latest 100 pull requests at a time, only for repositories that have a row on screen, SHALL reuse a repository's answer for 60 seconds and a failed or unavailable answer for three minutes, SHALL NOT start a second lookup for a repository while one runs, and SHALL run at most two lookups at once.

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
- **THEN** two lookups run at once and the rest follow as each finishes

## ADDED Requirements

### Requirement: Lookups wait while a worktrees scan reads git
A pull-request lookup that is due while a worktrees scan is reading git SHALL start no host program until that scan has finished reading, and SHALL then start as it would have. Rows SHALL keep showing what the lookups already answered meanwhile, and no refresh SHALL wait for the lookup.

#### Scenario: The scan after a launch
- **WHEN** a session started from the wizard ends its launch, the sessions listing finds Northwind.Orders' answer older than 60 seconds, and the worktrees scan that follows takes 1.2 seconds
- **THEN** no `az` or `gh` runs for Northwind.Orders until the scan has read git, and its lookup starts then

#### Scenario: No scan running
- **WHEN** the Sessions tab refreshes while no worktrees scan is running and Northwind.Orders' answer is older than 60 seconds
- **THEN** its lookup starts at once, as before

#### Scenario: Rows during the wait
- **WHEN** fix-123's row showed #123 open before the scan, and its repository's lookup is waiting for the scan
- **THEN** the scan's rows show #123 open, and the sessions rows do too

### Requirement: Only a local branch's creation is read
A lookup SHALL read the creation of an on-screen branch only when the branch exists in the repository as a local branch. A branch only on origin SHALL be treated as having no record of its creation without asking git, and its row SHALL show what it shows today.

#### Scenario: A branch only on origin
- **WHEN** the Worktrees tab shows an origin row for fix-77, which exists only on origin, and Northwind.Orders is looked up
- **THEN** git is not asked for fix-77's reflog, and fix-77's row shows its pull request as before

#### Scenario: A local branch
- **WHEN** fix-123 exists locally and Northwind.Orders is looked up
- **THEN** fix-123's creation is read from its reflog, and a pull request that finished before it is left out as before
