using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application.Diagnostics;

public sealed class PerformanceCountsShould
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 11, 1, 9, 0, 0, TimeSpan.Zero));
    private readonly RecordingSink sink = new();
    private readonly FakeCrashFile crashFile = new();
    private readonly DiagnosticLog log;
    private readonly PerformanceCounts counts;

    public PerformanceCountsShould()
    {
        log = new DiagnosticLog(clock, [sink]);
        counts = new PerformanceCounts(new ProcessCounts(), new RefreshCounts(clock, log), new StallCounts(), new DurationSample(), new OwnProcessMeter(new FakeProcessRegistry(), Environment.ProcessId));
    }

    [Fact]
    public void WriteTheDrawCounts()
    {
        foreach (int draw in Enumerable.Range(0, 2000))
        {
            counts.Draws.Add(TimeSpan.FromMilliseconds(draw % 100 == 99 ? 40 : 3));
        }

        string line = $"2026-11-01T09:10:00.000Z [{Environment.ProcessId}] draws since start console: 2000 runs, median 3 ms, p95 3 ms, longest 40 ms";

        using (new PeriodicCounts(clock, log, counts))
        {
            clock.Advance(PeriodicCounts.Every);
        }

        new CrashRecorder(log, counts, crashFile, clock).Record(new InvalidOperationException());

        sink.Lines.ShouldContain(line);
        (crashFile.Written ?? string.Empty).Split('\n').ShouldContain(line);
    }

    [Fact]
    public void WriteOneDrawInTheSingular()
    {
        counts.Draws.Add(TimeSpan.FromMilliseconds(3));

        DiagnosticLine.Render(counts, clock.GetUtcNow()).ShouldContain($"2026-11-01T09:00:00.000Z [{Environment.ProcessId}] draws since start console: 1 run, median 3 ms, p95 3 ms, longest 3 ms");
    }

    [Fact]
    public void LeaveTheDrawCountsOutBeforeTheFirstDraw()
    {
        DiagnosticLine.Render(counts, clock.GetUtcNow()).ShouldNotContain(line => line.Contains(" draws since start ", StringComparison.Ordinal));
    }
}