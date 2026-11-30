using Source191.Cader.Domain;

namespace Source191.Cader.Application;

/// <summary>
/// Which repositories' layouts have changed since a read began. A scan takes a <see cref="Stamp"/> before it reads
/// anything and keeps it with each layout it reads; a mark (a change a repository's watch heard, or every repository on an
/// overflow, F5 or the reload after an action) takes the number of the latest stamp, so a layout is stale when its
/// repository was marked at or after its stamp, and no two stamps are alike. Nothing is ever taken away, so two scans that overlap each see every mark
/// made since their own reads began, and a change heard during a scan stays for the next. Marks arrive on the watchers'
/// pool threads and scans run on others, so everything sits behind one lock.
/// </summary>
public sealed class StaleRepositories
{
    private readonly Lock gate = new();
    private readonly Dictionary<FolderPath, long> marked = [];
    private long latest;
    private long everyMarked;

    /// <summary>A stamp later than every mark made so far, and every stamp before it: a read begun now sees those marks.</summary>
    public long Stamp()
    {
        lock (gate)
        {
            return ++latest;
        }
    }

    /// <summary>The repository's layout changed; called from any thread.</summary>
    public void Mark(FolderPath repository)
    {
        lock (gate)
        {
            marked[repository] = latest;
        }
    }

    /// <summary>Every repository's layout may have changed.</summary>
    public void MarkEvery()
    {
        lock (gate)
        {
            everyMarked = latest;
        }
    }

    /// <summary>Whether the repository was marked after the stamp was taken, alone or with every repository.</summary>
    public bool MarkedSince(FolderPath repository, long stamp)
    {
        lock (gate)
        {
            return everyMarked >= stamp || (marked.TryGetValue(repository, out long at) && at >= stamp);
        }
    }
}