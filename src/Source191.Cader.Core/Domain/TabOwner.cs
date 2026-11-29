namespace Source191.Cader.Domain;

/// <summary>Whose tab a registration is: a session's, a job's whose session is not listed yet, or the console's own.</summary>
public abstract record TabOwner
{
    public static readonly TabOwner Console = new ForConsole();

    public sealed record ForSession(SessionId Id) : TabOwner;

    /// <summary>
    /// A tab the wizard opened as soon as Claude Code answered with the new job's id, before any listing named its session;
    /// handed to the session (<see cref="ForSession"/>) once a listing names it and the tab has claimed its registration.
    /// </summary>
    public sealed record ForJob(JobId Id) : TabOwner;

    /// <summary>The tab the console itself runs in, so its colour is not handed to a session tab.</summary>
    public sealed record ForConsole : TabOwner;
}
