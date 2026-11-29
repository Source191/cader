using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Application;

/// <summary>
/// Claude Code's version, remembered with its executable's length and last write time, which an update changes. While
/// they match the version is known at once and <c>claude --version</c> never runs; otherwise it runs on a pool thread
/// and a version it prints is remembered with the stamp read before it. An executable that cannot be stamped has its
/// version read every time and never remembered.
/// </summary>
public sealed class ClaudeVersionMemory(IClaudeVersionRecords records, IFolders folders, IClaudeCli claude, string executable)
{
    public async Task<ClaudeVersionWatch> RecallAsync(CancellationToken cancellationToken)
    {
        if (!folders.TryStampOf(executable, out FileStamp? stamp))
        {
            return new ClaudeVersionWatch(Task.Run(() => claude.VersionAsync(cancellationToken), CancellationToken.None));
        }

        return await records.ReadClaudeVersionAsync() is ClaudeVersionRecord.Remembered remembered && remembered.Executable == stamp
            ? new ClaudeVersionWatch(Task.FromResult<ClaudeVersionReport>(new ClaudeVersionReport.Printed(remembered.Version)))
            : new ClaudeVersionWatch(Task.Run(() => ReadAndRememberAsync(stamp, cancellationToken), CancellationToken.None));
    }

    private async Task<ClaudeVersionReport> ReadAndRememberAsync(FileStamp stamp, CancellationToken cancellationToken)
    {
        ClaudeVersionReport report = await claude.VersionAsync(cancellationToken);
        if (report is ClaudeVersionReport.Printed printed)
        {
            try
            {
                await records.WriteClaudeVersionAsync(new ClaudeVersionRecord.Remembered(stamp, printed.Text));
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // The version is still shown; the next start reads it again.
            }
        }

        return report;
    }
}
