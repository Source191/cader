using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Application;

/// <summary>
/// The release notes inside the installed tool, read once per run off the UI thread and shared: the start and the update
/// check await <see cref="LoadAsync"/>, and the update key reads <see cref="Shown"/>, which never waits. Notes missing or
/// holding no release are <see cref="ReleaseNotes.None"/>; a failed read is logged once.
/// </summary>
public sealed class PackagedNotes(ToolVersion running, IPackagedReleaseNotes packaged, DiagnosticLog log)
{
    private readonly SharedSnapshot<RunningNotes> shown = new(new RunningNotes.NotRead());
    private readonly Lazy<Task<ReleaseNotes>> load = new(() => ReadAsync(running, packaged, log));

    /// <summary>The notes for the running version once read; not read yet, or unreadable.</summary>
    public RunningNotes Shown => shown.Value;

    /// <summary>The notes, read from the file the first time only.</summary>
    public async Task<ReleaseNotes> LoadAsync()
    {
        ReleaseNotes notes = await load.Value;
        shown.Replace(notes != ReleaseNotes.None && ReleaseVersion.TryParse(running.Text, out ReleaseVersion? version)
            ? new RunningNotes.Read(version, notes)
            : new RunningNotes.Unreadable());

        return notes;
    }

    private static async Task<ReleaseNotes> ReadAsync(ToolVersion running, IPackagedReleaseNotes packaged, DiagnosticLog log)
    {
        if (await packaged.ReadAsync() is PackageNotes.Read text && ReleaseNotes.TryParse(text.Text, out ReleaseNotes? notes))
        {
            return notes;
        }

        log.Record(new PackagedNotesUnreadable(running));

        return ReleaseNotes.None;
    }
}
