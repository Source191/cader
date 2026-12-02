# Spec Delta

## MODIFIED Requirements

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
