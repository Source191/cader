using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Adapters.Git;
using Source191.Cader.Application;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application;

/// <summary>The prune after a scan over a scripted git and a fake clock: once per repository, at most once an hour.</summary>
public sealed class OriginPrunerShould
{
    private static readonly FolderPath Orders = FolderPath.From(@"C:\Users\me\source\repos\Northwind.Orders");
    private static readonly FolderPath Billing = FolderPath.From(@"C:\Users\me\source\repos\Northwind.Billing");

    private readonly FakeTimeProvider clock = new(Fixtures.Noon);
    private readonly FakeProcessRunner processes = new FakeProcessRunner().AnswerAll(new ProcessResult(0, string.Empty, string.Empty));
    private readonly DiagnosticLog log;
    private readonly OriginPruner pruner;

    public OriginPrunerShould()
    {
        log = new DiagnosticLog(clock, []);
        pruner = new OriginPruner(new GitCli(processes, "git", new FakeTimeProvider(Fixtures.Noon)), clock, log);
    }

    [Fact]
    public async Task PruneEachRepositoryOnce()
    {
        await pruner.PruneDueAsync([Orders, Orders, Billing]);

        PrunedFolders().ShouldBe([Orders.Value, Billing.Value], ignoreOrder: true);
    }

    [Fact]
    public async Task WaitAnHourAfterAnAttempt()
    {
        // Each prune takes ten minutes, so the hour counts from the attempt only if it is claimed before git runs.
        processes.OnRun = _ => clock.Advance(TimeSpan.FromMinutes(10));
        await pruner.PruneDueAsync([Orders]);
        clock.Advance(TimeSpan.FromMinutes(49));
        await pruner.PruneDueAsync([Orders]);

        PrunedFolders().Count.ShouldBe(1);

        clock.Advance(TimeSpan.FromMinutes(1));
        await pruner.PruneDueAsync([Orders]);

        PrunedFolders().ShouldBe([Orders.Value, Orders.Value]);
    }

    [Fact]
    public async Task WaitAnHourAfterAFailure()
    {
        processes.AnswerAll(new ProcessResult(128, string.Empty, @"fatal: could not read Username for 'https://github.com': terminal prompts disabled"));

        Task pruned = pruner.PruneDueAsync([Orders]);
        await pruned;
        clock.Advance(TimeSpan.FromMinutes(59));
        await pruner.PruneDueAsync([Orders]);

        pruned.IsCompletedSuccessfully.ShouldBeTrue();
        PrunedFolders().Count.ShouldBe(1);
        Failed failed = log.Snapshot().Single().Event.ShouldBeOfType<Failed>();
        failed.Site.ShouldBe(FailureSite.BackgroundTask);
        failed.What.ShouldBe(CodeName.For(typeof(OriginPruner)));

        clock.Advance(TimeSpan.FromMinutes(1));
        await pruner.PruneDueAsync([Orders]);

        PrunedFolders().Count.ShouldBe(2);
        log.Snapshot().Count.ShouldBe(1, "a repository that keeps failing is recorded once");
    }

    [Theory]
    [MemberData(nameof(StartAndTimeFailures))]
    public async Task RecordATimedOutPruneOnceAsAFailure(Exception failure)
    {
        processes.Throw(request => request.Arguments.Contains("prune"), failure);

        Task pruned = pruner.PruneDueAsync([Orders]);
        await pruned.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing | ConfigureAwaitOptions.ContinueOnCapturedContext);
        clock.Advance(RefreshTimes.OriginPrune);
        await pruner.PruneDueAsync([Orders]).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing | ConfigureAwaitOptions.ContinueOnCapturedContext);

        pruned.IsCompletedSuccessfully.ShouldBeTrue();
        log.Snapshot().ShouldHaveSingleItem().Event.ShouldBeOfType<Failed>().What.ShouldBe(CodeName.For(typeof(OriginPruner)));
    }

    public static TheoryData<Exception> StartAndTimeFailures => [new ProcessTimedOutException("git", TimeSpan.FromMinutes(1)), new System.ComponentModel.Win32Exception(2, "The system cannot find the file specified")];

    [Fact]
    public async Task ClaimARepositoryOnceWhenTwoCallsOverlap()
    {
        TaskCompletionSource held = new(TaskCreationOptions.RunContinuationsAsynchronously);
        processes.WhileRunning = _ => held.Task;

        Task first = pruner.PruneDueAsync([Orders]);
        Task second = pruner.PruneDueAsync([Orders]);
        held.SetResult();
        await Task.WhenAll(first, second);

        PrunedFolders().ShouldBe([Orders.Value]);
    }

    private IReadOnlyList<string> PrunedFolders()
    {
        return [.. processes.CapturedRequests
            .Where(request => request.Arguments.SequenceEqual(["remote", "prune", "origin"]))
            .Select(request => request.WorkingDirectory.ShouldBeOfType<WorkingFolder.At>().Path)];
    }
}