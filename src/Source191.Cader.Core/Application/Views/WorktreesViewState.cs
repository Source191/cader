namespace Source191.Cader.Application.Views;

public sealed record WorktreesViewState(
    ListSelection<WorktreeRow> List,
    LoadBanner Banner,
    StatusMessage Message)
    : IListViewState<WorktreeRow>
{
    private static readonly ListPolicy<WorktreeRow> Policy = new(
        KeyOf: row => row.Key,
        FilterFields: row => [row.RepositoryName, row.FolderName, .. FilterText.Of(row.Head), Wording.HealthWord(row.Health.Kind)],
        Order: rows => rows.OrderBy(row => row.RepositoryName, StringComparer.OrdinalIgnoreCase).ThenBy(row => row.Repository.Key, StringComparer.Ordinal).ThenBy(row => row.Placement).ThenBy(row => row.FolderName, StringComparer.OrdinalIgnoreCase).ThenBy(row => row.Key, StringComparer.Ordinal),
        KeyComparison: StringComparison.Ordinal,
        Selectable: _ => true);

    /// <summary>Nothing scanned yet: the first scan has not arrived, so the screen shows that it is scanning rather than an empty table.</summary>
    public static readonly WorktreesViewState Empty = new(Policy.EmptyList(), new LoadBanner.None(), StatusMessage.None);

    /// <summary>The count of the scan still running, which the waiting words and the title show; <see cref="ScanCount.None"/> once it returns or fails.</summary>
    public ScanCount Scanning { get; init; } = ScanCount.None;

    public IReadOnlyList<WorktreeRow> VisibleRows => List.Visible();

    public WorktreeRow? Selected => List.Selected;

    public IReadOnlyList<TableLine<WorktreeRow>> Lines => TableLines.Grouped(List.Visible(), row => row.Repository.Key);

    public TableTitle Title => List.Title("worktree", row => row.Name) with { Apart = new TitleCount(List.Rows.Count(row => row.Placement is Placement.NoFolder), "branch", "branches"), Scanning = Scanning };
}