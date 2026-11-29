using Source191.Cader.Domain;

namespace Source191.Cader.Application.Views;

/// <summary>What the update key does with what the update check knows.</summary>
public closed record UpdateDecision
{
    /// <summary>Show what changed from the running version up to the newest release, and offer the update.</summary>
    public sealed record Ask(ReleaseVersion Current, ReleaseVersion Newest, ReleaseChanges Changes) : UpdateDecision;

    /// <summary>Nothing to update to: show the message instead.</summary>
    public sealed record Refuse(StatusMessage Message) : UpdateDecision;
}
