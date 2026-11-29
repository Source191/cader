using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using System.Collections.Concurrent;
using System.Diagnostics;

namespace Source191.Cader.Application;

/// <summary>
/// Each branch's pull requests, looked up per main checkout with one listing of the repository's latest pull requests
/// and never waited for by a row: Find answers from what has already landed (Looking before the first answer), and
/// RefreshStaleAsync starts a lookup for each repository with a branch on screen whose answer is older than the window
/// and has none running, keeping the old answer until the new one lands. A listed answer is kept for a minute; an
/// unavailable one for three, so a signed-out CLI is not asked every minute. The origin remote is read again with each
/// repository lookup, and each on-screen branch's creation (git's reflog) with it, so a repository that moves host, or a
/// branch made again under the same name, is followed. A refresh that starts at least one lookup is timed until its last
/// lookup lands; one with nothing stale, or that only joins lookups already running, is not, so near-zero runs do not
/// hide the real ones.
/// </summary>
public sealed class PullRequestCatalogue(IGit git, IPullRequests hosts, TimeProvider clock, RefreshCounts refreshes) : IDisposable
{
    private static readonly TimeSpan Window = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan UnavailableWindow = TimeSpan.FromMinutes(3);

    private readonly ConcurrentDictionary<string, RepositoryAnswer> repositories = new(StringComparer.Ordinal);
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
            RepositoryAnswer.Listed listed => ForBranch(listed.PullRequests, branch, CreatedOf(checkout, branch)),
            RepositoryAnswer.Unavailable unavailable => new PullRequestLookup.Missing(unavailable.Gap, unavailable.Host),
            _ => throw new UnreachableException(),
        };
    }

    public Task RefreshStaleAsync(IEnumerable<(FolderPath Checkout, BranchName Branch)> branches)
    {
        long began = clock.GetTimestamp();
        DateTimeOffset now = clock.GetUtcNow();
        List<Task> lookups = [];
        bool startedOne = false;
        foreach (IGrouping<string, (FolderPath Checkout, BranchName Branch)> group in branches.GroupBy(pair => pair.Checkout.Key, StringComparer.Ordinal))
        {
            if (repositories.TryGetValue(group.Key, out RepositoryAnswer? answer) && now - answer.At < answer.Kept)
            {
                continue;
            }

            FolderPath checkout = group.First().Checkout;
            BranchName[] onScreen = [.. group.Select(pair => pair.Branch).Distinct()];
            Lazy<Task> fresh = new(() => RefreshRepositoryAsync(checkout, onScreen));
            Lazy<Task> lookup = running.GetOrAdd(group.Key, fresh);
            startedOne |= ReferenceEquals(lookup, fresh);
            lookups.Add(lookup.Value);
        }

        Task landed = Task.WhenAll(lookups);

        return startedOne ? TimedAsync(landed, began) : landed;
    }

    private async Task TimedAsync(Task landed, long began)
    {
        await landed;
        refreshes.Add(RefreshPart.PullRequestRefresh, clock.GetElapsedTime(began));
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
            created[KeyOf(checkout, branch)] = await CreatedAsync(checkout, branch);
        }

        PullRequestListing listing;
        await slots.WaitAsync();
        try
        {
            listing = await hosts.ListRepositoryAsync(repository, checkout, CancellationToken.None);
        }
        finally
        {
            slots.Release();
        }

        return listing switch
        {
            PullRequestListing.Listed listed => new RepositoryAnswer.Listed(listed.PullRequests, clock.GetUtcNow()),
            PullRequestListing.Unavailable unavailable => new RepositoryAnswer.Unavailable(unavailable.Gap, new LookupHost.Known(repository.Host), clock.GetUtcNow()),
            _ => throw new UnreachableException(),
        };
    }

    /// <summary>The branch's creation as git's reflog records it; git's null (no record, or a failed read) leaves nothing out.</summary>
    private async Task<RecordedTime> CreatedAsync(FolderPath checkout, BranchName branch) =>
        await git.BranchCreatedAtAsync(checkout, branch, CancellationToken.None) is DateTimeOffset when ? new RecordedTime.At(when) : new RecordedTime.NotRecorded();

    /// <summary>A repository's last answer: its latest pull requests, or why the host could not list them.</summary>
    private abstract record RepositoryAnswer(DateTimeOffset At)
    {
        public abstract TimeSpan Kept { get; }

        public sealed record Listed(IReadOnlyList<BranchPullRequest> PullRequests, DateTimeOffset At) : RepositoryAnswer(At)
        {
            public override TimeSpan Kept => Window;
        }

        public sealed record Unavailable(PullRequestGap Gap, LookupHost Host, DateTimeOffset At) : RepositoryAnswer(At)
        {
            public override TimeSpan Kept => UnavailableWindow;
        }
    }
}
