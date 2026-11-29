namespace Source191.Cader.Domain;

/// <summary>
/// What changed from the running version up to the newest release, as the What's new dialogue before an update lists it:
/// the newest release's notes were never read, or the sections read from them, newest first (none when nothing is shown
/// in the range), or those sections with a preview's entries left unchecked against the running copy's own notes.
/// </summary>
public closed record ReleaseChanges
{
    /// <summary>No notes were recorded for the newest release.</summary>
    public sealed record Unread : ReleaseChanges;

    public sealed record Listed(IReadOnlyList<ReleaseSection> Sections) : ReleaseChanges;

    /// <summary>The running copy's own notes could not be read, so the preview's section may hold entries this copy already has.</summary>
    public sealed record ListedWithoutOwnNotes(IReadOnlyList<ReleaseSection> Sections) : ReleaseChanges;
}
