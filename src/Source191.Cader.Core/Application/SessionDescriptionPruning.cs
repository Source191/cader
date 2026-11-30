using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Application;

/// <summary>
/// Forgets a description whose session has not been listed for 30 days: not sooner, as a rename removes a job for a moment
/// and another account's sessions may not be listed. The start before must have missed it too, because a listing is only
/// noted while Cader runs. Nothing is forgotten or noted when nothing is listed, as after a failed listing.
/// </summary>
public sealed class SessionDescriptionPruning(ISessionDescriptions descriptions, TimeProvider clock, DiagnosticLog log)
{
    private static readonly TimeSpan KeptUnlisted = TimeSpan.FromDays(30);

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

        Dictionary<JobId, DescriptionListing> listings = [];
        foreach (DescriptionListing listing in await descriptions.ReadListingsAsync())
        {
            listings[listing.Job] = listing;
        }

        foreach (DescribedSession described in await descriptions.ReadDescriptionsAsync())
        {
            DescriptionListing saved = new(described.Job, described.LastListed, Missed: false);
            DescriptionListing latest = listings.TryGetValue(described.Job, out DescriptionListing? noted) && noted.LastListed >= saved.LastListed ? noted : saved;
            await (jobs.Contains(described.Job) ? NoteListedAsync(latest) : NoteMissedAsync(latest));
        }
    }

    /// <summary>At most once a day, so a start writes little.</summary>
    private Task NoteListedAsync(DescriptionListing latest)
    {
        DateTimeOffset now = clock.GetUtcNow();

        return latest.Missed || latest.LastListed.UtcDateTime.Date < now.UtcDateTime.Date
            ? descriptions.RecordListingAsync(new DescriptionListing(latest.Job, now, Missed: false))
            : Task.CompletedTask;
    }

    private Task NoteMissedAsync(DescriptionListing latest) => latest switch
    {
        { Missed: false } => descriptions.RecordListingAsync(latest with { Missed = true }),
        { LastListed: DateTimeOffset listed } when clock.GetUtcNow() - listed > KeptUnlisted => descriptions.ForgetDescriptionAsync(latest.Job),
        _ => Task.CompletedTask,
    };
}