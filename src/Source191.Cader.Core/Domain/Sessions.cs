namespace Source191.Cader.Domain;

public sealed class Sessions(IReadOnlyList<Session> items)
{
    public IReadOnlyList<Session> OrderedByAttention() => [.. ByAttention(items, session => session)];

    /// <summary>Any items in their sessions' attention order, so a row is ordered by its own session even when two share an id.</summary>
    public static IEnumerable<T> ByAttention<T>(IEnumerable<T> items, Func<T, Session> sessionOf)
    {
        return items
            .OrderBy(item => AttentionRank(sessionOf(item).State.Kind))
            .ThenByDescending(item => sessionOf(item).StartedAt);
    }

    private static int AttentionRank(DisplayStateKind kind)
    {
        return kind switch
        {
            DisplayStateKind.NeedsInput => 0,
            DisplayStateKind.Working => 1,
            DisplayStateKind.Idle => 2,
            DisplayStateKind.Completed => 3,
            DisplayStateKind.Failed => 4,
            DisplayStateKind.Stopped => 5,
            DisplayStateKind.Unknown => 6,
        };
    }
}