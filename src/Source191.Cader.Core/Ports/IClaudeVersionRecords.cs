namespace Source191.Cader.Ports;

/// <summary>The Claude Code version last read, so a start with the same executable shows it without running <c>claude --version</c>.</summary>
public interface IClaudeVersionRecords
{
    Task<ClaudeVersionRecord> ReadClaudeVersionAsync();

    Task WriteClaudeVersionAsync(ClaudeVersionRecord.Remembered record);
}
