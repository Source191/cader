using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Application;

/// <summary>
/// Forgets a description whose session has not been listed for 30 days: not sooner, as a rename removes a job for a moment
/// and another account's sessions may not be listed. Nothing is forgotten when nothing is listed, as after a failed listing.
/// </summary>
public sealed class SessionDescriptionPruning(ISessionDescriptions descriptions, TimeProvider clock, DiagnosticLog log)
{
    private static readonly TimeSpan Kept = TimeSpan.FromDays(30);

    /// <summary>Runs once the first listing has returned, and never throws: a failure is only logged, and answered with false.</summary>
    public Task<bool> AfterTheFirstListingAsync(LatestSessions sessions, CancellationToken cancellationToken) => Attempt.RunAsync(
        log,
        FailureSite.BackgroundTask,
        CodeName.For(typeof(SessionDescriptionPruning)),
        async () =>
        {
            await PruneAsync(await sessions.SessionsAsync(cancellationToken));

            return true;
        },
        _ => false);

    public async Task PruneAsync(IReadOnlyList<Session> listed)
    {
        if (listed.Count == 0)
        {
            return;
        }

        HashSet<JobId> jobs = [];
        foreach (Session session in listed)
        {
            if (JobId.TryParse(session.SessionId, out JobId? job))
            {
                jobs.Add(job);
            }
        }

        DateTimeOffset now = clock.GetUtcNow();
        foreach (DescribedSession described in await descriptions.ReadDescriptionsAsync())
        {
            if (!jobs.Contains(described.Job) && now - described.LastListed > Kept)
            {
                await descriptions.ForgetDescriptionAsync(described.Job);
            }
        }
    }
}