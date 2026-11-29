using Source191.Cader.Domain;

namespace Source191.Cader.Application.Diagnostics;

/// <summary>The start facts the log records once and a problem report reads.</summary>
public sealed class StartFacts(ToolVersion tool, Version windows, Version runtime, int columns, int rows, DiagnosticLog log)
{
    public static readonly TimeSpan StartUpTime = TimeSpan.FromSeconds(5);

    public Started Current => Started.From(tool, new ClaudeVersionReport.NotRead(), windows, runtime, columns, rows);

    public Task<Started> RecordAsync(ClaudeVersionWatch claude, TimeProvider clock) => Task.FromResult(Record(new ClaudeVersionReport.NotRead()));

    public Started Record(ClaudeVersionReport claude)
    {
        Started start = Started.From(tool, claude, windows, runtime, columns, rows);
        log.Record(start);

        return start;
    }
}
