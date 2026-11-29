using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Application;

/// <summary>
/// The sessions of the Sessions tab's latest listing, held for the worktrees scan so it runs no listing of its own.
/// The Sessions tab lists through <see cref="ListAsync"/>, its first listing started as the console opens with
/// <see cref="StartFirst"/>, and a scan, once its git reads are done, reads
/// <see cref="SessionsAsync"/>, which waits until the first listing has returned, whether it succeeded or failed.
/// The sessions are an empty list until a listing succeeds and are kept through a later failure; never null.
/// </summary>
public sealed class LatestSessions(IClaudeCli claude)
{
    private readonly SharedSnapshot<IReadOnlyList<Session>> sessions = new([]);

    // Continuations run off the listing's thread, so a waiting scan never runs inline on the Sessions tab's load.
    private readonly TaskCompletionSource firstListing = new(TaskCreationOptions.RunContinuationsAsynchronously);

    // The listing started before the screen, until the Sessions tab's first load takes it.
    private Task<SessionListing>? startedFirst;

    /// <summary>Starts the first listing on a pool thread, as the console opens, for the next <see cref="ListAsync"/> to take.</summary>
    public void StartFirst(CancellationToken cancellationToken) =>
        Interlocked.Exchange(ref startedFirst, Task.Run(() => ListOnceAsync(cancellationToken), CancellationToken.None));

    /// <summary>
    /// The listing started first, once, for the first load; otherwise lists through the CLI. Either holds the listing's
    /// sessions, and a failure reaches the caller as the CLI's own exception.
    /// </summary>
    public Task<SessionListing> ListAsync(CancellationToken cancellationToken) =>
        Interlocked.Exchange(ref startedFirst, null) is Task<SessionListing> first ? first.WaitAsync(cancellationToken) : ListOnceAsync(cancellationToken);

    private async Task<SessionListing> ListOnceAsync(CancellationToken cancellationToken)
    {
        try
        {
            SessionListing listing = await claude.ListSessionsAsync(cancellationToken);
            sessions.Replace(listing.Sessions);

            return listing;
        }
        finally
        {
            // A failed listing also releases a scan waiting for the first, which then reads the sessions kept so far.
            firstListing.TrySetResult();
        }
    }

    /// <summary>The sessions of the latest listing that succeeded, once the first listing has returned.</summary>
    public async Task<IReadOnlyList<Session>> SessionsAsync(CancellationToken cancellationToken)
    {
        await firstListing.Task.WaitAsync(cancellationToken);

        return sessions.Value;
    }
}