# session-launch Delta

## ADDED Requirements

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
When the untrusted launch's draft was saved, the trust tab SHALL, once Claude Code exits, start the session from the draft in the same tab with the draft's name, opening prompt and description, attach to it, and forget the draft once it has started. Only the draft's id SHALL be on the tab's command line.

#### Scenario: Trust accepted
- **WHEN** the user accepts the trust prompt in that tab and exits Claude Code
- **THEN** fix-tests starts as a background session in that directory with the opening prompt and description from the draft, the tab attaches to it, and the draft is forgotten

#### Scenario: Trust declined or the start fails again
- **WHEN** the user exits Claude Code in that tab without accepting the trust prompt
- **THEN** the tab says the workspace is not trusted, no session starts, and the draft is still offered by n

#### Scenario: The draft is gone
- **WHEN** the tab's draft was used or discarded before Claude Code exits there
- **THEN** the tab says the draft is gone and to start the session from Cader's wizard, and no session starts

#### Scenario: A long prompt
- **WHEN** the opening prompt is 20,000 characters long
- **THEN** the trust tab opens and the session starts with the whole prompt

## MODIFIED Requirements

### Requirement: Untrusted workspaces are handled
When starting the session fails because the directory's workspace is not trusted, Cader SHALL open a Claude Code tab in that directory so the trust prompt can be accepted, and the status line and the tab SHALL say what happens next. When the launch's draft could not be saved, the tab SHALL only run Claude Code and say to retry from the console.

#### Scenario: Workspace not trusted
- **WHEN** the user starts fix-tests with an opening prompt and a description in Northwind.Orders, which Claude Code does not trust yet
- **THEN** a Claude Code tab opens in the launch's directory, the status line reads `Northwind.Orders is not a trusted workspace yet. Accept the trust prompt in the Claude tab and exit Claude; fix-tests then starts there with your prompt and description.`, and the draft is kept

#### Scenario: Folder name with an apostrophe
- **WHEN** the untrusted folder is named with a straight or curly apostrophe, such as `Bob's tools`
- **THEN** the trust tab shows its message with the folder name exactly as it is and starts Claude Code there

## REMOVED Requirements

### Requirement: A session can be started from the shell in the current folder
**Reason**: `cader here` now takes a description, so the scenario that refused `-d` no longer holds.
**Migration**: Replaced by "A session can be started from the shell in the current folder, with a description".
