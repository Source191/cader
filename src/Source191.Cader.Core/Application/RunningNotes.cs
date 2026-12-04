using Source191.Cader.Domain;

namespace Source191.Cader.Application;

/// <summary>The installed notes as the update key shows them with nothing to update.</summary>
public closed record RunningNotes
{
    /// <summary>The notes were read, and the running version is the one they are shown for.</summary>
    public sealed record Read(ReleaseVersion Running, ReleaseNotes Notes) : RunningNotes;

    /// <summary>The start has not read them yet.</summary>
    public sealed record NotRead : RunningNotes;

    /// <summary>The file was missing, held no release, or the running version cannot be read.</summary>
    public sealed record Unreadable : RunningNotes;
}
