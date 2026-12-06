using Source191.Cader.Domain;

namespace Source191.Cader.Application.Views;

/// <summary>A refresh interval about to change, and which way, since each way has its own cost.</summary>
public closed record RefreshChange(RefreshedTab Tab, RefreshInterval From, RefreshInterval To)
{
    public sealed record Faster(RefreshedTab Tab, RefreshInterval From, RefreshInterval To) : RefreshChange(Tab, From, To);

    public sealed record Slower(RefreshedTab Tab, RefreshInterval From, RefreshInterval To) : RefreshChange(Tab, From, To);

    public sealed record TurnedOff(RefreshedTab Tab, RefreshInterval From, RefreshInterval To) : RefreshChange(Tab, From, To);

    public sealed record TurnedOn(RefreshedTab Tab, RefreshInterval From, RefreshInterval To) : RefreshChange(Tab, From, To);

    /// <summary>The intervals that differ between two settings, the Sessions tab's first; none when both are the same.</summary>
    public static IReadOnlyList<RefreshChange> Between(Settings before, Settings after) =>
    [
        .. For(RefreshedTab.Sessions, before.SessionsRefresh, after.SessionsRefresh),
        .. For(RefreshedTab.Worktrees, before.WorktreesRefresh, after.WorktreesRefresh),
    ];

    private static IReadOnlyList<RefreshChange> For(RefreshedTab tab, RefreshInterval from, RefreshInterval to) => (from, to) switch
    {
        _ when from == to => [],
        (_, { IsOff: true }) => [new TurnedOff(tab, from, to)],
        ({ IsOff: true }, _) => [new TurnedOn(tab, from, to)],
        // Stryker disable once Equality : Equivalent: two intervals of equal seconds are the same interval, answered by the first arm, so < and <= never differ here
        _ when to.Seconds < from.Seconds => [new Faster(tab, from, to)],
        _ => [new Slower(tab, from, to)],
    };
}