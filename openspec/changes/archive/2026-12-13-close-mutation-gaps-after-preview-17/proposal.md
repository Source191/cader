# Proposal

## Why

The mutation run after 0.27.0-preview.17 (run 49157359009) failed: it tested 4,337 mutants, because #484's renames touched tests that cover most of Core, and left 7. None is in code #483 or #484 changed, and one is a real miss: the reset question's on and off for the PowerShell profile setting, which #482 added, has no test, so its four mutants had no coverage. Two more survived because the only facts that check them read a value built in a static field, which Stryker cannot credit (`.claude\rules\mutation-testing.md`, stryker-mutator/stryker-net#3742). The last, removing the wait for a free lookup slot in `PullRequestCatalogue`, fails `RunAtMostFourLookupsAtOnce` when made by hand, so the runner's verdict on it needs checking before anything is written for it.

**Implement with:** Sonnet 5.5 at medium effort: four facts in existing test classes and a scoped Stryker run; no production code.

## What Changes

- **The PowerShell profile's reset wording:** a fact asks to reset the setting while it is on and expects `PowerShell profile: on -> off`, which covers both words.
- **The problem report dialog opens empty:** `ProblemReportViewShould.OpenWithAnEmptyTitleAndNoProblem` opens the state inside the fact, not from the class's static `Opened`, so the fact can be credited with the empty title.
- **A new list's filter starts closed:** a `ListSelectionShould` fact makes an empty list inside the fact and checks that no filter is being typed, as `BeLoadedOnlyAfterTheFirstLoad` checks it is not loaded. The views' facts that a first key is a command start from each view's static `Empty`, so they cannot be credited.
- **The lookup slots:** checked by hand and with a scoped Stryker run; a fact or a rewrite only if the scoped run also lets the mutant survive.

No behaviour a person can see changes; `skip_specs: true`.

## Out of scope

- The 11 static mutants this run set aside for the weekly full run.
- Changing the views' static `Empty` states so their facts can be credited: that is a design change for a tooling limit.
- Multiple Claude accounts beyond naming a session's owner.

## Impact

- **Implement with:** Sonnet 5.5 at medium effort.
- **Code:** tests only, in `test\Source191.Cader.Core.Tests` (`WordingOfResetShould`, `ProblemReportViewShould`, `ListSelectionShould`, and `PullRequestCatalogueShould` if the scoped run asks for it). No `src` change, so no version raise; an Internal changelog line is not needed.
- **Docs:** the run and the outcome in the close-mutation-gaps ledger in `docs\verified-facts\mutation-testing.md`.
