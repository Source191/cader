using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Application;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Domain;

namespace Source191.Cader.Core.Tests.Application.Diagnostics;

public sealed class StartFactsShould
{
    private static readonly ToolVersion Tool = new("0.22.0");
    private static readonly Version Windows = new(10, 0, 26100, 0);
    private static readonly Version Runtime = new(11, 0, 0);

    private readonly FakeTimeProvider clock = new(Fixtures.Noon);
    private readonly DiagnosticLog log;
    private readonly StartFacts facts;

    public StartFactsShould()
    {
        log = new DiagnosticLog(clock, []);
        facts = new StartFacts(Tool, Windows, Runtime, 120, 36, log);
    }

    private IReadOnlyList<Started> Recorded => [.. log.Snapshot().Select(timed => timed.Event).OfType<Started>()];

    [Fact]
    public async Task RecordTheRememberedVersionAtOnce()
    {
        ClaudeVersionWatch remembered = new(Task.FromResult<ClaudeVersionReport>(new ClaudeVersionReport.Printed("2.1.330")));

        Task<Started> recording = facts.RecordAsync(remembered, clock);

        recording.IsCompleted.ShouldBeTrue();
        (await recording).ShouldBe(new Started(Tool, new Version(2, 1, 330), Windows, Runtime, 120, 36));
        Recorded.ShouldBe([await recording]);
        facts.Current.ShouldBe(await recording);
    }

    [Fact]
    public async Task RecordTheVersionReadWithinFiveSeconds()
    {
        TaskCompletionSource<ClaudeVersionReport> read = new();
        Task<Started> recording = facts.RecordAsync(new ClaudeVersionWatch(read.Task), clock);

        clock.Advance(TimeSpan.FromSeconds(4));
        read.SetResult(new ClaudeVersionReport.Printed("2.1.330"));

        (await recording).ClaudeCode.ShouldBe(new Version(2, 1, 330));
    }

    [Fact]
    public async Task RecordUnknownAfterFiveSecondsWithoutAnAnswer()
    {
        TaskCompletionSource<ClaudeVersionReport> read = new();
        Task<Started> recording = facts.RecordAsync(new ClaudeVersionWatch(read.Task), clock);
        bool recordedBeforeFiveSeconds = recording.IsCompleted;

        clock.Advance(StartFacts.StartUpTime);
        Started start = await recording.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
        read.SetResult(new ClaudeVersionReport.Printed("2.1.330"));

        recordedBeforeFiveSeconds.ShouldBeFalse();
        start.ShouldBe(new Started(Tool, null, Windows, Runtime, 120, 36));
        Recorded.ShouldBe([start]);
    }

    [Fact]
    public void AnswerNoVersionUntilRecorded()
    {
        TaskCompletionSource<ClaudeVersionReport> read = new();
        _ = facts.RecordAsync(new ClaudeVersionWatch(read.Task), clock);

        facts.Current.ShouldBe(new Started(Tool, null, Windows, Runtime, 120, 36));
        Recorded.ShouldBeEmpty();
    }
}
