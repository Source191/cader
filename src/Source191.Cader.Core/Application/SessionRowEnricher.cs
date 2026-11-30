using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using System.Collections.Concurrent;

namespace Source191.Cader.Application;

/// <summary>
/// Turns listed sessions into table rows by asking git about each working directory, up to eight at once (cached,
/// because that is two processes per directory), and checking for live tabs. A directory that no longer exists is never asked of git.
/// </summary>
public sealed class SessionRowEnricher(IGit git, IFolders folders, ITabRegistry tabs, ISessionDescriptions descriptions, IProcessRegistry processes, TimeProvider clock, ITranscripts transcripts, PullRequestCatalogue pullRequests, AccountCatalogue accounts)
{
    // As many folders located at once as the worktrees scan runs git reads.
    private const int LocateSlots = 8;

    // Refreshes can overlap (the timer and the refresh after an action), so the cache must take concurrent writes.
    private readonly ConcurrentDictionary<FolderPath, (DateTimeOffset CachedAt, Located Located)> locations = new();

    public async Task<IReadOnlyList<SessionRow>> EnrichAsync(IReadOnlyList<Session> sessions, CancellationToken cancellationToken)
    {
        IReadOnlyDictionary<SessionId, TabColour> liveTabs = await LiveTabsAsync(sessions);
        IReadOnlyList<ProcessFacts> processTable = processes.Snapshot();
        IReadOnlyDictionary<FolderPath, Located> locatedFolders = await LocateEachAsync(sessions, cancellationToken);

        IReadOnlyDictionary<JobId, SessionDescription> described = await DescriptionsAsync();

        List<SessionRow> rows = [];
        List<(FolderPath Checkout, BranchName Branch)> branches = [];
        foreach (Session session in sessions)
        {
            Located located = locatedFolders[session.WorkingDirectory];
            LiveTab tab = liveTabs.TryGetValue(session.SessionId, out TabColour? colour) ? new LiveTab.Open(colour) : new LiveTab.None();
            SessionRow row = new(session, located.Location, located.Head, tab, transcripts.HasMessages(session.SessionId))
            {
                Memory = MemoryOf(session, processTable),
                Account = accounts.Find(transcripts.OwnerOf(session.SessionId)),
                Description = JobId.TryParse(session.SessionId, out JobId? job) && described.TryGetValue(job, out SessionDescription? description) ? new OptionalDescription.Given(description) : new OptionalDescription.None(),
            };
            rows.Add(located.Location is SessionLocation.InRepository inRepository ? row with { PullRequest = pullRequests.Find(inRepository.Checkout, located.Head) } : row);
            if (located is { Location: SessionLocation.InRepository { Checkout: FolderPath checkout }, Head: Head.OnBranch on })
            {
                branches.Add((checkout, on.Branch));
            }
        }

        // Never awaited: the rows show what the catalogue already holds, and a later refresh picks up what lands.
        _ = pullRequests.RefreshStaleAsync(branches);
        _ = accounts.RefreshStaleAsync(rows.Any(row => row.Account is RowAccount.Unseen));

        return rows;
    }

    /// <summary>How many runs there are and their trees' memory together, measured as a session's memory is; a run whose process has gone adds nothing.</summary>
    public AutomatedRuns Measure(IReadOnlyList<AutomatedRun> runs)
    {
        IReadOnlyList<ProcessFacts> processTable = processes.Snapshot();
        MemorySize memory = runs
            .Select(run => ProcessTree.Under(run.ProcessId, processTable, processes.UsageOf) is ProcessTreeLookup.Found found ? found.Tree.Total : MemorySize.Zero)
            .Aggregate(MemorySize.Zero, (sum, size) => sum + size);

        return new AutomatedRuns(runs.Count, memory);
    }

    /// <summary>The private working set of the session's process tree; nothing for a session without a process or whose process has gone.</summary>
    private SessionMemory MemoryOf(Session session, IReadOnlyList<ProcessFacts> processTable)
    {
        return session switch
        {
            Session.Background { Process: JobProcess.Running running } => MemoryUnder(running.Id, processTable),
            Session.Background => new SessionMemory.NothingToMeasure(),
            Session.Interactive interactive => MemoryUnder(interactive.ProcessId, processTable),
        };
    }

    private SessionMemory MemoryUnder(int root, IReadOnlyList<ProcessFacts> processTable) =>
        ProcessTree.Under(root, processTable, processes.UsageOf) is ProcessTreeLookup.Found found ? new SessionMemory.Measured(found.Tree.Total) : new SessionMemory.NothingToMeasure();

    /// <summary>Every kept description, read once a refresh.</summary>
    private async Task<IReadOnlyDictionary<JobId, SessionDescription>> DescriptionsAsync()
    {
        Dictionary<JobId, SessionDescription> byJob = [];
        foreach (DescribedSession session in await descriptions.ReadDescriptionsAsync())
        {
            byJob[session.Job] = session.Description;
        }

        return byJob;
    }

    /// <summary>
    /// Each listed session with a live session tab and that tab's colour, a tab still owned by the session's job included;
    /// on the way, stale registrations are removed and claimed job-owned ones are handed to their listed sessions.
    /// </summary>
    private async Task<IReadOnlyDictionary<SessionId, TabColour>> LiveTabsAsync(IReadOnlyList<Session> sessions)
    {
        IReadOnlyList<TabRegistration> all = await tabs.ReadTabsAsync();
        IReadOnlyList<TabRegistration> current = new TabRegistrations(all).Live(clock.GetUtcNow(), processes);
        foreach (TabRegistration stale in all.Except(current))
        {
            await tabs.RemoveTabAsync(stale.Id);
        }

        TabRegistrations live = new(current);

        foreach (TabRegistration handed in live.HandedOver(sessions))
        {
            await tabs.WriteTabAsync(handed);
        }

        Dictionary<SessionId, TabColour> colours = [];
        foreach (Session session in sessions)
        {
            if (live.For(session) is [TabRegistration first, ..])
            {
                colours.TryAdd(session.SessionId, first.Colour);
            }
        }

        return colours;
    }

    /// <summary>Each distinct session folder located through a pool of eight, so two sessions in one folder share one read and no folder waits on another but for a slot.</summary>
    private async Task<IReadOnlyDictionary<FolderPath, Located>> LocateEachAsync(IReadOnlyList<Session> sessions, CancellationToken cancellationToken)
    {
        IReadOnlyList<FolderPath> directories = [.. sessions.Select(session => session.WorkingDirectory).Distinct()];
        using ReadSlots slots = new(LocateSlots);
        Located[] located = await Task.WhenAll(directories.Select(directory => slots.InSlotAsync(() => LocateAsync(directory, cancellationToken), cancellationToken)));

        return directories.Zip(located).ToDictionary(pair => pair.First, pair => pair.Second);
    }

    private async Task<Located> LocateAsync(FolderPath directory, CancellationToken cancellationToken)
    {
        // Asked on every refresh and never cached, so a folder deleted inside the window, or created again, is seen at once.
        if (!folders.DirectoryExists(directory.Value))
        {
            return new Located(new SessionLocation.FolderGone(directory.Name), new Head.Unknown());
        }

        DateTimeOffset now = clock.GetUtcNow();
        bool held = locations.TryGetValue(directory, out (DateTimeOffset CachedAt, Located Located) cached);
        if (held && now - cached.CachedAt < RefreshTimes.SessionFolder)
        {
            return cached.Located;
        }

        GitLocationRead read = await git.LocateAsync(directory.Value, cancellationToken);
        if (read is GitLocationRead.Failed)
        {
            // Not stored, so the next refresh asks again; the last answer git gave, past its window or not, stands in meanwhile.
            return held ? cached.Located : Outside(directory);
        }

        Located located = await ReadAsync(directory, read, cancellationToken);
        locations[directory] = (now, located);

        return located;
    }

    private static Located Outside(FolderPath directory) => new(new SessionLocation.Outside(directory.Name), new Head.Unknown());

    private async Task<Located> ReadAsync(FolderPath directory, GitLocationRead read, CancellationToken cancellationToken)
    {
        if (read is not GitLocationRead.Located { Location: GitLocation located })
        {
            return Outside(directory);
        }

        string? branch = await git.CurrentBranchAsync(directory.Value, cancellationToken);
        Head head = BranchName.TryParse(branch, out BranchName? current) ? new Head.OnBranch(current) : new Head.Unknown();
        SessionLocation location = FolderPath.TryParse(located.MainCheckout, out FolderPath? checkout) || FolderPath.TryParse(located.Root, out checkout)
            ? new SessionLocation.InRepository(checkout.Name, checkout)
            : new SessionLocation.Outside(located.Root);

        return new Located(location, head);
    }

    /// <summary>The checkout is the main checkout (or the root when git names none), where the pull request lookup runs; a root git names that the console cannot read as a folder is Outside under its text. Head is Unknown outside a repository and where git names no branch, since the port cannot tell a detached head from a failure.</summary>
    private sealed record Located(SessionLocation Location, Head Head);
}