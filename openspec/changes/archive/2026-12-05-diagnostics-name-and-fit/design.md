# Design

## Decisions

- **`CodeName.Unmangled`** trims every leading `<` before taking the text up to the next `>`, so `<<Method>b__0_0>d`, `<<Method>g__Local|0_0>d`, `<Method>d__5` and `<>c` give `Method`, `Method`, `Method` and nothing. An async local function is named by its enclosing method, as a synchronous one already was.
- **One snapshot:** `DiagnosticLine.Render(ProcessCount, DateTimeOffset)` renders a single count, and `ProblemReports.CountLines` renders from the snapshot it bands. The diagnostic file's own `Render(ProcessCounts, ...)` now uses it too.
- **Cutting:** a binary search for the longest start of the text, cut through `TextFit.CutEnd` (so never through a surrogate pair) with the note after it, whose address fits. Only a report whose kept lines alone are too long reaches it; the environment, which comes first, always survives.

## Risks

- A cut report loses the end of its crash line; the lines left are still the most useful, and the note says it was cut.
