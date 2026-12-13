## ADDED Requirements

### Requirement: A submodule is its own main checkout
When git's common folder for a checkout is not named `.git`, as a submodule's is, Cader SHALL treat the checkout's top level as its main checkout.

#### Scenario: A session in a submodule
- **WHEN** a session runs in a submodule of Northwind.Orders
- **THEN** its row's main checkout is the submodule's folder, not a folder inside Northwind.Orders' `.git`
