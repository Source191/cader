using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Application.Reporting;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application.Reporting;

public sealed class ProblemReportShould
{
    private static readonly Started Start = new(new ToolVersion("0.17.0-preview.6"), new Version(2, 1, 312), new Version(10, 0, 26100), new Version(10, 0, 14), 120, 36);
    private static readonly ReportTitle Title = ReportTitle.From("Attach froze after Ctrl+Z");

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 10, 29, 12, 0, 0, TimeSpan.Zero));
    private readonly ProcessCounts counts = new();
    private readonly FakeCrashFile crashFile = new();
    private readonly DiagnosticLog log;

    public ProblemReportShould()
    {
        log = new DiagnosticLog(clock, []);
    }

    [Fact]
    public async Task StayWithinTheAddressLimitWhenTheCrashLineAloneIsTooLong()
    {
        string frames = string.Concat(Enumerable.Repeat(" < ScreenLoop.RunAsync (ScreenLoop.cs:42)", 400));
        crashFile.Write(CrashLine.At(new DateTimeOffset(2026, 10, 28, 9, 0, 1, TimeSpan.Zero)) + frames + "\n");

        ProblemReport report = await new ProblemReports(log, counts, crashFile, () => Start, TestSettings.Current(@"C:\Users\me\source\repos"), clock).BuildAsync();

        string fitted = report.FitWithin(Title, ProblemReport.AddressLimit);
        ProblemReportAddress.Length(Title, fitted).ShouldBeLessThanOrEqualTo(ProblemReport.AddressLimit);
        fitted.ShouldStartWith("Environment\n");
        fitted.ShouldEndWith("…\n(cut to fit the page address)");
    }

    /// <summary>Letters each take one character of the address, so the longest cut that fits fills it exactly.</summary>
    [Fact]
    public async Task CutTheCrashLineToFillTheWholeAddress()
    {
        crashFile.Write(CrashLine.At(new DateTimeOffset(2026, 10, 28, 9, 0, 1, TimeSpan.Zero)) + new string('x', 20_000) + "\n");

        ProblemReport report = await new ProblemReports(log, counts, crashFile, () => Start, TestSettings.Current(@"C:\Users\me\source\repos"), clock).BuildAsync();

        ProblemReportAddress.Length(Title, report.FitWithin(Title, ProblemReport.AddressLimit)).ShouldBe(ProblemReport.AddressLimit);
    }

    [Fact]
    public async Task FitWithinTheAddressLimit()
    {
        crashFile.Write(string.Join('\n', Enumerable.Range(0, 300).Select(index => $"2026-10-28T09:00:00.000Z view Sessions {index}")) + "\n2026-10-28T09:00:01.000Z failed Crash: InvalidOperationException at ScreenLoop.RunAsync (ScreenLoop.cs:42)\n");
        foreach (int index in Enumerable.Range(0, 500))
        {
            clock.Advance(TimeSpan.FromSeconds(1));
            log.Record(index % 50 == 0 ? new Failed(FailureSite.Effect, CodeName.For(typeof(Quit)), ExceptionSummary.From(new GitException("x", inUse: false))) : new ViewShown(ViewKind.Sessions));
        }

        string[] programs = ["status", "log", "branch", "rev-list"];
        foreach (string program in programs)
        {
            counts.Add(ChildCommand.For(new ProcessRequest("git", [program], WorkingFolder.Inherit)), 0, TimeSpan.FromMilliseconds(5));
            counts.Add(ChildCommand.For(new ProcessRequest("git", [program], WorkingFolder.Inherit)), 128, TimeSpan.FromMilliseconds(5));
        }

        ProblemReport report = await Reports().BuildAsync();
        string fitted = report.FitWithin(Title, ProblemReport.AddressLimit);

        ProblemReportAddress.Length(Title, fitted).ShouldBeLessThanOrEqualTo(ProblemReport.AddressLimit);
        fitted.ShouldStartWith("Environment\nCader 0.17.0-preview.6");
        fitted.Split('\n').Any(DiagnosticLine.IsCrashLine).ShouldBeTrue();
        fitted.ShouldContain($"2026-10-29T12:07:31.000Z [{Environment.ProcessId}] failed Effect Quit: GitException", customMessage: "the newest failure is kept");
        fitted.ShouldNotContain("view Sessions 0", customMessage: "the crash file's ordinary lines go first");
        fitted.ShouldContain("counts since start git status exit 128", customMessage: "non-zero counts outlast ordinary events");
        fitted.ShouldMatch(@"\n\(\d+ lines left out to fit the page address\)$");
    }

    [Fact]
    public async Task KeepEverythingWhenItFits()
    {
        log.Record(new ViewShown(ViewKind.Sessions));

        ProblemReport report = await Reports().BuildAsync();

        report.FitWithin(Title, ProblemReport.AddressLimit).ShouldBe(report.Text);
    }

    [Fact]
    public async Task DropOrdinaryEventsBeforeCountsAndCountsBeforeFailures()
    {
        log.Record(new ViewShown(ViewKind.Sessions));
        log.Record(new Failed(FailureSite.Load, null, ExceptionSummary.From(new GitException("x", inUse: false))));
        log.Record(new ViewShown(ViewKind.Worktrees));
        counts.Add(ChildCommand.For(new ProcessRequest("git", ["status"], WorkingFolder.Inherit)), 0, TimeSpan.FromMilliseconds(5));
        ProblemReport report = await Reports().BuildAsync();
        int withoutTwoEvents = ProblemReportAddress.Length(Title, report.Text) - Uri.EscapeDataString($"2026-10-29T12:00:00.000Z [{Environment.ProcessId}] view Sessions\n").Length - Uri.EscapeDataString($"2026-10-29T12:00:00.000Z [{Environment.ProcessId}] view Worktrees\n").Length + Uri.EscapeDataString("\n(2 lines left out to fit the page address)").Length;

        string fitted = report.FitWithin(Title, withoutTwoEvents);

        fitted.ShouldNotContain("view Sessions");
        fitted.ShouldNotContain("view Worktrees");
        fitted.ShouldContain("counts since start git status exit 0");
        fitted.ShouldContain("failed Load: GitException");
        fitted.ShouldEndWith("\n(2 lines left out to fit the page address)");
    }

    [Fact]
    public async Task FitTheTextThePreviewShowsWithRoomForTheLongestTitle()
    {
        foreach (int index in Enumerable.Range(0, 500))
        {
            log.Record(new ViewShown(ViewKind.Sessions));
        }

        ProblemReport report = await Reports().BuildAsync();

        ProblemReportAddress.Length(ReportTitle.From(new string('%', ReportTitle.MostCharacters)), report.Fitted).ShouldBeLessThanOrEqualTo(ProblemReport.AddressLimit);
        ProblemReportAddress.Length(Title, report.Fitted).ShouldBeLessThan(ProblemReport.AddressLimit);
    }

    private ProblemReports Reports()
    {
        return new ProblemReports(log, counts, crashFile, () => Start, TestSettings.Current(@"C:\Users\me\source\repos"), clock);
    }
}