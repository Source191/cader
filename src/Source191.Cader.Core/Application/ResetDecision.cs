using Source191.Cader.Application.Views;
using Source191.Cader.Domain;

namespace Source191.Cader.Application;

/// <summary>Whether a reset has anything to change.</summary>
public closed record ResetDecision
{
    /// <summary>Asked before anything is saved: the settings that change, as they are and as they would be.</summary>
    public sealed record Ask(ResetTarget Target, IReadOnlyList<ResetTarget> Changed, Settings Before, Settings After) : ResetDecision;

    public sealed record AlreadyDefault(ResetTarget Target) : ResetDecision;
}