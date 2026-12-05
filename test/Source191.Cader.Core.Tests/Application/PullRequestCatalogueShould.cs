using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Adapters.Git;
using Source191.Cader.Application;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application;

public sealed class PullRequestCatalogueShould : IDisposable
{
    private static readonly FolderPath Checkout = FolderPath.From(@"C:\Users\me\source\repos\Northwind.Orders");
    private static readonly RemoteRepository.GitHub Orders = new("northwind", "Northwind.Orders");
    private static readonly BranchName Fix = BranchName.From("fix-123");
    private static readonly BranchName Spike = BranchName.From("spike-cache");
    private static readonly Head OnFix = new Head.OnBranch(Fix);
    private static readonly PullRequest Open = new(PullRequestHost.GitHub, 123, new Uri("https://github.com/northwind/Northwind.Orders/pull/123"), PullRequestState.Open, new DateTimeOffset(2026, 10, 20, 9, 0, 0, TimeSpan.Zero), new HeadCommit.NotRecorded(), new RecordedTime.NotRecorded());
    private static readonly PullRequest Merged = Open with { State = PullRequestState.Merged };
    private static readonly DateTimeOffset MergedAt = new(2026, 10, 24, 14, 28, 23, TimeSpan.Zero);
    private static readonly PullRequest MergedBeforeTheBranch = Merged with { Finished = new RecordedTime.At(MergedAt) };
    private static readonly TimeSpan Deadline = TimeSpan.FromSeconds(5);

    private readonly FakeProcessRunner processes = new FakeProcessRunner()
        .AnswerAll(new ProcessResult(0, string.Empty, string.Empty))
        .Answer(request => request.Arguments.SequenceEqual(["remote", "get-url", "origin"]), new ProcessResult(0, "git@github.com:northwind/Northwind.Orders.git\n", string.Empty));

    private readonly FakePullRequests hosts = new FakePullRequests().Answer(Orders, Listing(Open));
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 10, 25, 9, 0, 0, TimeSpan.Zero));
    private readonly DiagnosticLog log;
    private readonly RefreshCounts refreshes;
    private readonly PullRequestCatalogue catalogue;

    public PullRequestCatalogueShould()
    {
        log = new DiagnosticLog(clock, []);
        refreshes = new RefreshCounts(clock, log);
        catalogue = new PullRequestCatalogue(new GitCli(processes, "git", TimeProvider.System), hosts, clock, refreshes);
    }

    [Fact]
    public async Task AnswerLookingBeforeTheRepositorysFirstAnswer()
    {
        catalogue.Find(Checkout, OnFix).ShouldBe(new PullRequestLookup.Missing(PullRequestGap.Looking));
        hosts.Hold();

        Task refresh = catalogue.RefreshStaleAsync([(Checkout, Fix), (Checkout, Spike)]);
        await hosts.WhenCalledAsync(1).WaitAsync(Deadline, TestContext.Current.CancellationToken);

        catalogue.Find(Checkout, OnFix).ShouldBe(new PullRequestLookup.Missing(PullRequestGap.Looking));
        catalogue.Find(Checkout, new Head.OnBranch(Spike)).ShouldBe(new PullRequestLookup.Missing(PullRequestGap.Looking));
        hosts.Release();
        await refresh;
    }

    [Fact]
    public async Task AnswerNoneForABranchMissingFromAShortListing()
    {
        hosts.Answer(Orders, Others(12));

        await catalogue.RefreshStaleAsync([(Checkout, Fix)]);

        catalogue.Find(Checkout, OnFix).ShouldBe(new PullRequestLookup.Missing(PullRequestGap.NoPullRequest));
        hosts.Requests.ShouldBeEmpty("a listing of fewer than 100 holds every pull request the repository has");
    }

    [Fact]
    public async Task AnswerFromTheListingOnceItArrives()
    {
        await catalogue.RefreshStaleAsync([(Checkout, Fix)]);

        catalogue.Find(Checkout, OnFix).ShouldBe(new PullRequestLookup.Found(Open));
        catalogue.Find(Checkout, new Head.OnBranch(BranchName.From("spike-cache"))).ShouldBe(new PullRequestLookup.Missing(PullRequestGap.NoPullRequest), "the repository's answer holds every branch's pull requests");
    }

    [Fact]
    public async Task LookUpABranchMissingFromAFullListing()
    {
        PullRequest older = Open with { Number = 12, CreatedAt = Open.CreatedAt.AddYears(-1) };
        hosts.Answer(Orders, new PullRequestListing.Listed([.. Others(100).PullRequests, new BranchPullRequest(Spike, older)])).Hold();

        Task refresh = catalogue.RefreshStaleAsync([(Checkout, Spike)]);
        await hosts.WhenCalledAsync(1).WaitAsync(Deadline, TestContext.Current.CancellationToken);
        hosts.ReleaseOne();
        await hosts.WhenCalledAsync(2).WaitAsync(Deadline, TestContext.Current.CancellationToken);
        catalogue.Find(Checkout, new Head.OnBranch(Spike)).ShouldBe(new PullRequestLookup.Missing(PullRequestGap.Looking), "spike's own lookup is still running");
        hosts.Release();
        await refresh;

        hosts.Requests.ShouldBe([(Orders, Spike)]);
        catalogue.Find(Checkout, new Head.OnBranch(Spike)).ShouldBe(new PullRequestLookup.Found(older));
    }

    [Fact]
    public async Task KeepThatBranchAnswerFifteenMinutes()
    {
        hosts.Answer(Orders, Others(100));
        await catalogue.RefreshStaleAsync([(Checkout, Spike)]);

        clock.Advance(TimeSpan.FromSeconds(61));
        await catalogue.RefreshStaleAsync([(Checkout, Spike)]);
        hosts.Listings.Count.ShouldBe(2);
        hosts.Requests.Count.ShouldBe(1, "an old branch's pull request seldom changes");

        clock.Advance(TimeSpan.FromMinutes(14));
        await catalogue.RefreshStaleAsync([(Checkout, Spike)]);

        hosts.Requests.Count.ShouldBe(2);
        catalogue.Find(Checkout, new Head.OnBranch(Spike)).ShouldBe(new PullRequestLookup.Missing(PullRequestGap.NoPullRequest));
    }

    [Fact]
    public async Task MatchAnUnsafeAzureBranchFromTheListingOnly()
    {
        RemoteRepository.AzureDevOps trading = new("northwind", "Trading", "Northwind.Orders");
        BranchName halfOff = BranchName.From("fix/50%-off");
        BranchName quoted = BranchName.From("say\"hi\"");
        PullRequest fortyTwo = Open with { Host = PullRequestHost.AzureDevOps, Number = 42, CreatedAt = Open.CreatedAt.AddYears(1) };
        processes.Answer(request => request.Arguments.SequenceEqual(["remote", "get-url", "origin"]), new ProcessResult(0, "https://dev.azure.com/northwind/Trading/_git/Northwind.Orders\n", string.Empty));
        hosts.Answer(trading, new PullRequestListing.Listed([.. Others(99).PullRequests, new BranchPullRequest(halfOff, fortyTwo)]));

        await catalogue.RefreshStaleAsync([(Checkout, halfOff), (Checkout, quoted)]);

        hosts.Requests.ShouldBeEmpty("neither branch name may be given to az, though the listing is full");
        catalogue.Find(Checkout, new Head.OnBranch(halfOff)).ShouldBe(new PullRequestLookup.Found(fortyTwo));
        catalogue.Find(Checkout, new Head.OnBranch(quoted)).ShouldBe(new PullRequestLookup.Missing(PullRequestGap.BranchNotGivenToAz, new LookupHost.Known(PullRequestHost.AzureDevOps)));
    }

    [Fact]
    public async Task AnswerNoPullRequestForAnUnsafeAzureBranchMissingFromAShortListing()
    {
        RemoteRepository.AzureDevOps trading = new("northwind", "Trading", "Northwind.Orders");
        processes.Answer(request => request.Arguments.SequenceEqual(["remote", "get-url", "origin"]), new ProcessResult(0, "https://dev.azure.com/northwind/Trading/_git/Northwind.Orders\n", string.Empty));
        hosts.Answer(trading, Others(12));

        await catalogue.RefreshStaleAsync([(Checkout, BranchName.From("fix/50%-off"))]);

        catalogue.Find(Checkout, new Head.OnBranch(BranchName.From("fix/50%-off"))).ShouldBe(new PullRequestLookup.Missing(PullRequestGap.NoPullRequest));
        hosts.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task LookUpARepositoryOnceForSeveralBranches()
    {
        await catalogue.RefreshStaleAsync([(Checkout, Fix), (FolderPath.From(@"c:\users\me\source\repos\Northwind.Orders\"), Spike), (Checkout, BranchName.From("refund-retry"))]);

        hosts.Listings.ShouldBe([(Orders, Checkout)]);
        hosts.Requests.ShouldBeEmpty("no branch is looked up on its own when the repository's answer is short");
    }

    [Fact]
    public async Task FindEachBranchInItsRepositorysAnswer()
    {
        PullRequest spiking = Open with { Number = 124, Url = new Uri("https://github.com/northwind/Northwind.Orders/pull/124") };
        hosts.Answer(Orders, new PullRequestListing.Listed([new BranchPullRequest(Fix, Open), new BranchPullRequest(Spike, spiking), new BranchPullRequest(Spike, Merged with { Number = 99 })]));

        await catalogue.RefreshStaleAsync([(Checkout, Fix), (Checkout, Spike)]);

        catalogue.Find(Checkout, OnFix).ShouldBe(new PullRequestLookup.Found(Open));
        catalogue.Find(Checkout, new Head.OnBranch(Spike)).ShouldBe(new PullRequestLookup.Found(spiking), "the open one of spike's two wins");
    }

    [Fact]
    public async Task KeepAListedAnswerForAMinute()
    {
        await catalogue.RefreshStaleAsync([(Checkout, Fix)]);
        clock.Advance(TimeSpan.FromSeconds(50));
        await catalogue.RefreshStaleAsync([(Checkout, Fix)]);
        hosts.Calls.Count.ShouldBe(1);

        clock.Advance(TimeSpan.FromSeconds(11));
        await catalogue.RefreshStaleAsync([(Checkout, Fix)]);

        hosts.Calls.Count.ShouldBe(2);
    }

    [Fact]
    public async Task KeepAnUnavailableRepositoryAnswerThreeMinutes()
    {
        hosts.Answer(Orders, new PullRequestListing.Unavailable(PullRequestGap.NotSignedIn));
        await catalogue.RefreshStaleAsync([(Checkout, Fix), (Checkout, Spike)]);

        clock.Advance(TimeSpan.FromMinutes(2));
        await catalogue.RefreshStaleAsync([(Checkout, Fix), (Checkout, Spike)]);
        hosts.Calls.Count.ShouldBe(1);
        catalogue.Find(Checkout, new Head.OnBranch(Spike)).ShouldBe(new PullRequestLookup.Missing(PullRequestGap.NotSignedIn, new LookupHost.Known(PullRequestHost.GitHub)), "every branch of the repository shares its answer");

        clock.Advance(TimeSpan.FromMinutes(1));
        await catalogue.RefreshStaleAsync([(Checkout, Fix), (Checkout, Spike)]);

        hosts.Listings.Count.ShouldBe(2);
    }

    [Fact]
    public async Task ReadTheOriginOncePerRepositoryLookup()
    {
        hosts.Answer(Orders, Others(100));

        await catalogue.RefreshStaleAsync([(Checkout, Fix), (Checkout, Spike), (Checkout, BranchName.From("refund-retry"))]);

        hosts.Requests.Count.ShouldBe(3, "each branch is missing from the full listing");
        processes.CapturedRequests.Count(request => request.Arguments.SequenceEqual(["remote", "get-url", "origin"])).ShouldBe(1, "the branches' own lookups reuse the repository's remote");
    }

    [Fact]
    public async Task CallAgainAfterAMinuteKeepingTheOldAnswerMeanwhile()
    {
        await catalogue.RefreshStaleAsync([(Checkout, Fix)]);
        clock.Advance(TimeSpan.FromSeconds(60));
        hosts.Answer(Orders, Listing(Merged)).Hold();

        Task refresh = catalogue.RefreshStaleAsync([(Checkout, Fix)]);
        await hosts.WhenCalledAsync(2).WaitAsync(Deadline, TestContext.Current.CancellationToken);
        catalogue.Find(Checkout, OnFix).ShouldBe(new PullRequestLookup.Found(Open));
        hosts.Release();
        await refresh;

        catalogue.Find(Checkout, OnFix).ShouldBe(new PullRequestLookup.Found(Merged));
    }

    [Fact]
    public async Task RunAtMostFourLookupsAtOnce()
    {
        hosts.Hold();
        (FolderPath, BranchName)[] twelve = [.. Enumerable.Range(1, 12).Select(number => (FolderPath.From($@"C:\Users\me\source\repos\Northwind.Service{number}"), Fix))];

        Task refresh = catalogue.RefreshStaleAsync(twelve);
        await hosts.WhenCalledAsync(4).WaitAsync(Deadline, TestContext.Current.CancellationToken);
        Task fifth = hosts.WhenCalledAsync(5);
        (await Task.WhenAny(fifth, Task.Delay(TimeSpan.FromMilliseconds(250), TestContext.Current.CancellationToken))).ShouldNotBeSameAs(fifth, "the rest wait for a free slot");
        hosts.Calls.Count.ShouldBe(4);
        hosts.ReleaseOne();
        await hosts.WhenCalledAsync(5).WaitAsync(Deadline, TestContext.Current.CancellationToken);
        hosts.Calls.Count.ShouldBe(5, "a released slot lets the fifth start");
        hosts.Release();
        await refresh;

        hosts.Calls.Count.ShouldBe(12);
    }

    [Fact]
    public async Task NotStartASecondCallWhileOneRuns()
    {
        hosts.Hold();

        Task first = catalogue.RefreshStaleAsync([(Checkout, Fix)]);
        await hosts.WhenCalledAsync(1).WaitAsync(Deadline, TestContext.Current.CancellationToken);
        Task second = catalogue.RefreshStaleAsync([(Checkout, Fix)]);
        hosts.Release();
        await Task.WhenAll(first, second);

        hosts.Calls.Count.ShouldBe(1);
        catalogue.Find(Checkout, OnFix).ShouldBe(new PullRequestLookup.Found(Open));
    }

    [Fact]
    public async Task CacheAnUnavailableAnswerForTheWindow()
    {
        hosts.Answer(Orders, new PullRequestListing.Unavailable(PullRequestGap.NotSignedIn));

        await catalogue.RefreshStaleAsync([(Checkout, Fix)]);
        await catalogue.RefreshStaleAsync([(Checkout, Fix)]);

        hosts.Calls.Count.ShouldBe(1);
        catalogue.Find(Checkout, OnFix).ShouldBe(new PullRequestLookup.Missing(PullRequestGap.NotSignedIn, new LookupHost.Known(PullRequestHost.GitHub)), "the status line names the host's CLI");
    }

    [Theory]
    [InlineData(2, "", PullRequestGap.NoRemote)]
    [InlineData(0, "https://gitlab.com/northwind/Northwind.Orders.git", PullRequestGap.UnknownHost)]
    public async Task AnswerNoRemoteAndUnknownHostWithoutCallingAHost(int exitCode, string url, PullRequestGap expected)
    {
        processes.AnswerAll(new ProcessResult(exitCode, url, exitCode == 0 ? string.Empty : "error: No such remote 'origin'"));

        await catalogue.RefreshStaleAsync([(Checkout, Fix)]);

        catalogue.Find(Checkout, OnFix).ShouldBe(new PullRequestLookup.Missing(expected, new LookupHost.NotRead()), "no host was read");
        hosts.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task AnswerFailedWhenTheLookupThrows()
    {
        processes.Fail(new System.ComponentModel.Win32Exception(2, "The system cannot find the file specified."));

        await catalogue.RefreshStaleAsync([(Checkout, Fix)]);

        catalogue.Find(Checkout, OnFix).ShouldBe(new PullRequestLookup.Missing(PullRequestGap.Failed, new LookupHost.NotRead()), "a lookup that failed read no host");
    }

    [Fact]
    public async Task AnswerNoBranchForADetachedOrUnknownHead()
    {
        await catalogue.RefreshStaleAsync([(Checkout, Fix)]);

        catalogue.Find(Checkout, new Head.Detached()).ShouldBe(new PullRequestLookup.Missing(PullRequestGap.NoBranch));
        catalogue.Find(Checkout, new Head.Unknown()).ShouldBe(new PullRequestLookup.Missing(PullRequestGap.NoBranch));
    }

    [Fact]
    public async Task TimeARefreshThatStartsALookup()
    {
        hosts.Hold();

        Task refresh = catalogue.RefreshStaleAsync([(Checkout, Fix)]);
        await hosts.WhenCalledAsync(1).WaitAsync(Deadline, TestContext.Current.CancellationToken);
        clock.Advance(TimeSpan.FromMilliseconds(1200));
        hosts.Release();
        await refresh;

        TimeSpan took = TimeSpan.FromMilliseconds(1200);
        refreshes.Snapshot().ShouldBe([new RefreshCount(RefreshPart.PullRequestRefresh, new DurationFigures(1, took, took, took))]);
    }

    [Fact]
    public async Task NotTimeARefreshWithNothingStale()
    {
        await catalogue.RefreshStaleAsync([(Checkout, Fix)]);
        clock.Advance(TimeSpan.FromSeconds(10));

        await catalogue.RefreshStaleAsync([(Checkout, Fix)]);
        await catalogue.RefreshStaleAsync([]);

        refreshes.Snapshot().Single().Durations.Runs.ShouldBe(1, "only the first refresh started a lookup");
    }

    [Fact]
    public async Task NotTimeARefreshThatOnlyJoinsALookupAlreadyRunning()
    {
        hosts.Hold();
        Task first = catalogue.RefreshStaleAsync([(Checkout, Fix)]);
        await hosts.WhenCalledAsync(1).WaitAsync(Deadline, TestContext.Current.CancellationToken);

        Task second = catalogue.RefreshStaleAsync([(Checkout, Fix)]);
        hosts.Release();
        await Task.WhenAll(first, second);

        refreshes.Snapshot().Single().Durations.Runs.ShouldBe(1);
    }

    [Fact]
    public async Task RecordARefreshSlowerThanThreeSeconds()
    {
        hosts.Hold();

        Task refresh = catalogue.RefreshStaleAsync([(Checkout, Fix)]);
        await hosts.WhenCalledAsync(1).WaitAsync(Deadline, TestContext.Current.CancellationToken);
        clock.Advance(TimeSpan.FromSeconds(4));
        hosts.Release();
        await refresh;

        log.Snapshot().Select(timed => timed.Event).ShouldBe([new RefreshSlow(RefreshPart.PullRequestRefresh, TimeSpan.FromSeconds(4))]);
    }

    [Fact]
    public async Task TimeOneRefreshThatStartsSeveralLookups()
    {
        await catalogue.RefreshStaleAsync([(Checkout, Fix), (FolderPath.From(@"C:\Users\me\source\repos\Northwind.Billing"), Spike)]);

        refreshes.Snapshot().Single().Durations.Runs.ShouldBe(1, "one refresh is one timed run however many lookups it starts");
    }

    [Fact]
    public async Task LeaveOutAReusedBranchsMergedPullRequest()
    {
        hosts.Answer(Orders, Listing(MergedBeforeTheBranch));
        processes.Answer(IsReflog, Reflog(MergedAt.AddHours(18)));

        await catalogue.RefreshStaleAsync([(Checkout, Fix)]);

        catalogue.Find(Checkout, OnFix).ShouldBe(new PullRequestLookup.Missing(PullRequestGap.NoPullRequest));
        processes.CapturedRequests.ShouldContain(request => IsReflog(request) && request.WorkingDirectory == new WorkingFolder.At(Checkout.Value));
    }

    [Fact]
    public async Task KeepThePullRequestWhenTheReflogRecordsNoCreation()
    {
        hosts.Answer(Orders, Listing(MergedBeforeTheBranch));
        processes.Answer(IsReflog, new ProcessResult(0, "fix-123@{1792000000}\tclone: from https://github.com/northwind/Northwind.Orders.git\n", string.Empty));

        await catalogue.RefreshStaleAsync([(Checkout, Fix)]);

        catalogue.Find(Checkout, OnFix).ShouldBe(new PullRequestLookup.Found(MergedBeforeTheBranch));
    }

    [Fact]
    public async Task ReadTheBranchsCreationWithEachLookup()
    {
        hosts.Answer(Orders, Listing(MergedBeforeTheBranch));
        processes.AnswerInTurn(IsReflog, Reflog(MergedAt.AddHours(-30)), Reflog(MergedAt.AddHours(18)));
        await catalogue.RefreshStaleAsync([(Checkout, Fix)]);
        catalogue.Find(Checkout, OnFix).ShouldBe(new PullRequestLookup.Found(MergedBeforeTheBranch));

        clock.Advance(TimeSpan.FromSeconds(61));
        await catalogue.RefreshStaleAsync([(Checkout, Fix)]);

        catalogue.Find(Checkout, OnFix).ShouldBe(new PullRequestLookup.Missing(PullRequestGap.NoPullRequest), "the branch was deleted and made again under the same name");
    }

    [Fact]
    public async Task ReadEachBranchsCreationWithItsRepositorysLookup()
    {
        hosts.Answer(Orders, new PullRequestListing.Listed([new BranchPullRequest(Fix, MergedBeforeTheBranch), new BranchPullRequest(Spike, MergedBeforeTheBranch)]));
        processes.Answer(IsReflog, Reflog(MergedAt.AddHours(18)));
        await catalogue.RefreshStaleAsync([(Checkout, Fix)]);
        ReflogsRead().ShouldBe(["refs/heads/fix-123"]);

        clock.Advance(TimeSpan.FromSeconds(10));
        await catalogue.RefreshStaleAsync([(Checkout, Fix), (Checkout, Spike)]);

        hosts.Listings.Count.ShouldBe(1, "the repository's answer is still fresh");
        ReflogsRead().ShouldBe(["refs/heads/fix-123", "refs/heads/spike-cache"], "a branch first shown while its repository's answer is fresh has its creation read then");
        catalogue.Find(Checkout, OnFix).ShouldBe(new PullRequestLookup.Missing(PullRequestGap.NoPullRequest));
        catalogue.Find(Checkout, new Head.OnBranch(Spike)).ShouldBe(new PullRequestLookup.Missing(PullRequestGap.NoPullRequest), "spike was made again after its pull request merged");
    }

    [Fact]
    public async Task TimeARefreshThatStartsTheLookupOfAFullListingHoldingEveryBranch()
    {
        hosts.Answer(Orders, FullWith(Fix, Open));

        await catalogue.RefreshStaleAsync([(Checkout, Fix)]);

        hosts.Requests.ShouldBeEmpty("the full listing holds fix-123");
        refreshes.Snapshot().Single().Durations.Runs.ShouldBe(1);
    }

    [Fact]
    public async Task NotTimeARefreshOfAFreshFullListingThatStartsNoLookup()
    {
        hosts.Answer(Orders, FullWith(Fix, Open));
        await catalogue.RefreshStaleAsync([(Checkout, Fix)]);
        clock.Advance(TimeSpan.FromSeconds(10));

        await catalogue.RefreshStaleAsync([(Checkout, Fix)]);

        refreshes.Snapshot().Single().Durations.Runs.ShouldBe(1, "the second refresh started nothing");
    }

    [Fact]
    public async Task TimeARefreshThatStartsOnlyBranchesOwnLookups()
    {
        hosts.Answer(Orders, FullWith(Fix, Open));
        await catalogue.RefreshStaleAsync([(Checkout, Fix)]);
        clock.Advance(TimeSpan.FromSeconds(10));

        await catalogue.RefreshStaleAsync([(Checkout, Fix), (Checkout, Spike), (Checkout, BranchName.From("refund-retry"))]);

        hosts.Listings.Count.ShouldBe(1, "the repository's answer is still fresh");
        hosts.Requests.Count.ShouldBe(2);
        refreshes.Snapshot().Single().Durations.Runs.ShouldBe(2, "starting two branches' own lookups is starting a lookup");
    }

    [Fact]
    public async Task LookUpABranchAgainOnceItsAnswerIsFifteenMinutesOld()
    {
        hosts.Answer(Orders, Others(100));
        await catalogue.RefreshStaleAsync([(Checkout, Spike)]);

        clock.Advance(TimeSpan.FromMinutes(15));
        await catalogue.RefreshStaleAsync([(Checkout, Spike)]);

        hosts.Requests.Count.ShouldBe(2);
    }

    [Fact]
    public async Task LookUpAFailedBranchAgainAfterThreeMinutes()
    {
        hosts.Answer(Orders, Others(100));
        int reflogs = 0;
        processes.OnRun = request =>
        {
            if (IsReflog(request) && ++reflogs == 2)
            {
                throw new System.ComponentModel.Win32Exception(2, "The system cannot find the file specified.");
            }
        };
        await catalogue.RefreshStaleAsync([(Checkout, Spike)]);

        clock.Advance(TimeSpan.FromMinutes(3));
        await catalogue.RefreshStaleAsync([(Checkout, Spike)]);

        hosts.Requests.ShouldBe([(Orders, Spike)]);
        catalogue.Find(Checkout, new Head.OnBranch(Spike)).ShouldBe(new PullRequestLookup.Missing(PullRequestGap.NoPullRequest));
    }

    [Fact]
    public async Task ReadTheBranchsCreationAgainWithItsOwnLookup()
    {
        hosts.Answer(Orders, new PullRequestListing.Listed([.. Others(100).PullRequests, new BranchPullRequest(Spike, MergedBeforeTheBranch)]));
        processes.AnswerInTurn(IsReflog, Reflog(MergedAt.AddHours(-30)), Reflog(MergedAt.AddHours(18)));

        await catalogue.RefreshStaleAsync([(Checkout, Spike)]);

        hosts.Requests.ShouldBe([(Orders, Spike)]);
        catalogue.Find(Checkout, new Head.OnBranch(Spike)).ShouldBe(new PullRequestLookup.Missing(PullRequestGap.NoPullRequest), "the branch's own lookup read that it was made again after its pull request merged");
    }

    [Fact]
    public async Task AnswerFailedWhenABranchsOwnLookupThrows()
    {
        hosts.Answer(Orders, Others(100));
        int reflogs = 0;
        processes.OnRun = request =>
        {
            if (IsReflog(request) && ++reflogs == 2)
            {
                throw new System.ComponentModel.Win32Exception(2, "The system cannot find the file specified.");
            }
        };

        await catalogue.RefreshStaleAsync([(Checkout, Spike)]);

        catalogue.Find(Checkout, new Head.OnBranch(Spike)).ShouldBe(new PullRequestLookup.Missing(PullRequestGap.Failed, new LookupHost.Known(PullRequestHost.GitHub)));
    }

    [Fact]
    public async Task RecordNoCreationForABranchWhoseReflogCannotBeRead()
    {
        await catalogue.RefreshStaleAsync([(Checkout, Fix)]);
        processes.Throw(IsReflog, new System.ComponentModel.Win32Exception(2, "The system cannot find the file specified."));
        clock.Advance(TimeSpan.FromSeconds(10));

        await catalogue.RefreshStaleAsync([(Checkout, Fix), (Checkout, Spike)]);
        await catalogue.RefreshStaleAsync([(Checkout, Fix), (Checkout, Spike)]);

        ReflogsRead().ShouldBe(["refs/heads/fix-123", "refs/heads/spike-cache"], "spike's creation is recorded as none, not read again while the answer is fresh");
        catalogue.Find(Checkout, new Head.OnBranch(Spike)).ShouldBe(new PullRequestLookup.Missing(PullRequestGap.NoPullRequest));
    }

    [Fact]
    public async Task LookUpAGitHubBranchOnItsOwnWhateverItsName()
    {
        BranchName halfOff = BranchName.From("fix/50%-off");
        hosts.Answer(Orders, Others(100));

        await catalogue.RefreshStaleAsync([(Checkout, halfOff)]);

        hosts.Requests.ShouldBe([(Orders, halfOff)], "only az is kept from a name that is not plain text for a batch file");
    }

    private IReadOnlyList<string> ReflogsRead() => [.. processes.CapturedRequests.Where(IsReflog).Select(request => request.Arguments[^1])];

    private static bool IsReflog(ProcessRequest request) => request.Arguments is ["reflog", ..];

    private static ProcessResult Reflog(DateTimeOffset created) =>
        new(0, $"fix-123@{{{created.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture)}}}\tbranch: Created from origin/main\n", string.Empty);

    private static PullRequestListing.Listed Listing(PullRequest pullRequest) => new([new BranchPullRequest(Fix, pullRequest)]);

    /// <summary>A listing of that many pull requests, each of another branch than fix-123 and spike-cache and newer than Open.</summary>
    private static PullRequestListing.Listed Others(int count) =>
        new([.. Enumerable.Range(1, count).Select(number => new BranchPullRequest(BranchName.From($"feature-{number}"), Merged with { Number = 1000 + number, CreatedAt = Merged.CreatedAt.AddMinutes(number) }))]);

    /// <summary>A full listing of 100: that branch's pull request and 99 newer of other branches.</summary>
    private static PullRequestListing.Listed FullWith(BranchName branch, PullRequest pullRequest) => new([.. Others(99).PullRequests, new BranchPullRequest(branch, pullRequest)]);

    public void Dispose()
    {
        catalogue.Dispose();
    }
}