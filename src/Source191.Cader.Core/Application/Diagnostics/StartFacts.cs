using Source191.Cader.Domain;

namespace Source191.Cader.Application.Diagnostics;

/// <summary>
/// The start facts the log records once and a problem report reads. Claude Code's version in them is the one the watch
/// answers within <see cref="StartUpTime"/>: at once when it was remembered, else when <c>claude --version</c> answers,
/// else none, so the start record is never held back longer. Until it is recorded the facts carry no Claude version,
/// so a problem report never waits for it.
/// </summary>
public sealed class StartFacts(ToolVersion tool, Version windows, Version runtime, int columns, int rows, DiagnosticLog log)
{
    /// <summary>How long the start record waits for Claude Code's version.</summary>
    public static readonly TimeSpan StartUpTime = TimeSpan.FromSeconds(5);

    private readonly SharedSnapshot<Started> current = new(Started.From(tool, new ClaudeVersionReport.NotRead(), windows, runtime, columns, rows));

    public Started Current => current.Value;

    public async Task<Started> RecordAsync(ClaudeVersionWatch claude, TimeProvider clock) => Record(await claude.WithinAsync(StartUpTime, clock));

    /// <summary>Records the facts with the version given, for <c>cader here</c>, which shows none.</summary>
    public Started Record(ClaudeVersionReport claude)
    {
        Started start = Started.From(tool, claude, windows, runtime, columns, rows);
        current.Replace(start);
        log.Record(start);

        return start;
    }
}
