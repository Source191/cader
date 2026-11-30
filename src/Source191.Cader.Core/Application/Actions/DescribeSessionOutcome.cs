using Source191.Cader.Application.Effects;
using Source191.Cader.Domain;

namespace Source191.Cader.Application.Actions;

/// <summary>The session's description was saved or removed; the text itself is never part of an outcome.</summary>
public closed record DescribeSessionOutcome(ListedName Name) : Outcome
{
    public sealed record Described(ListedName Name) : DescribeSessionOutcome(Name);

    public sealed record Removed(ListedName Name) : DescribeSessionOutcome(Name);
}