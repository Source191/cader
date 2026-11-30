# Design

## Context

`New-Header.ps1` draws one group (the mark, then the lines of `Get-Lines`) scaled to fit a box per layout, so a line fewer changes the group's height and, where the line was the widest, its width.

## Goals / Non-Goals

**Goals:** images that stay true however Cader is installed. **Non-Goals:** a new layout.

## Decisions

- **No install line rather than another command:** `irm https://github.com/Source191/cader/releases/latest/download/install.ps1 | iex` is 81 characters against 30, so at the banner's shown width it would be about 7 px high, and an image cannot be copied from.
- **The `> ` prompt drawing goes with it,** as no line starts with it any more. The boxes stay; the group is still fitted and centred in each.
- **The boxes are changed only if looking shows a need:** the Buy Me a Coffee cover keeps its words in the middle half and above the bottom strip its cards overlap.

## Risks / Trade-offs

- [The group grows to fill its box] -> each image is looked at at its shown size before it is committed.
