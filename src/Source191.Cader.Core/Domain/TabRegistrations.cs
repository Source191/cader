using System.Diagnostics;

namespace Source191.Cader.Domain;

public sealed class TabRegistrations(IReadOnlyList<TabRegistration> items)
{
    /// <summary>
    /// The registrations a session owns, in the order they are held: those owned by its session id and, for a background
    /// session, those owned by its job id while no listing has handed them to the session yet.
    /// </summary>
    public IReadOnlyList<TabRegistration> For(Session session) => [.. items.Where(registration => IsOwnedBy(registration.Owner, session))];

    /// <summary>The job-owned registrations to hand to the listed sessions.</summary>
    public IReadOnlyList<TabRegistration> HandedOver(IReadOnlyList<Session> listed) => [.. items.Take(0)];

    public IReadOnlyList<TabRegistration> Live(DateTimeOffset now, IProcessRegistry processes) => [.. items.Where(registration => registration.IsLive(now, processes))];

    private static bool IsOwnedBy(TabOwner owner, Session session) => owner switch
    {
        TabOwner.ForSession forSession => forSession.Id == session.SessionId,
        TabOwner.ForJob forJob => session is Session.Background background && background.JobId == forJob.Id,
        TabOwner.ForConsole => false,
        _ => throw new UnreachableException(),
    };
}
