# Design

## Context

`Get-CaderRelease -Prerelease` in `install.ps1` asks `releases?per_page=30`, drops drafts and returns the first entry left. GitHub's list releases endpoint documents no order. Its order is roughly by date, but on 13 December 2026, after two stacks of pull requests merged within an hour, it listed preview.9 down to .3 above preview.15 down to .10. The whole list of 208 releases then ran newest-first by date only from 0.27.0-preview.2 down.

`GitHubReleaseVersions` (preview channel) asks the same `releases?per_page=30` and hands every tag that is not a draft to `UpdateCheckRule.Newest`, which takes the highest by `ReleaseVersion`'s semantic version precedence, so it is wrong only if the newest falls outside the 30 entries it reads.

The script must run under Windows PowerShell 5.1 (`irm | iex`), which has no `[semver]` type; `[version]` handles only the `major.minor.patch` part.

## Goals / Non-Goals

**Goals:**
- `-Prerelease` installs the highest version GitHub lists, whatever its order.
- Script and in-app check read the same 100 entries and agree on the answer.

**Non-Goals:**
- Paging through every release: three requests on every install and every check for a list whose newest entries are near the top.
- Sharing one comparison between C# and PowerShell: the script runs before Cader exists.

## Decisions

- **Compare in the script, Semantic Versioning 2.0 precedence:** a small `Compare-CaderReleaseVersion -Left -Right` answering -1, 0 or 1. The tag loses a leading `v` and any `+build` part. `major.minor.patch` compares as `[version]`; then a version without a prerelease part is higher than one with. Prerelease identifiers split on `.` compare in turn: two numbers by value, a number lower than text, text by ordinal comparison, and a shorter list lower when all before are equal. This is the rule `ReleaseVersion` follows, so script and app agree. A tag that does not match `^v?\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?(\+[0-9A-Za-z.-]+)?$` is skipped, as `ReleaseVersion.TryParse` skips it.
- **Highest by a single pass:** `Get-CaderRelease -Prerelease` walks the non-draft releases keeping the highest, rather than `Sort-Object`, which takes no comparer in 5.1. With none readable it throws the same "GitHub lists no release" error as today.
- **100 entries, GitHub's largest page:** both callers ask `releases?per_page=100`. The list runs by date apart from short reorderings like the one above, so the newest is always well inside the first 100; 30 is not, after a busy run of previews.
- **Tests from the real list:** the Pester case feeds the 13 December order (preview.9 first, preview.15 eighth, a draft and a stable 0.26.0 among them) and expects preview.15; others cover a stable release above its previews, a tag that is not a version, and numeric against text identifiers. `UpdateCheckRuleShould` gains the same out-of-order previews.

## Risks / Trade-offs

- [GitHub orders the list so badly that the newest falls past 100] → Not seen; it would need over 70 releases reordered at once. The in-app check then offers nothing newer, which is harmless.
- [A tag with a prerelease identifier the two comparisons treat differently] → Both follow the same Semantic Versioning rule; tags are always `X.Y.Z` or `X.Y.Z-preview.N`.
- [The fix reaches the preview channel only once installed] → An install already on the wrong preview runs its own old `install.ps1` on `U`; the owner installs the fixed preview once with the one-liner from that release's assets.
