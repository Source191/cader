namespace Source191.Cader.Application.Views;

public sealed record ConfigViewState(
    ListSelection<ConfigRow> List,
    LoadBanner Banner,
    StatusMessage Message)
    : IListViewState<ConfigRow>
{
    private static readonly ListPolicy<ConfigRow> Policy = new(
        KeyOf: row => row.Key,
        FilterFields: FilterFieldsOf,
        Order: rows => rows,
        KeyComparison: StringComparison.Ordinal,
        Selectable: row => row is not ConfigRow.Heading);

    public static readonly ConfigViewState Empty = new(Policy.EmptyList(), new LoadBanner.None(), StatusMessage.None);

    public ConfigRow? Selected => List.Selected;

    public TableTitle Title => List.Title("row", Wording.ConfigSetting);

    public IReadOnlyList<TableLine<ConfigRow>> Lines => TableLines.Ungrouped(List.Visible());

    /// <summary>A row's setting and its path when it has one, and an account's email and organisation; a heading has none, so any filter hides it.</summary>
    private static IReadOnlyList<string> FilterFieldsOf(ConfigRow row)
    {
        return row switch
        {
            ConfigRow.Heading => [],
            ConfigRow.Account account => [Wording.ConfigSetting(row), account.Known.Account.Email, account.Known.Account.OrganisationName],
            _ => [Wording.ConfigSetting(row), ConfigView.TryPathOf(row, out string? path) ? path : string.Empty],
        };
    }

}