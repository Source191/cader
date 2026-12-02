using Source191.Cader.Domain;

namespace Source191.Cader.Application.Launch;

/// <summary>The draft the wizard showed when Start was pressed, which the new launch's draft replaces, or none.</summary>
public closed record PriorDraft
{
    public sealed record None : PriorDraft;

    public sealed record Shown(DraftId Id) : PriorDraft;
}
