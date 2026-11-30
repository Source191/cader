# Design

## Context

`WhatsNewDialog` shows the lines in a read-only `TextView` with no wrap, sized to the longest line. Its own buttons take the focus, so its keys reach the text only after Tab.

## Goals / Non-Goals

**Goals:** every word readable at 120 by 36 and on a wide screen, with no key to find first.

**Non-Goals:** colour or styling per heading.

## Decisions

- **Wrapped in Core, not by `TextView.WordWrap`,** which starts each later line at the left edge, so a list of long entries reads as one block. `HangingWrap` is pure and tested; the text is wrapped before it is given to the box.
- **`NotesFit` works out the width, height and lines together,** because the height depends on the wrapped count. It keeps seven columns for what is around the text, the scroll bar's and a space before it among them, so wrapping never changes when the bar appears.
- **Later keeps the focus and the dialogue's `KeyDown` scrolls.** Focusing the text, as the help does, would leave Enter to the text box and change what the release-notes spec says Enter does. The box cannot take focus, so a click does not move the keys to it; with it unfocusable Terminal.Gui starts the focus on the first button, Update now, whichever is the default (seen in the headless terminal: Enter chose Update now), so `Bind` sets it and `WhatsNewDialogShould` holds it.
- **`UTF-16` lengths are columns,** as the dialogue already assumed; the changelog is English with single-width glyphs.

## Risks / Trade-offs

- [A wide character would take two columns and be cut] → none is used in the changelog; the release page shows the text.
- [Terminal.Gui draws or sizes the scroll bar otherwise than read] → seen in the headless terminal at 120 by 36, 190 by 48 and 60 by 24.
