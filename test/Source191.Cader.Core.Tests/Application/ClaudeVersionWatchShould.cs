using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Application;
using Source191.Cader.Domain;

namespace Source191.Cader.Core.Tests.Application;

public sealed class ClaudeVersionWatchShould
{
    private static readonly TimeSpan StartUpTime = TimeSpan.FromSeconds(5);

    private readonly TaskCompletionSource<ClaudeVersionReport> read = new();
    private readonly FakeTimeProvider clock = new(Fixtures.Noon);

    [Fact]
    public void AnswerBeingReadUntilTheVersionArrives()
    {
        ClaudeVersionWatch watch = new(read.Task);

        watch.Current.ShouldBe(new ClaudeCodeVersion.BeingRead());
    }

    [Fact]
    public async Task AnswerAVersionThatArrivesAfterTheStartUpTime()
    {
        ClaudeVersionWatch watch = new(read.Task);
        Task<ClaudeVersionReport> atStartUp = watch.WithinAsync(StartUpTime, clock);
        clock.Advance(TimeSpan.FromSeconds(8));
        (await atStartUp).ShouldBe(new ClaudeVersionReport.NotRead());

        read.SetResult(new ClaudeVersionReport.Printed("2.1.330"));

        (await watch.WithinAsync(StartUpTime, clock)).ShouldBe(new ClaudeVersionReport.Printed("2.1.330"));
        watch.Current.ShouldBe(new ClaudeCodeVersion.Reported("2.1.330"));
    }

    [Fact]
    public void AnswerUnknownWhenTheReadFails()
    {
        read.SetResult(new ClaudeVersionReport.NotRead());

        ClaudeVersionWatch watch = new(read.Task);

        watch.Current.ShouldBe(new ClaudeCodeVersion.Unknown());
    }

    [Fact]
    public void JudgeItAgainstTheMinimum()
    {
        read.SetResult(new ClaudeVersionReport.Printed("2.1.302"));

        ClaudeVersionWatch watch = new(read.Task);

        watch.Current.ShouldBe(new ClaudeCodeVersion.BelowMinimum(ReleaseVersion.From("2.1.302"), ClaudeCodeSupport.Minimum));
    }

    [Fact]
    public async Task AnswerTheReportReadWithinTheStartUpTime()
    {
        ClaudeVersionWatch watch = new(read.Task);
        Task<ClaudeVersionReport> waiting = watch.WithinAsync(StartUpTime, clock);

        clock.Advance(TimeSpan.FromSeconds(2));
        read.SetResult(new ClaudeVersionReport.Printed("2.1.330"));

        (await waiting).ShouldBe(new ClaudeVersionReport.Printed("2.1.330"));
    }

    [Fact]
    public async Task WaitAtMostTheStartUpTime()
    {
        ClaudeVersionWatch watch = new(read.Task);
        Task<ClaudeVersionReport> waiting = watch.WithinAsync(StartUpTime, clock);
        bool completedBeforeTheLimit = waiting.IsCompleted;

        clock.Advance(StartUpTime);

        completedBeforeTheLimit.ShouldBeFalse();
        (await waiting.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken)).ShouldBe(new ClaudeVersionReport.NotRead());
        watch.Current.ShouldBe(new ClaudeCodeVersion.BeingRead());
    }
}