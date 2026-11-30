namespace Source191.Cader.Domain;

/// <summary>A typed description checked against the rules: the description, or the reason it is refused.</summary>
public closed record SessionDescriptionValidation
{
    public sealed record Valid(SessionDescription Description) : SessionDescriptionValidation;

    public sealed record Refused(SessionDescriptionProblem Problem) : SessionDescriptionValidation;
}