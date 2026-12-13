using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using System.Collections.Concurrent;

namespace Source191.Cader.Application;

/// <summary>
/// Each branch's pull requests, looked up per main checkout with one listing of the repository's latest 100 pull
/// requests and never waited for by a row: Find answers from what has already landed (Looking before the first answer),
/// and RefreshStaleAsync starts a lookup for each repository with a branch on screen whose answer is older than the
/// window and has none running, keeping the old answer until the new one lands. A listed answer is kept for a minute; an
/// unavailable one for three, so a signed-out CLI is not asked every minute. A listing that holds exactly 100 may have
/// left out an older branch's pull request, so an on-screen branch missing from it is looked up on its own, and that
/// answer kept for fifteen minutes (three when it failed); a shorter listing holds every pull request the repository has. The origin remote is
/// read again with each repository lookup, and each on-screen branch's creation (git's reflog) with it, so a repository
/// that moves host, or a branch made again under the same name, is followed. A refresh that starts at least one lookup
/// is timed until its last lookup lands; one with nothing stale, or that only joins lookups already running, is not, so
/// near-zero runs do not hide the real ones.
/// </summary>
public sealed class PullRequestCatalogue(IGit git, IPullRequests hosts, TimeProvider clock, RefreshCounts refreshes) : IDisposable
{
    private readonly ConcurrentDictionary<string, RepositoryAnswer> repositories = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, BranchAnswer> branchAnswers = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, RecordedTime> created = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, Lazy<Task>> running = new(StringComparer.Ordinal);

    // A burst of rows becomes waves of four host processes rather than dozens at once.
    private readonly SemaphoreSlim slots = new(4);

    /// <summary>The pull request of the branch the head is on; a head on no branch has none to look up.</summary>
    public PullRequestLookup Find(FolderPath checkout, Head head) => head is Head.OnBranch on ? Find(checkout, on.Branch) : new PullRequestLookup.Missing(PullRequestGap.NoBranch);

    private PullRequestLookup Find(FolderPath checkout, BranchName branch)
    {
        if (!repositories.TryGetValue(checkout.Key, out RepositoryAnswer? answer))
        {
            return new PullRequestLookup.Missing(PullRequestGap.Looking);
        }

        return answer switch
        {
            RepositoryAnswer.Listed listed when listed.Holds(branch) => ForBranch(listed.PullRequests, branch, CreatedOf(checkout, branch)),
            RepositoryAnswer.Listed { Full: false } listed => ForBranch(listed.PullRequests, branch, CreatedOf(checkout, branch)),
            RepositoryAnswer.Listed listed when !listed.MayLookUp(branch) => new PullRequestLookup.Missing(PullRequestGap.BranchNotGivenToAz, new LookupHost.Known(listed.Repository.Host)),
            RepositoryAnswer.Listed listed => FromItsOwnLookup(checkout, branch, listed.Repository),
            RepositoryAnswer.Unavailable unavailable => new PullRequestLookup.Missing(unavailable.Gap, unavailable.Host),
        };
    }

    /// <summary>A branch missing from a full listing: its own lookup's answer, or Looking until that lands.</summary>
    private PullRequestLookup FromItsOwnLookup(FolderPath checkout, BranchName branch, RemoteRepository repository)
    {
        if (!branchAnswers.TryGetValue(KeyOf(checkout, branch), out BranchAnswer? answer))
        {
            return new PullRequestLookup.Missing(PullRequestGap.Looking);
        }

        return answer.Listing switch
        {
            PullRequestListing.Listed listed => ForBranch(listed.PullRequests, branch, CreatedOf(checkout, branch)),
            PullRequestListing.Unavailable unavailable => new PullRequestLookup.Missing(unavailable.Gap, new LookupHost.Known(repository.Host)),
        };
    }

    public async Task RefreshStaleAsync(IEnumerable<(FolderPath Checkout, BranchName Branch)> branches)
    {
        long began = clock.GetTimestamp();
        DateTimeOffset now = clock.GetUtcNow();
        List<Task<bool>> groups = [];
        // A folder path equals each of its spellings, so a group's key is the first spelling on screen.
        foreach (IGrouping<FolderPath, (FolderPath Checkout, BranchName Branch)> group in branches.GroupBy(pair => pair.Checkout))
        {
            FolderPath checkout = group.Key;
            BranchName[] onScreen = [.. group.Select(pair => pair.Branch).Distinct()];
            if (repositories.TryGetValue(checkout.Key, out RepositoryAnswer? answer) && now - answer.At < answer.Kept)
            {
                groups.Add(LookUpMissingBranchesAsync(Task.CompletedTask, false, checkout, onScreen));
                continue;
            }

            Lazy<Task> fresh = new(() => RefreshRepositoryAsync(checkout, onScreen));
            Lazy<Task> lookup = running.GetOrAdd(checkout.Key, fresh);
            groups.Add(LookUpMissingBranchesAsync(lookup.Value, ReferenceEquals(lookup, fresh), checkout, onScreen));
        }

        bool[] started = await Task.WhenAll(groups);
        if (started.Any(startedOne => startedOne))
        {
            refreshes.Add(RefreshPart.PullRequestRefresh, clock.GetElapsedTime(began));
        }
    }

    /// <summary>
    /// Once the repository's answer is in, reads the creation of each on-screen branch that has none yet (one first
    /// shown while the answer was fresh, or that joined a lookup another refresh started), then looks up on its own
    /// each on-screen branch a full listing lacks whose own answer is older than fifteen minutes; true when this refresh
    /// started the repository's lookup or any branch's.
    /// </summary>
    private async Task<bool> LookUpMissingBranchesAsync(Task repositoryLookup, bool startedRepository, FolderPath checkout, IReadOnlyList<BranchName> onScreen)
    {
        await repositoryLookup;
        if (!repositories.TryGetValue(checkout.Key, out RepositoryAnswer? answer) || answer is not RepositoryAnswer.Listed listed)
        {
            return startedRepository;
        }

        foreach (BranchName branch in onScreen.Where(branch => !created.ContainsKey(KeyOf(checkout, branch))))
        {
            await ReadCreationOrNoneAsync(checkout, branch);
        }

        if (!listed.Full)
        {
            return startedRepository;
        }

        DateTimeOffset now = clock.GetUtcNow();
        List<Task> lookups = [];
        bool startedBranch = false;
        foreach (BranchName branch in onScreen.Where(branch => !listed.Holds(branch) && listed.MayLookUp(branch)))
        {
            string key = KeyOf(checkout, branch);
            if (branchAnswers.TryGetValue(key, out BranchAnswer? own) && now - own.At < own.Kept)
            {
                continue;
            }

            Lazy<Task> fresh = new(() => RefreshBranchAsync(checkout, listed.Repository, branch));
            Lazy<Task> lookup = running.GetOrAdd(key, fresh);
            startedBranch |= ReferenceEquals(lookup, fresh);
            lookups.Add(lookup.Value);
        }

        await Task.WhenAll(lookups);

        return startedRepository || startedBranch;
    }

    private static PullRequestLookup ForBranch(IReadOnlyList<BranchPullRequest> pullRequests, BranchName branch, RecordedTime branchCreated) =>
        PullRequests.ForBranch([.. pullRequests.Where(row => row.Branch == branch).Select(row => row.PullRequest)], branchCreated);

    public void Dispose() => slots.Dispose();

    private static string KeyOf(FolderPath checkout, BranchName branch) => $"{checkout.Key}|{branch.Value}";

    private RecordedTime CreatedOf(FolderPath checkout, BranchName branch) =>
        created.TryGetValue(KeyOf(checkout, branch), out RecordedTime? when) ? when : new RecordedTime.NotRecorded();

    private async Task RefreshRepositoryAsync(FolderPath checkout, IReadOnlyList<BranchName> onScreen)
    {
        try
        {
            repositories[checkout.Key] = await ListAsync(checkout, onScreen);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Nothing awaits a refresh started by a row, so a failure is kept as an answer the status line can explain.
            repositories[checkout.Key] = new RepositoryAnswer.Unavailable(PullRequestGap.Failed, new LookupHost.NotRead(), clock.GetUtcNow());
        }
        finally
        {
            running.TryRemove(checkout.Key, out _);
        }
    }

    /// <summary>
    /// The origin, then each on-screen branch's creation, then the host's listing in one of the four slots; the
    /// creation is read before the listing so it is in place when the listing lands.
    /// </summary>
    private async Task<RepositoryAnswer> ListAsync(FolderPath checkout, IReadOnlyList<BranchName> onScreen)
    {
        string? url = await git.OriginUrlAsync(checkout.Value, CancellationToken.None);
        if (url is null)
        {
            return new RepositoryAnswer.Unavailable(PullRequestGap.NoRemote, new LookupHost.NotRead(), clock.GetUtcNow());
        }

        if (!RemoteRepository.TryParse(url, out RemoteRepository? repository))
        {
            return new RepositoryAnswer.Unavailable(PullRequestGap.UnknownHost, new LookupHost.NotRead(), clock.GetUtcNow());
        }

        foreach (BranchName branch in onScreen)
        {
            await ReadCreationAsync(checkout, branch);
        }

        return await InASlotAsync(() => hosts.ListRepositoryAsync(repository, checkout, CancellationToken.None)) switch
        {
            PullRequestListing.Listed listed => new RepositoryAnswer.Listed(repository, listed.PullRequests, clock.GetUtcNow()),
            PullRequestListing.Unavailable unavailable => new RepositoryAnswer.Unavailable(unavailable.Gap, new LookupHost.Known(repository.Host), clock.GetUtcNow()),
        };
    }

    /// <summary>One branch's own lookup, with its creation read again; the repository's parsed remote is reused, not read again.</summary>
    private async Task RefreshBranchAsync(FolderPath checkout, RemoteRepository repository, BranchName branch)
    {
        string key = KeyOf(checkout, branch);
        try
        {
            await ReadCreationAsync(checkout, branch);
            branchAnswers[key] = new BranchAnswer(await InASlotAsync(() => hosts.ListAsync(repository, checkout, branch, CancellationToken.None)), clock.GetUtcNow());
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            branchAnswers[key] = new BranchAnswer(new PullRequestListing.Unavailable(PullRequestGap.Failed), clock.GetUtcNow());
        }
        finally
        {
            running.TryRemove(key, out _);
        }
    }

    private async Task<PullRequestListing> InASlotAsync(Func<Task<PullRequestListing>> list)
    {
        await slots.WaitAsync();
        try
        {
            return await list();
        }
        finally
        {
            slots.Release();
        }
    }

    /// <summary>A creation read outside a lookup, which nothing awaits: a git that cannot run records none.</summary>
    private async Task ReadCreationOrNoneAsync(FolderPath checkout, BranchName branch)
    {
        try
        {
            await ReadCreationAsync(checkout, branch);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            created[KeyOf(checkout, branch)] = new RecordedTime.NotRecorded();
        }
    }

    /// <summary>The branch's creation as git's reflog records it; git's null (no record, or a failed read) leaves nothing out.</summary>
    private async Task ReadCreationAsync(FolderPath checkout, BranchName branch) =>
        created[KeyOf(checkout, branch)] = await git.BranchCreatedAtAsync(checkout, branch, CancellationToken.None) is DateTimeOffset when ? new RecordedTime.At(when) : new RecordedTime.NotRecorded();

    /// <summary>A repository's last answer: its latest pull requests, or why the host could not list them.</summary>
    private closed record RepositoryAnswer(DateTimeOffset At)
    {
        public abstract TimeSpan Kept { get; }

        public sealed record Listed(RemoteRepository Repository, IReadOnlyList<BranchPullRequest> PullRequests, DateTimeOffset At) : RepositoryAnswer(At)
        {
            public override TimeSpan Kept => RefreshTimes.PullRequests;

            /// <summary>Exactly a page: an older pull request may have been left out.</summary>
            public bool Full => PullRequests.Count >= IPullRequests.RepositoryListingSize;

            public bool Holds(BranchName branch) => PullRequests.Any(row => row.Branch == branch);

            /// <summary>Whether the branch may be looked up on its own: az.cmd is never given a name that is not plain text for a batch file.</summary>
            public bool MayLookUp(BranchName branch) => Repository is not RemoteRepository.AzureDevOps || BatchFileArgument.IsSafe(branch.Value);
        }

        public sealed record Unavailable(PullRequestGap Gap, LookupHost Host, DateTimeOffset At) : RepositoryAnswer(At)
        {
            public override TimeSpan Kept => RefreshTimes.PullRequestsUnavailable;
        }
    }

    /// <summary>A branch's own lookup, made only when a full listing lacks it.</summary>
    /// <summary>A branch's own answer: a listing is kept fifteen minutes, as an old branch's pull request seldom changes; a failure three, as a repository's is.</summary>
    private sealed record BranchAnswer(PullRequestListing Listing, DateTimeOffset At)
    {
        public TimeSpan Kept => Listing switch
        {
            PullRequestListing.Listed => RefreshTimes.PullRequestBranch,
            PullRequestListing.Unavailable => RefreshTimes.PullRequestsUnavailable,
        };
    }
}