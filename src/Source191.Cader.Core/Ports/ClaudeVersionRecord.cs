namespace Source191.Cader.Ports;

/// <summary>The Claude Code version last read: none (or a record that cannot be read), or the version with the stamp of the executable that printed it, never its path.</summary>
public abstract record ClaudeVersionRecord
{
    public sealed record None : ClaudeVersionRecord;

    public sealed record Remembered(FileStamp Executable, string Version) : ClaudeVersionRecord;
}
