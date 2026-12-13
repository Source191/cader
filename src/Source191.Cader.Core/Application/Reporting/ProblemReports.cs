using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Application.Reporting;

/// <summary>
/// Builds a problem report from what the console already records and nothing else: the start facts as they are when it is built, the shape of the
/// settings (the editor preset, whether update checks are on, how many roots), the last crash, the diagnostic log and
/// the child program counts. No path, name or typed text is read here.
/// </summary>
public sealed class ProblemReports(DiagnosticLog log, ProcessCounts counts, ICrashFile crashFile, Func<Started> start, CurrentSettings settings, TimeProvider clock)
{
    private const int CrashBand = 0;
    private const int OrdinaryBand = 100_000;
    private const int ExitZeroBand = 200_000;
    private const int FailureBand = 300_000;

    /// <summary>The title a report takes when its title box is left blank.</summary>
    public ReportTitle DefaultTitle => ReportTitle.From(Wording.DefaultReportTitle(start().Tool));

    public async Task<ProblemReport> BuildAsync()
    {
        LastCrash crash = await crashFile.ReadAsync();
        List<ReportLine> lines = [Kept("Environment"), Kept(DiagnosticLine.Environment(start())), Kept(SettingsLine()), Kept(string.Empty), .. CrashBlock(crash)];
        lines.AddRange([Kept("Recent events"), .. EventLines(), Kept(string.Empty), Kept("Child program counts"), .. CountLines()]);

        return new ProblemReport(lines, crash is LastCrash.Recorded);
    }

    /// <summary>The "Last crash" block, only when the crash file holds one.</summary>
    private static IEnumerable<ReportLine> CrashBlock(LastCrash crash)
    {
        return crash switch
        {
            LastCrash.Recorded recorded => [Kept("Last crash"), .. CrashLines(recorded.Text), Kept(string.Empty)],
            LastCrash.None => [],
        };
    }

    private string SettingsLine()
    {
        Domain.Settings current = settings.Value;
        int roots = current.RepositoryRoots.Count;

        return $"Settings: editor {current.Editor.Preset}, update checks {(current.CheckForUpdates ? "on" : "off")}, {roots} repository {(roots == 1 ? "root" : "roots")}";
    }

    private static IEnumerable<ReportLine> CrashLines(string crash) => crash.Split('\n', StringSplitOptions.RemoveEmptyEntries)
        .Select((line, index) => new ReportLine(line, DiagnosticLine.IsCrashLine(line) ? ReportLine.Never : CrashBand + index));

    private IEnumerable<ReportLine> EventLines() => log.Snapshot()
        .Select((timed, index) => new ReportLine(DiagnosticLine.Render(timed), (timed.Event is Failed or ProcessFailedToStart ? FailureBand : OrdinaryBand) + index));

    /// <summary>Each count line from one snapshot, banded by its own exit code: runs keep being counted while a report is built.</summary>
    private IEnumerable<ReportLine> CountLines()
    {
        DateTimeOffset at = clock.GetUtcNow();

        return counts.Snapshot().Select((count, index) => new ReportLine(DiagnosticLine.Render(count, at), (count.ExitCode == 0 ? ExitZeroBand : FailureBand + 50_000) + index));
    }

    private static ReportLine Kept(string text) => new(text, ReportLine.Never);
}