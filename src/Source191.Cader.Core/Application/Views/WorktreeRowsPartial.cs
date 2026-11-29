namespace Source191.Cader.Application.Views;

/// <summary>A scan still running: the rows read so far, in name order and marked with their sessions (none until the first listing has returned), and its count.</summary>
public sealed record WorktreeRowsPartial(IReadOnlyList<WorktreeRow> Rows, ScanCount Count) : ViewInput;
