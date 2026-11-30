using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Adapters.Claude;
using Source191.Cader.Application;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application;

public sealed class SessionDescriptionPruningShould
{
    private static readonly JobId ListedJob = JobId.From("81cdb0f9");
    private static readonly JobId Gone = JobId.From("0a1b2c3d");

    private readonly InMemoryState state = new();
    private readonly FakeTimeProvider clock = new(Fixtures.Noon);
    private readonly DiagnosticLog log;

    public SessionDescriptionPruningShould()
    {
        log = new DiagnosticLog(clock, []);
    }

    [Fact]
    public async Task KeepOneDescribedLongAgoAndListedYesterday()
    {
        await DescribedDaysAgo(Gone, 31);
        await state.RecordListingAsync(new DescriptionListing(Gone, clock.GetUtcNow().AddDays(-1), Missed: true));

        await Pruning.PruneAsync([ListedSession]);

        (await state.ReadDescriptionsAsync()).Count.ShouldBe(1);
    }

    [Fact]
    public async Task ForgetOneLastListedMoreThanThirtyDaysAgoAndMissedAtTheStartBefore()
    {
        await DescribedDaysAgo(Gone, 60);
        await DescribedDaysAgo(ListedJob, 60);
        await state.RecordListingAsync(new DescriptionListing(Gone, clock.GetUtcNow().AddDays(-31), Missed: true));
        await state.RecordListingAsync(new DescriptionListing(ListedJob, clock.GetUtcNow().AddDays(-31), Missed: true));

        await Pruning.PruneAsync([ListedSession]);

        (await state.ReadDescriptionsAsync()).Select(described => described.Job).ShouldBe([ListedJob]);
        (await state.ReadListingsAsync()).ShouldBe([new DescriptionListing(ListedJob, clock.GetUtcNow(), Missed: false)]);
    }

    [Fact]
    public async Task KeepOneLastListedThirtyDaysAgo()
    {
        await DescribedDaysAgo(Gone, 60);
        await state.RecordListingAsync(new DescriptionListing(Gone, clock.GetUtcNow().AddDays(-30), Missed: true));

        await Pruning.PruneAsync([ListedSession]);

        (await state.ReadDescriptionsAsync()).Count.ShouldBe(1);
    }

    /// <summary>Cader was not opened for a while, so the last listing it saw is old whatever the session has done since.</summary>
    [Fact]
    public async Task ForgetOneOnlyAtTheSecondStartInARowThatMissesIt()
    {
        await DescribedDaysAgo(Gone, 40);

        await Pruning.PruneAsync([ListedSession]);

        (await state.ReadDescriptionsAsync()).Count.ShouldBe(1);
        (await state.ReadListingsAsync()).ShouldBe([new DescriptionListing(Gone, clock.GetUtcNow().AddDays(-40), Missed: true)]);

        await Pruning.PruneAsync([ListedSession]);

        (await state.ReadDescriptionsAsync()).ShouldBeEmpty();
    }

    [Fact]
    public async Task StartAgainForOneListedBetweenTwoMisses()
    {
        await DescribedDaysAgo(Gone, 40);
        await Pruning.PruneAsync([ListedSession]);
        await Pruning.PruneAsync([ListedSession, ListedSession with { SessionId = SessionId.From("0a1b2c3d-1111-2222-3333-444455556666"), JobId = Gone }]);
        clock.Advance(TimeSpan.FromDays(1));

        await Pruning.PruneAsync([ListedSession]);

        (await state.ReadDescriptionsAsync()).Count.ShouldBe(1);
    }

    [Fact]
    public async Task CountFromALaterDescriptionRatherThanAnEarlierListing()
    {
        await state.RecordListingAsync(new DescriptionListing(Gone, clock.GetUtcNow().AddDays(-60), Missed: true));
        await DescribedDaysAgo(Gone, 1);

        await Pruning.PruneAsync([ListedSession]);

        (await state.ReadDescriptionsAsync()).Count.ShouldBe(1);
    }

    [Fact]
    public async Task RecordAListedSessionOnceADay()
    {
        await DescribedDaysAgo(ListedJob, 3);

        await Pruning.PruneAsync([ListedSession]);
        clock.Advance(TimeSpan.FromHours(1));
        await Pruning.PruneAsync([ListedSession]);

        state.ListingsRecorded.ShouldBe(1);

        clock.Advance(TimeSpan.FromDays(1));
        await Pruning.PruneAsync([ListedSession]);

        state.ListingsRecorded.ShouldBe(2);
    }

    [Fact]
    public async Task ForgetAndRecordNothingWhenNothingIsListed()
    {
        await DescribedDaysAgo(Gone, 300);

        await Pruning.PruneAsync([]);
        await Pruning.PruneAsync([]);

        (await state.ReadDescriptionsAsync()).Count.ShouldBe(1);
        state.ListingsRecorded.ShouldBe(0);
    }

    [Fact]
    public async Task WaitForTheFirstListingAndForgetNothingWhenItFails()
    {
        await DescribedDaysAgo(Gone, 300);
        LatestSessions sessions = new(new ClaudeCli(new FakeProcessRunner().AnswerAll(new ProcessResult(1, string.Empty, "no")), @"C:\Users\me\.local\bin\claude.exe"));

        Task<bool> pruning = Pruning.AfterTheFirstListingAsync(sessions, CancellationToken.None);
        pruning.IsCompleted.ShouldBeFalse();
        await Should.ThrowAsync<ClaudeCliException>(() => sessions.ListAsync(CancellationToken.None));

        (await pruning).ShouldBeTrue();
        (await state.ReadDescriptionsAsync()).Count.ShouldBe(1);
    }

    [Fact]
    public async Task OnlyLogAFailure()
    {
        state.FailDescriptionReads(new UnauthorizedAccessException("Access to the path is denied: Chase the flaky stock import"));
        LatestSessions sessions = new(new ClaudeCli(new FakeProcessRunner().AnswerAll(new ProcessResult(0, """[{"id":"81cdb0f9","sessionId":"81cdb0f9-1111-2222-3333-444455556666","cwd":"C:\\repos\\Northwind.Orders","kind":"background","startedAt":1761998400000,"name":"fix-123","state":"done"}]""", string.Empty)), @"C:\Users\me\.local\bin\claude.exe"));
        await sessions.ListAsync(CancellationToken.None);

        (await Pruning.AfterTheFirstListingAsync(sessions, CancellationToken.None)).ShouldBeFalse();

        Failed failed = log.Snapshot().Select(timed => timed.Event).ShouldHaveSingleItem().ShouldBeOfType<Failed>();
        failed.Failure.ToString().ShouldNotContain("flaky");
    }

    private SessionDescriptionPruning Pruning => new(state, clock, log);

    private static Session.Background ListedSession => new(SessionId.From("81cdb0f9-1111-2222-3333-444455556666"), ListedJob, Name, FolderPath.From(@"C:\repos\Northwind.Orders"), Fixtures.Noon, DisplayState.Working, new JobProcess.Running(100));

    private static ListedName Name => new ListedName.Named(SessionName.From("fix-123"));

    private Task DescribedDaysAgo(JobId job, int days) => state.WriteDescriptionAsync(new DescribedSession(job, SessionDescription.From("Chase the flaky stock import"), clock.GetUtcNow().AddDays(-days)));
}