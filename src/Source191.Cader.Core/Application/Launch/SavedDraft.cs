using Source191.Cader.Domain;

namespace Source191.Cader.Application.Launch;

/// <summary>Whether a launch was saved as a draft before it began: under its id, or not, when the state folder refused it.</summary>
public closed record SavedDraft
{
    public sealed record Saved(DraftId Id) : SavedDraft;

    public sealed record NotSaved : SavedDraft;
}
