namespace Source191.Cader.Application;

/// <summary>What asking for the newest release came to; what was found is the update check's to say.</summary>
public closed record UpdateAnswer
{
    /// <summary>The source answered, now or so recently that it was not asked again.</summary>
    public sealed record Known(TimeSpan Ago) : UpdateAnswer;

    /// <summary>Nothing was learned: the request failed, took too long or answered something unreadable.</summary>
    public sealed record Unreachable : UpdateAnswer;
}