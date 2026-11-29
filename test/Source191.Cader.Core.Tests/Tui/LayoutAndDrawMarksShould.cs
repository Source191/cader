using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.TestDoubles;
using Source191.Cader.Tui;

namespace Source191.Cader.Core.Tests.Tui;

public sealed class LayoutAndDrawMarksShould
{
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 11, 29, 10, 0, 0, TimeSpan.Zero));
    private readonly DurationSample draws = new();
    private readonly DiagnosticLog log;
    private readonly Heartbeat heartbeat;
    private readonly LayoutAndDrawMarks marks;

    public LayoutAndDrawMarksShould()
    {
        log = new DiagnosticLog(clock, []);
        heartbeat = new Heartbeat(clock, () => TimeSpan.Zero, new StallCounts(), log);
        marks = new LayoutAndDrawMarks(heartbeat, draws);
        heartbeat.Beat();
    }

    [Fact]
    public void NameTerminalGuisLayoutAndDrawing()
    {
        LayoutAndDrawMarks.LayoutWork.ToString().ShouldBe("View.Layout");
        LayoutAndDrawMarks.DrawWork.ToString().ShouldBe("View.Draw");
    }

    [Fact]
    public void NameAFreezeWhileDrawingAndCountTheDraw()
    {
        marks.DrawBegun();
        Advance(840);
        marks.PassEnded();
        BeatAfter(310);

        log.Snapshot().Select(timed => timed.Event).ShouldBe([new UiThreadStalledRunning(TimeSpan.FromMilliseconds(900), LayoutAndDrawMarks.DrawWork, TimeSpan.FromMilliseconds(840), TimeSpan.Zero)]);
        draws.Figures().ShouldBe(new DurationFigures(1, TimeSpan.FromMilliseconds(840), TimeSpan.FromMilliseconds(840), TimeSpan.FromMilliseconds(840)));
    }

    [Fact]
    public void TimeADrawFromTheFirstOfTheEventsThatBeginIt()
    {
        marks.DrawBegun();
        Advance(4);
        marks.DrawBegun();
        Advance(20);
        marks.PassEnded();

        draws.Figures().ShouldBe(new DurationFigures(1, TimeSpan.FromMilliseconds(24), TimeSpan.FromMilliseconds(24), TimeSpan.FromMilliseconds(24)), "the window's clear and its SubViews both begin a draw, and only the first counts");
    }

    [Fact]
    public void NameAFreezeWhileLayingOutWithoutCountingADraw()
    {
        marks.LayoutBegun();
        Advance(700);
        marks.LayoutEnded();
        marks.PassEnded();
        BeatAfter(150);

        log.Snapshot().Select(timed => timed.Event).ShouldBe([new UiThreadStalledRunning(TimeSpan.FromMilliseconds(600), LayoutAndDrawMarks.LayoutWork, TimeSpan.FromMilliseconds(700), TimeSpan.Zero)]);
        draws.Figures().ShouldBe(DurationFigures.None, "a pass that only laid out drew nothing");
    }

    [Fact]
    public void LayOutAndDrawInOnePass()
    {
        marks.LayoutBegun();
        Advance(2);
        marks.LayoutEnded();
        marks.DrawBegun();
        Advance(30);
        marks.PassEnded();

        draws.Figures().Longest.ShouldBe(TimeSpan.FromMilliseconds(30));
    }

    [Fact]
    public void MarkADrawWithoutAllocating()
    {
        Allocations.Of(() =>
        {
            marks.LayoutBegun();
            marks.LayoutEnded();
            marks.DrawBegun();
            marks.PassEnded();
        }).ShouldBe(0);
    }

    private void Advance(int milliseconds)
    {
        clock.Advance(TimeSpan.FromMilliseconds(milliseconds));
    }

    private void BeatAfter(int milliseconds)
    {
        Advance(milliseconds);
        heartbeat.Beat();
    }
}
