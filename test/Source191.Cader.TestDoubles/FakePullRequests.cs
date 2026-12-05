using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.TestDoubles;

/// <summary>
/// Answers each repository from its canned pull requests (none by default) as a host does: the latest 100 by creation
/// for a repository listing, those of the branch asked for for a branch lookup. Calls records every call's repository, Listings
/// each repository listing and Requests each branch lookup. Hold keeps every call open until Release (or ReleaseOne,
/// for the oldest), so a test can watch what happens while a lookup is still running; WhenCalledAsync completes once
/// that many calls of either kind have been recorded, and MostAtOnce how many ran at one time.
/// </summary>
public sealed class FakePullRequests : IPullRequests
{
    private readonly Lock gate = new();
    private readonly Dictionary<RemoteRepository, PullRequestListing> listings = [];
    private readonly List<RemoteRepository> calls = [];
    private readonly List<(RemoteRepository Repository, BranchName Branch)> branchCalls = [];
    private readonly List<(RemoteRepository Repository, FolderPath Checkout)> listingCalls = [];
    private readonly Queue<TaskCompletionSource> holds = [];
    private readonly List<(int Count, TaskCompletionSource Reached)> waiters = [];
    private bool holding;
    private int running;
    private int mostAtOnce;

    public IReadOnlyList<RemoteRepository> Calls
    {
        get
        {
            lock (gate)
            {
                return [.. calls];
            }
        }
    }

    /// <summary>The most calls that were running at one time.</summary>
    public int MostAtOnce
    {
        get
        {
            lock (gate)
            {
                return mostAtOnce;
            }
        }
    }

    public IReadOnlyList<(RemoteRepository Repository, BranchName Branch)> Requests
    {
        get
        {
            lock (gate)
            {
                return [.. branchCalls];
            }
        }
    }

    public IReadOnlyList<(RemoteRepository Repository, FolderPath Checkout)> Listings
    {
        get
        {
            lock (gate)
            {
                return [.. listingCalls];
            }
        }
    }

    public async Task<PullRequestListing> ListRepositoryAsync(RemoteRepository repository, FolderPath checkout, CancellationToken cancellationToken)
    {
        Task wait;
        lock (gate)
        {
            listingCalls.Add((repository, checkout));
            calls.Add(repository);
            wait = HoldForThisCall();
            NotifyWaiters();
        }

        await wait.WaitAsync(cancellationToken);
        lock (gate)
        {
            running--;
            return listings.TryGetValue(repository, out PullRequestListing? listing) ? Latest(listing) : new PullRequestListing.Listed([]);
        }
    }

    public FakePullRequests Answer(RemoteRepository repository, PullRequestListing listing)
    {
        lock (gate)
        {
            listings[repository] = listing;
        }

        return this;
    }

    public FakePullRequests Hold()
    {
        lock (gate)
        {
            holding = true;
        }

        return this;
    }

    public void Release()
    {
        lock (gate)
        {
            holding = false;
            while (holds.Count > 0)
            {
                holds.Dequeue().TrySetResult();
            }
        }
    }

    public void ReleaseOne()
    {
        lock (gate)
        {
            if (holds.Count > 0)
            {
                holds.Dequeue().TrySetResult();
            }
        }
    }

    public Task WhenCalledAsync(int count)
    {
        lock (gate)
        {
            if (calls.Count >= count)
            {
                return Task.CompletedTask;
            }

            TaskCompletionSource reached = new(TaskCreationOptions.RunContinuationsAsynchronously);
            waiters.Add((count, reached));
            return reached.Task;
        }
    }

    public async Task<PullRequestListing> ListAsync(RemoteRepository repository, FolderPath checkout, BranchName branch, CancellationToken cancellationToken)
    {
        Task wait;
        lock (gate)
        {
            branchCalls.Add((repository, branch));
            calls.Add(repository);
            wait = HoldForThisCall();
            NotifyWaiters();
        }

        await wait.WaitAsync(cancellationToken);
        lock (gate)
        {
            running--;
            return listings.TryGetValue(repository, out PullRequestListing? listing) ? ForBranch(listing, branch) : new PullRequestListing.Listed([]);
        }
    }

    private Task HoldForThisCall()
    {
        running++;
        mostAtOnce = Math.Max(mostAtOnce, running);
        if (!holding)
        {
            return Task.CompletedTask;
        }

        TaskCompletionSource hold = new(TaskCreationOptions.RunContinuationsAsynchronously);
        holds.Enqueue(hold);
        return hold.Task;
    }

    private void NotifyWaiters()
    {
        foreach ((int Count, TaskCompletionSource Reached) waiter in waiters.Where(waiter => waiter.Count <= calls.Count))
        {
            waiter.Reached.TrySetResult();
        }

        waiters.RemoveAll(waiter => waiter.Count <= calls.Count);
    }

    private static PullRequestListing Latest(PullRequestListing listing) => listing is PullRequestListing.Listed listed
        ? new PullRequestListing.Listed([.. listed.PullRequests.OrderByDescending(row => row.PullRequest.CreatedAt).Take(IPullRequests.RepositoryListingSize)])
        : listing;

    private static PullRequestListing ForBranch(PullRequestListing listing, BranchName branch) => listing is PullRequestListing.Listed listed
        ? new PullRequestListing.Listed([.. listed.PullRequests.Where(row => row.Branch == branch)])
        : listing;
}