---
paths:
  - "**/Wording*.cs"
  - "**/*Wording*Should.cs"
  - "**/StatusMessage*.cs"
  - "**/StatusTone*.cs"
  - "**/KeyHelp*.cs"
  - "**/ColumnHelp*.cs"
  - "**/DialogName*.cs"
  - "src/**/CommandLine*.cs"
  - "test/**/CommandLine*.cs"
  - "src/Source191.Cader.Tui/*Controls*.cs"
---

# Wording

Where user-facing text lives.

## Text

- **All user-facing text** lives in `Application\Wording` and its partial files, each with its `Wording*Should` tests. Two exceptions: the command line's descriptions sit beside their symbols in `Application\CommandLine` (except the root's support line, `Wording.SupportLine`), and System.CommandLine's own help, parse errors and suggestions (American English, not replaceable).
- **Words at the last moment:** reducers return `StatusMessage` values, handlers return outcome records, and the screen asks `Wording` for the words. Reflection facts fail when a status message or outcome case has no words.
- **What is `Wording`'s:** the waiting words, failure prefixes, dialog titles and buttons, the STATE words (`Wording.StateWord`) and anything that varies with state. Static captions and hints beside a control may stay in the Tui binder that lays them out, as may glyphs and the placeholder a label needs.
- **`SentenceLiteralsShould`** fails for a string in `Application` outside `Wording*.cs`, `CommandLine.cs`, `Diagnostics\` and a `throw` that ends in `.`, `?` or `!`. `SourceConventionsShould.SpellBritish` checks the string literals of `Wording` and `CommandLine`.
- **Multi-line text** is one raw literal (`$"""`, or `$$"""` when it holds braces) ending `.ReplaceLineEndings("\n")`: a raw literal takes the file's line breaks, CRLF in a Windows checkout and LF on Linux, and the call also turns any line break in an interpolated value into `\n`. `string.Join('\n', ...)` stays for lines chosen by conditions or built from a list. `SourceConventionsShould` fails for a quoted `Wording` text holding `\n` and for an unnormalised multi-line raw literal under `src`.
- **User text never comes from an exception message:** text a person typed is checked by a `Validate` that returns the reason as a value (`NameProblem`, `LaunchProblem`) and `Wording` says it; text from outside the program goes through a `TryParse` that answers false; an exception's message is shown only to report what failed.
- **`catch (ArgumentException`** appears only in `ClaudeSettings`, which rethrows a repeated JSON key as a `JsonException` (`SourceConventionsShould.CatchArgumentExceptionOnlyWhereNamed`).
