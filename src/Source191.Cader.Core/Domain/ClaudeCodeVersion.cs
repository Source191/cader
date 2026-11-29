namespace Source191.Cader.Domain;

/// <summary>What the console makes of the Claude Code version: still being read, nothing read, a version to show as it is, or one older than the minimum.</summary>
public abstract record ClaudeCodeVersion
{
    public sealed record BeingRead : ClaudeCodeVersion;

    public sealed record Unknown : ClaudeCodeVersion;

    /// <summary>At or above the minimum, or a version the console cannot compare, shown as the CLI printed it.</summary>
    public sealed record Reported(string Text) : ClaudeCodeVersion;

    public sealed record BelowMinimum(ReleaseVersion Installed, ReleaseVersion Minimum) : ClaudeCodeVersion;
}