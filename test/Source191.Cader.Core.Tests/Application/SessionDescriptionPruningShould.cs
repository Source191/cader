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
    public async Task ForgetOneNotListedForMoreThanThirtyDays()
    {
        await DescribedDaysAgo(Gone, 31);
        await DescribedDaysAgo(ListedJob, 31);

        await Pruning.PruneAsync([ListedSession]);

        (await state.ReadDescriptionsAsync()).Select(described => described.Job).ShouldBe([ListedJob]);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(30)]
    public async Task KeepOneNotListedForThirtyDaysOrLess(int days)
    {
        await DescribedDaysAgo(Gone, days);

        await Pruning.PruneAsync([ListedSession]);

        (await state.ReadDescriptionsAsync()).Count.ShouldBe(1);
    }

    [Fact]
    public async Task ForgetNothingWhenNothingIsListed()
    {
        await DescribedDaysAgo(Gone, 300);

        await Pruning.PruneAsync([]);

        (await state.ReadDescriptionsAsync()).Count.ShouldBe(1);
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