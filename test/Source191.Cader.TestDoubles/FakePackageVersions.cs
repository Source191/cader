using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.TestDoubles;

/// <summary>
/// The winget community repository and GitHub as a test sets them: a version listing, or nothing learned for a failed or slow request, and how often it was
/// asked; release notes per version (nothing learned for a version without notes), with every version they were asked for.
/// </summary>
public sealed class FakePackageVersions(VersionListing answer) : IPackageVersions
{
    public FakePackageVersions(IReadOnlyList<string> versions)
        : this(new VersionListing.Listed(versions))
    {
    }

    public VersionListing Answer { get; set; } = answer;

    /// <summary>What each listing waits for before it answers.</summary>
    public Task BeforeAnswer { get; set; } = Task.CompletedTask;

    public int Calls { get; private set; }

    public string? LastPackageId { get; private set; }

    /// <summary>The notes text each version answers with.</summary>
    public Dictionary<string, string> Notes { get; } = [];

    /// <summary>The versions whose notes were asked for, in order.</summary>
    public List<ReleaseVersion> NotesAskedFor { get; } = [];

    public async Task<VersionListing> ListAsync(string packageId, CancellationToken cancellationToken)
    {
        Calls++;
        LastPackageId = packageId;

        await BeforeAnswer.WaitAsync(cancellationToken);

        return Answer;
    }

    public Task<PackageNotes> NotesAsync(string packageId, ReleaseVersion version, CancellationToken cancellationToken)
    {
        NotesAskedFor.Add(version);

        return Task.FromResult<PackageNotes>(Notes.TryGetValue(version.ToString(), out string? text) ? new PackageNotes.Read(text) : new PackageNotes.NothingLearned());
    }
}