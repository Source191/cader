# Proposal

## Why

`Wording` writes multi-line text with `\n` escapes or `string.Join('\n', ...)` of separate literals, so a dialog's message cannot be read as it will show, and a reviewer has to assemble it in their head (the untrusted-start dialog in #446 was six joined literals). A raw string literal shows the text as it reads. It needs one guard: a raw literal takes its line breaks from the source file, which this repository checks out with CRLF on Windows and LF on Linux, so the text must be normalised to `\n`.

**Implement with:** Opus 5.5 at medium effort: a mechanical conversion with a snapshot proving the text unchanged, one rule and two architecture facts.

## What Changes

- **A wording rule:** text of two or more lines is one raw string literal ending `.ReplaceLineEndings("\n")`; `string.Join('\n', ...)` stays for lines chosen by conditions or built from a list.
- **Every multi-line literal in `Wording` converted:** dialog questions and prompts, the two refresh rows' descriptions, the column and pane notes in the help, the help's Claude Code line and the untrusted-start message; the refresh cost lines become list items instead of fragments starting with `\n`.
- **Two facts hold it:** `SourceConventionsShould` fails for a quoted literal in a `Wording` file that holds a line break and words, and for a multi-line raw literal under `src` that is not normalised with `ReplaceLineEndings("\n")`.

## Capabilities

### New Capabilities

None.

### Modified Capabilities

None: no text a person sees changes.

## Out of scope

- Scripts (`TabScripts`, `OpenFileScript`, `StartProgramScript`) and tests, which keep their own forms.
- Joins of lists and conditional lines, which stay `string.Join`.

## Impact

- **Implement with:** Opus 5.5 at medium effort.
- `Wording*.cs` under `Application`, `.claude\rules\wording.md`, `SourceConventionsShould`; no behaviour change, so a patch release.
