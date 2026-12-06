using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Application;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application;

public sealed class UpdateWatchShould : IDisposable
{
    private readonly InMemoryState state = new();
    private readonly FakePackageVersions packages = new(["0.9.0"]);
    private readonly FakeTimeProvider clock = new(Fixtures.Noon);
    private readonly CancellationTokenSource closing = new();
    private readonly DiagnosticLog log;
    private readonly Announcements announcements = new();

    public UpdateWatchShould()
    {
        log = new DiagnosticLog(clock, []);
    }

    [Fact]
    public async Task AskOnceADayWhileTheConsoleStaysOpen()
    {
        UpdateCheck updates = Check(enabled: true);
        Task watching = Watch(updates);
        packages.Calls.ShouldBe(1);
        packages.Answer = new VersionListing.Listed(["0.9.0", "0.10.0"]);

        clock.Advance(TimeSpan.FromHours(25));
        await Until(() => updates.Status is UpdateStatus.Available);
        await CloseAsync(watching);

        packages.Calls.ShouldBe(2);
        announcements.Take().ShouldBe(new StatusMessage.NewerReleaseFound(ReleaseVersions.Version("0.10.0")));
    }

    [Fact]
    public async Task TryAgainTheHourAfterAFailedRequest()
    {
        packages.Answer = new VersionListing.NothingLearned();
        Task watching = Watch(Check(enabled: true));
        packages.Calls.ShouldBe(1);

        clock.Advance(TimeSpan.FromHours(1));
        await Until(() => packages.Calls == 2);

        await CloseAsync(watching);
    }

    [Fact]
    public async Task RecordAFaultAndTryAgainTheHourAfter()
    {
        packages.BeforeAnswer = Task.FromException(new InvalidOperationException("the state folder refused"));
        Task watching = Watch(Check(enabled: true));

        clock.Advance(TimeSpan.FromHours(1));
        await Until(() => log.Snapshot().Count == 2);
        await CloseAsync(watching);

        IReadOnlyList<Failed> failures = [.. log.Snapshot().Select(timed => timed.Event).OfType<Failed>()];
        failures.ShouldAllBe(failed => failed.Site == FailureSite.UpdateCheck);
        failures.ShouldAllBe(failed => !failed.Failure.ToString().Contains("refused", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AskNothingWhileTheCheckIsOff()
    {
        int checks = 0;
        UpdateCheck off = new(new ToolVersion("0.9.0"), UpdateChannel.Stable, () => Interlocked.Increment(ref checks) == 0, state, packages, new PackagedNotes(new ToolVersion("0.9.0"), new FakePackagedReleaseNotes(), log), announcements, clock);
        Task watching = Watch(off);

        await Until(() => Interlocked.CompareExchange(ref checks, 0, 0) >= 1);
        clock.Advance(TimeSpan.FromHours(25));
        await Until(() => Interlocked.CompareExchange(ref checks, 0, 0) >= 2);
        await CloseAsync(watching);

        packages.Calls.ShouldBe(0);
    }

    [Fact]
    public async Task EndAsTheConsoleClosesOnceItsFirstCheckIsDone()
    {
        TaskCompletionSource held = new(TaskCreationOptions.RunContinuationsAsynchronously);
        packages.BeforeAnswer = held.Task;
        UpdateCheck updates = Check(enabled: true);
        Task watching = Watch(updates);
        await closing.CancelAsync();
        watching.IsCompleted.ShouldBeFalse();

        held.SetResult();
        await watching;

        updates.Status.ShouldBe(new UpdateStatus.UpToDate(ReleaseVersions.Version("0.9.0")));
    }

    public void Dispose()
    {
        closing.Dispose();
    }

    private UpdateCheck Check(bool enabled)
    {
        return new UpdateCheck(new ToolVersion("0.9.0"), UpdateChannel.Stable, () => enabled, state, packages, new PackagedNotes(new ToolVersion("0.9.0"), new FakePackagedReleaseNotes(), log), announcements, clock);
    }

    private Task Watch(UpdateCheck updates)
    {
        return new UpdateWatch(updates, clock, log).RunAsync(closing.Token, CancellationToken.None);
    }

    private async Task CloseAsync(Task watching)
    {
        await closing.CancelAsync();
        await watching;
    }

    /// <summary>A tick is heard on a pool thread, so a fact about it waits for what the tick does.</summary>
    private static async Task Until(Func<bool> done)
    {
        for (int attempt = 0; attempt < 500 && !done(); attempt++)
        {
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }

        done().ShouldBeTrue();
    }

    [Fact]
    public async Task EndQuietlyWhenTheConsoleClosesDuringAnHourlyCheck()
    {
        Task watching = Watch(Check(enabled: true));
        await Until(() => packages.Calls >= 1);
        packages.BeforeAnswer = new TaskCompletionSource().Task;

        clock.Advance(TimeSpan.FromHours(25));
        await Until(() => packages.Calls >= 2);
        await CloseAsync(watching);

        log.Snapshot().Select(timed => timed.Event).OfType<Failed>().ShouldBeEmpty();
    }
}