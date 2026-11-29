## MODIFIED Requirements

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

## ADDED Requirements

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
