## ADDED Requirements

### Requirement: A failed folder read is asked again
Cader SHALL keep what git says about a session's folder for 30 seconds only when git answered: the folder's checkout, or that the folder is outside a repository. When git fails for any other reason, Cader SHALL NOT keep that answer, SHALL show the folder's last answer from git when it has one, and the next refresh SHALL ask git again.

#### Scenario: A one-off git failure
- **WHEN** git fails once while locating C:\Users\me\source\worktrees\Northwind.Orders-fix-123, and the sessions refresh again five seconds later
- **THEN** the second refresh asks git again, and the fix-123 session's row is under the Northwind.Orders heading with its pull request

#### Scenario: A failure after a good read
- **WHEN** fix-123's folder was located in Northwind.Orders at 10:00 and git fails while locating it at 10:01
- **THEN** the 10:01 refresh shows the fix-123 session under the Northwind.Orders heading with its pull request, and the next refresh asks git again

#### Scenario: A folder outside any repository
- **WHEN** git says C:\Users\me\scratch\notes is not a git repository, and the sessions refresh again five seconds later
- **THEN** git is not asked again about that folder until 30 seconds have passed, and its row stays under the heading ~\scratch\notes
