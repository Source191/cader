# Proposal

## Why

The mutation run after 0.27.0-preview.16 (run 49154685505) left `WorktreeSlug.Shortened`'s `slug.Length <= Longest` surviving as `slug.Length < Longest`, after #476 had closed the rest of its batch. No fact gives a slug of exactly 40 characters: `LimitTheSlugsLength` tries 33 after a cut and 59, so nothing checks that a slug at the limit is kept whole. Issue #444 stays open while it survives.

**Implement with:** Sonnet 5.5 at low effort: one `InlineData` in an existing Theory; no production code.

## What Changes

- **A slug at the limit is kept whole:** `LimitTheSlugsLength` gains a name whose slug is exactly 40 characters and holds hyphens, `refund-retry-policy-for-northwind-orders`. With the mutant, the slug goes on to `LastIndexOf('-', 40)`, which refuses a start index equal to the length, so the case fails.

No behaviour a person can see changes; `skip_specs: true`.

## Out of scope

- `PullRequestCatalogue`'s lookup slot, which #487 recorded as a runner result to watch.

## Impact

- **Implement with:** Sonnet 5.5 at low effort.
- **Code:** tests only, in `test\Source191.Cader.Core.Tests\Domain\WorktreeSlugShould.cs`. No `src` change, so no version raise and no changelog line.
- **Docs:** the run and the outcome in the close-mutation-gaps ledger in `docs\verified-facts\mutation-testing.md`.
