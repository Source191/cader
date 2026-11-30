namespace Source191.Cader.Domain;

/// <summary>A session's description, or none, as most have.</summary>
public closed record OptionalDescription
{
    public sealed record None : OptionalDescription;

    public sealed record Given(SessionDescription Description) : OptionalDescription;
}