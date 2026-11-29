using Source191.Cader.Domain;

namespace Source191.Cader.Application;

/// <summary>Claude Code's version as it arrives.</summary>
public sealed class ClaudeVersionWatch(Task<ClaudeVersionReport> read)
{
    public ClaudeCodeVersion Current => read.IsFaulted ? new ClaudeCodeVersion.Unknown() : new ClaudeCodeVersion.BeingRead();

    public Task<ClaudeVersionReport> WithinAsync(TimeSpan limit, TimeProvider clock) => read.IsFaulted ? read : Task.FromResult<ClaudeVersionReport>(new ClaudeVersionReport.NotRead());
}
