# console-layout Delta

## ADDED Requirements

### Requirement: Every question shows in full and names what it acts on
Every dialog that asks a question SHALL show every line of the question inside the dialog, above its buttons, with every character as written (an underscore included). A question about a branch SHALL name the branch and its repository and say what deleting it loses; a typed confirmation SHALL name the repository, the branch when the row is on one, and what Esc keeps.

#### Scenario: The branch a removal leaves
- **WHEN** removing a worktree leaves its unmerged branch fix_123 in Northwind.Inventory
- **THEN** the Delete branch dialog shows Branch fix_123 in Northwind.Inventory is not merged, and that its commits on no remote branch are lost if it is deleted

#### Scenario: d on a branch row
- **WHEN** the user presses d on the branch row spike-refunds of Northwind.Inventory
- **THEN** the dialog asks to delete the local branch spike-refunds in Northwind.Inventory, every line shown

#### Scenario: A forced removal
- **WHEN** the user presses D on a worktree of Northwind.Inventory on branch fix-123
- **THEN** the dialog names Northwind.Inventory and fix-123 above the folder name to type, and its last line says Esc keeps the worktree

#### Scenario: A forced branch deletion
- **WHEN** the user presses D on a branch row
- **THEN** the dialog names the repository, and its last line says Esc keeps the branch

#### Scenario: A one-line question
- **WHEN** an action is running and the user presses q
- **THEN** the Quit dialog shows its question above its buttons
