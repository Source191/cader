namespace Source191.Cader.Domain;

/// <summary>What removing a tidy-up line would cost: nothing, something minor the line names, or work that blocks it.</summary>
public closed record TidyVerdict
{
    /// <summary>Nothing on the line can be lost, so it starts ticked.</summary>
    public sealed record Ready : TidyVerdict;

    /// <summary>Removing it also loses what the line names; it can be ticked, but starts unticked.</summary>
    public sealed record Minor(IReadOnlyList<MinorLoss> Losses) : TidyVerdict;

    /// <summary>It cannot be ticked: work would be lost, or it can never be removed.</summary>
    public sealed record Blocked(TidyBlock Block) : TidyVerdict;
}