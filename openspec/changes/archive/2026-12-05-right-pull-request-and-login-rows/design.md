# Design

## Decisions

- **Exit 1 is read only for a logged-out answer:** `claude-accounts.md` records that `auth status --json` exits 1 whenever `loggedIn` is false, printing the JSON either way; a `loggedIn: true` or text with exit 1 stays `NotRead`, so an unexpected answer never names an account.
- **`isCrossRepository`** joins the fields `gh pr list --json` is asked for (offered by gh 2.106.1, checked 5 December 2026 with `gh pr list --json`); a row that says true is left out, and a row without it is kept, as gh always answers a field it was asked for.
- **The short-listing arm comes first** in `PullRequestCatalogue.Find`, so a listing under 100 answers for every branch before the unsafe-name arm is reached.
- **Three minutes, not fifteen, for a failed branch lookup (owner's call):** the plan asked to confirm intent. The fifteen minutes is there because an old branch's pull request seldom changes; a failure says nothing about the pull request, so it takes the repository failure's three minutes. `BranchAnswer.Kept` decides by the listing's case.

## Risks

- One more lookup every three minutes per on-screen old branch while gh or az keeps failing.
