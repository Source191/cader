using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.TestDoubles;

public sealed class FakePullRequestsShould
{
    private static readonly RemoteRepository.GitHub Orders = new("northwind", "Northwind.Orders");
    private static readonly FolderPath Checkout = FolderPath.From(@"C:\Users\me\source\repos\Northwind.Orders");
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(5);

    [Fact]
    public async Task HoldACallOpenUntilReleased()
    {
        PullRequestListing.Unavailable signedOut = new(PullRequestGap.NotSignedIn);
        FakePullRequests hosts = new FakePullRequests().Answer(Orders, signedOut).Hold();

        Task<PullRequestListing> call = hosts.ListAsync(Orders, Checkout, BranchName.From("fix-123"), CancellationToken.None);
        await hosts.WhenCalledAsync(1).WaitAsync(Deadline, TestContext.Current.CancellationToken);
        call.IsCompleted.ShouldBeFalse();
        hosts.Calls.ShouldBe([Orders]);

        hosts.Release();

        (await call).ShouldBe(signedOut);
    }

    [Fact]
    public async Task AnswerAnEmptyListingForAnUnknownRepository()
    {
        FakePullRequests hosts = new();

        PullRequestListing listing = await hosts.ListAsync(Orders, Checkout, BranchName.From("fix-123"), CancellationToken.None);

        listing.ShouldBeOfType<PullRequestListing.Listed>().PullRequests.ShouldBeEmpty();
    }

    [Fact]
    public async Task AnswerARepositoryListingWithEveryBranchAndRecordItApart()
    {
        PullRequest open = new(PullRequestHost.GitHub, 123, new Uri("https://github.com/northwind/Northwind.Orders/pull/123"), PullRequestState.Open, new DateTimeOffset(2026, 10, 20, 9, 0, 0, TimeSpan.Zero), new HeadCommit.NotRecorded(), new RecordedTime.NotRecorded());
        PullRequestListing.Listed listed = new([new BranchPullRequest(BranchName.From("fix-1"), open), new BranchPullRequest(BranchName.From("fix-2"), open with { Number = 124 })]);
        FakePullRequests hosts = new FakePullRequests().Answer(Orders, listed);

        PullRequestListing listing = await hosts.ListRepositoryAsync(Orders, Checkout, CancellationToken.None);
        await hosts.ListAsync(Orders, Checkout, BranchName.From("fix-1"), CancellationToken.None);

        listing.ShouldBeOfType<PullRequestListing.Listed>().PullRequests.ShouldBe(listed.PullRequests);
        hosts.Listings.ShouldBe([(Orders, Checkout)]);
        hosts.Requests.ShouldBe([(Orders, BranchName.From("fix-1"))], "a repository listing is not a branch lookup");
        hosts.Calls.ShouldBe([Orders, Orders]);
    }

    [Fact]
    public async Task ListOnlyTheLatestHundredOfARepository()
    {
        PullRequest open = new(PullRequestHost.GitHub, 1, new Uri("https://github.com/northwind/Northwind.Orders/pull/1"), PullRequestState.Open, new DateTimeOffset(2026, 10, 20, 9, 0, 0, TimeSpan.Zero), new HeadCommit.NotRecorded(), new RecordedTime.NotRecorded());
        FakePullRequests hosts = new FakePullRequests().Answer(Orders, new PullRequestListing.Listed([.. Enumerable.Range(1, 101).Select(number => new BranchPullRequest(BranchName.From($"fix-{number}"), open with { Number = number, CreatedAt = open.CreatedAt.AddMinutes(number) }))]));

        PullRequestListing listing = await hosts.ListRepositoryAsync(Orders, Checkout, CancellationToken.None);

        listing.ShouldBeOfType<PullRequestListing.Listed>().PullRequests.Select(row => row.PullRequest.Number).ShouldBe(Enumerable.Range(2, 100).Reverse(), "the oldest is left out, as the host leaves it out");
        (await hosts.ListAsync(Orders, Checkout, BranchName.From("fix-1"), CancellationToken.None)).ShouldBeOfType<PullRequestListing.Listed>().PullRequests.Single().PullRequest.Number.ShouldBe(1);
    }

    [Fact]
    public async Task CompleteWhenCalledAsyncWhenTheCountIsReached()
    {
        FakePullRequests hosts = new();
        Task two = hosts.WhenCalledAsync(2);
        Task three = hosts.WhenCalledAsync(3);

        await hosts.ListAsync(Orders, Checkout, BranchName.From("fix-1"), CancellationToken.None);
        two.IsCompleted.ShouldBeFalse();
        await hosts.ListAsync(Orders, Checkout, BranchName.From("fix-2"), CancellationToken.None);

        await two.WaitAsync(Deadline, TestContext.Current.CancellationToken);
        three.IsCompleted.ShouldBeFalse();
        hosts.WhenCalledAsync(1).IsCompletedSuccessfully.ShouldBeTrue();
    }

    [Fact]
    public async Task HoldEachCallAndReleaseThemOneAtATime()
    {
        FakePullRequests hosts = new FakePullRequests().Hold();
        Task<PullRequestListing> first = hosts.ListAsync(Orders, Checkout, BranchName.From("fix-1"), CancellationToken.None);
        Task<PullRequestListing> second = hosts.ListAsync(Orders, Checkout, BranchName.From("fix-2"), CancellationToken.None);
        await hosts.WhenCalledAsync(2).WaitAsync(Deadline, TestContext.Current.CancellationToken);

        hosts.ReleaseOne();

        await first.WaitAsync(Deadline, TestContext.Current.CancellationToken);
        second.IsCompleted.ShouldBeFalse();
        hosts.Release();
        await second.WaitAsync(Deadline, TestContext.Current.CancellationToken);
    }
}