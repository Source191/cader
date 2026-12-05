using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.TestDoubles;

/// <summary>Claude Code's trust records as a test sets them: unknown until answered, or a failure the next read throws.</summary>
public sealed class FakeClaudeTrust : IClaudeTrust
{
    private WorkspaceTrust trust = new WorkspaceTrust.Unknown();
    private Exception? failure;

    public int Reads { get; private set; }

    /// <summary>Trusts exactly these folders, and so every folder under them.</summary>
    public FakeClaudeTrust Trusting(params string[] folders)
    {
        trust = new WorkspaceTrust.Known([.. folders.Select(FolderPath.From)]);
        return this;
    }

    /// <summary>Every read throws this, as a locked or malformed file would.</summary>
    public FakeClaudeTrust Failing(Exception exception)
    {
        failure = exception;
        return this;
    }

    public Task<WorkspaceTrust> ReadAsync()
    {
        Reads++;

        return failure is Exception thrown ? Task.FromException<WorkspaceTrust>(thrown) : Task.FromResult(trust);
    }
}