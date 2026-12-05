using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Application.Launch;

/// <summary>
/// The trust the wizard marks its choices by, read as it opens. A record file that cannot be read or is not JSON marks nothing,
/// and the failure is recorded as its exception's type and frames alone, never the file's path or anything in it.
/// </summary>
public sealed class TrustRecords(IClaudeTrust claude, DiagnosticLog log)
{
    public Task<WorkspaceTrust> ReadAsync() => Attempt.RunAsync(
        log,
        FailureSite.TrustRecords,
        CodeName.For(typeof(IClaudeTrust)),
        claude.ReadAsync,
        failure => failure is IOException or UnauthorizedAccessException or InvalidDataException,
        _ => new WorkspaceTrust.Unknown());
}