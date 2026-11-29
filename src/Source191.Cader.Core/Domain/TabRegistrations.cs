using System.Diagnostics;

namespace Source191.Cader.Domain;

public sealed class TabRegistrations(IReadOnlyList<TabRegistration> items)
{
    /// <summary>
    /// The registrations a session owns, in the order they are held: those owned by its session id and, for a background
    /// session, those owned by its job id while no listing has handed them to the session yet.
    /// </summary>
    public IReadOnlyList<TabRegistration> For(Session session) => [.. items.Where(registration => IsOwnedBy(registration.Owner, session))];

    /// <summary>
    /// Each claimed job-owned registration whose job a listed background session has, rewritten as owned by that session
    /// with the same id, colour and claim, for the caller to write. A pending one is left with its job: the tab's
    /// claim-tab writes the claimed registration back over the pending one it read, which would undo a hand-over written
    /// between the two, or lose the claim.
    /// </summary>
    public IReadOnlyList<TabRegistration> HandedOver(IReadOnlyList<Session> listed)
    {
        List<TabRegistration> handed = [];
        foreach (TabRegistration registration in items)
        {
            if (registration is { Owner: TabOwner.ForJob job, Claim: TabClaim.Claimed }
                && listed.OfType<Session.Background>().FirstOrDefault(session => session.JobId == job.Id) is Session.Background owner)
            {
                handed.Add(registration with { Owner = new TabOwner.ForSession(owner.SessionId) });
            }
        }

        return handed;
    }

    public IReadOnlyList<TabRegistration> Live(DateTimeOffset now, IProcessRegistry processes) => [.. items.Where(registration => registration.IsLive(now, processes))];

    private static bool IsOwnedBy(TabOwner owner, Session session) => owner switch
    {
        TabOwner.ForSession forSession => forSession.Id == session.SessionId,
        TabOwner.ForJob forJob => session is Session.Background background && background.JobId == forJob.Id,
        TabOwner.ForConsole => false,
        _ => throw new UnreachableException(),
    };
}
