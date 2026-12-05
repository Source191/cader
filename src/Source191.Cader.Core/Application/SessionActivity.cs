using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using System.Collections.Concurrent;

namespace Source191.Cader.Application;

/// <summary>
/// When each background session was last prompted, as far as this console saw: the last time it moved from needs input
/// or idle to working between two refreshes. Kept in memory for the run; nothing is written anywhere. Observed on the UI
/// thread and read by the detail loader off it.
/// </summary>
public sealed class SessionActivity(TimeProvider clock)
{
    private readonly ConcurrentDictionary<SessionId, DateTimeOffset> prompted = new();

    public void Observe(IReadOnlyList<SessionRow> previous, IReadOnlyList<SessionRow> current)
    {
        ILookup<SessionId, DisplayStateKind> before = previous.ToLookup(row => row.Session.SessionId, row => row.Session.State.Kind);
        DateTimeOffset now = clock.GetUtcNow();
        foreach (SessionRow row in current.Where(row => row.Session is Session.Background { State.Kind: DisplayStateKind.Working } && WasWaiting(before, row.Session.SessionId)))
        {
            prompted[row.Session.SessionId] = now;
        }
    }

    public LastPrompt LastPromptedAt(SessionId session) => prompted.TryGetValue(session, out DateTimeOffset at) ? new LastPrompt.Seen(at) : new LastPrompt.NotSeen();

    /// <summary>Any earlier row with the id waiting will do: two rows can share one (a job adopted while its terminal session still runs).</summary>
    private static bool WasWaiting(ILookup<SessionId, DisplayStateKind> before, SessionId session) =>
        before[session].Any(was => was is DisplayStateKind.NeedsInput or DisplayStateKind.Idle);
}