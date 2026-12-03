using Source191.Cader.Domain;

namespace Source191.Cader.Ports;

/// <summary>
/// Claude Code's own record of the folders it trusts, read and never written. Answers <see cref="WorkspaceTrust.Unknown"/>
/// when there is no record file or no trust flag in it; throws <see cref="IOException"/> or <see cref="UnauthorizedAccessException"/>
/// when the file cannot be read and <see cref="InvalidDataException"/> when it is not JSON.
/// </summary>
public interface IClaudeTrust
{
    Task<WorkspaceTrust> ReadAsync();
}