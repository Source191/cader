using Source191.Cader.Domain;

namespace Source191.Cader.Application;

/// <summary>
/// Claude Code's version as it arrives: being read until <c>claude --version</c> answers, however late, then the version
/// judged against the minimum, or unknown for a read that answered none. <see cref="Current"/> is read from any thread;
/// a read that has already answered, such as a remembered version, is known from the start.
/// </summary>
public sealed class ClaudeVersionWatch
{
    private readonly SharedSnapshot<ClaudeCodeVersion> current = new(new ClaudeCodeVersion.BeingRead());
    private readonly Task<ClaudeVersionReport> settled;

    public ClaudeVersionWatch(Task<ClaudeVersionReport> read)
    {
        settled = SettleAsync(read);
    }

    public ClaudeCodeVersion Current => current.Value;

    /// <summary>The report once the read has answered, or <see cref="ClaudeVersionReport.NotRead"/> when it has not within <paramref name="limit"/>; the read goes on either way.</summary>
    public async Task<ClaudeVersionReport> WithinAsync(TimeSpan limit, TimeProvider clock)
    {
        try
        {
            return await settled.WaitAsync(limit, clock);
        }
        catch (TimeoutException)
        {
            return new ClaudeVersionReport.NotRead();
        }
    }

    private async Task<ClaudeVersionReport> SettleAsync(Task<ClaudeVersionReport> read)
    {
        ClaudeVersionReport report = await read;
        current.Replace(ClaudeCodeSupport.Check(report));

        return report;
    }
}
