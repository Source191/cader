using Source191.Cader.Domain;

namespace Source191.Cader.Application.Launch;

/// <summary>Why a launch request is refused, as a fact; <see cref="Wording"/> says it, in the wizard and from cader here.</summary>
public abstract record LaunchProblem
{
    public sealed record InvalidName(NameProblem Problem) : LaunchProblem;

    public sealed record InvalidDescription(SessionDescriptionProblem Problem) : LaunchProblem;

    public sealed record WorktreeNeedsLetters : LaunchProblem;
}