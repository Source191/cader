# Tasks

**Implement with:** Opus 5.5 at medium effort: a mechanical conversion with a snapshot proving the text unchanged, one rule and two architecture facts.

## 1. The facts

- [x] 1.1 `SourceConventionsShould`: a quoted literal holding a line break and words in a `Wording` file fails, and so does a multi-line raw literal under `src` not followed by `ReplaceLineEndings("\n")`. Verify: red against today's `Wording`. Done: red with 25 quoted texts; the raw-literal fact passed already (`OpenFileScript`, `StartProgramScript`).

## 2. The conversion

- [x] 2.1 Convert every multi-line literal in `Application\Wording*.cs` to one raw literal ending `.ReplaceLineEndings("\n")`, and the refresh cost fragments to list items. Verify: the facts pass, every wording test passes, and a temporary snapshot of the help texts and dialog questions is byte-identical before and after. Done: 25 literals converted and the two refresh fragments made list items; the nine joins, splits and separators stay. The snapshot (help texts and dialog questions, 8,836 bytes) matched byte for byte with no carriage return.
- [x] 2.2 The rule in `wording.md`, version and changelog. Verify: the context budget check and `openspec validate --strict` pass. Done: 0.25.2-preview.1, an Internal line under Unreleased.
