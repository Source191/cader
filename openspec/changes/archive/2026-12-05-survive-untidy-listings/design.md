# Design

## Decisions

- **Order rows, not sessions.** `Sessions` orders any items by their session's attention (`Sessions.ByAttention(items, sessionOf)`), so the Sessions tab orders its rows directly and never maps a session back to its row by id.
- **The bell stays quiet unless every earlier row with the id was not waiting;** two rows under one id, one waiting all along, would otherwise ring on every refresh. The last-prompted time is set when any earlier row with the id was waiting: at worst a time is refreshed, never a bell rung.
- **Visited ids, not path ids, stop the tree:** a process already in the tree is not added again, so a loop through any number of members ends and nothing is counted twice.
- **Each `claude agents` row is read as a `JsonElement`** and turned into a row on its own, with a `JsonException` skipping it; the listing as a whole still fails for text that is not a JSON array, as before.
- **A pull request row's wrong type is the same as its missing property:** `PullRequestListingJson.Skipping` also catches the `InvalidOperationException` and `FormatException` a wrongly typed property throws.
- **An unreadable root is left out, not shown with a warning,** because the wizard has no place for one and the root is still on the Config tab.

## Risks

None beyond the rows' own.
