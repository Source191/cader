namespace Source191.Cader.Application.Views;

public closed record TidyUpEffect
{
    /// <summary>Nothing: the dialog pushes the new state back to its list.</summary>
    public sealed record None : TidyUpEffect;

    /// <summary>The ticked items, in the order the dialog shows them.</summary>
    public sealed record Remove(IReadOnlyList<TidyLine.Item> Lines) : TidyUpEffect;

    public sealed record NothingTicked : TidyUpEffect;

    public sealed record Close : TidyUpEffect;
}