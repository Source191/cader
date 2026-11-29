using Source191.Cader.Application.Views;

namespace Source191.Cader.Application;

/// <summary>
/// How far a worktrees scan has got: the rows of the longest run of repositories, in name order, whose reads have all
/// returned (each with no session), how many repositories have been read in any order, and how many there are.
/// </summary>
public sealed record ScanProgress(IReadOnlyList<WorktreeRow> Rows, int Read, int ToRead);
