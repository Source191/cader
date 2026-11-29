using Source191.Cader.Ports;

namespace Source191.Cader.Application;

/// <summary>Claude Code's version, remembered with its executable's stamp.</summary>
public sealed class ClaudeVersionMemory(IClaudeVersionRecords records, IFolders folders, IClaudeCli claude, string executable)
{
    public async Task<ClaudeVersionWatch> RecallAsync(CancellationToken cancellationToken)
    {
        _ = folders.TryStampOf(executable, out _);
        _ = await records.ReadClaudeVersionAsync();

        return new ClaudeVersionWatch(claude.VersionAsync(cancellationToken));
    }
}
