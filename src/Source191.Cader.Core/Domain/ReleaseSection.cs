namespace Source191.Cader.Domain;

/// <summary>A released version's section of the changelog, or a prerelease's new Unreleased entries (<see cref="ReleaseNotes.PreviewSection"/>): its entries in the order written.</summary>
public sealed record ReleaseSection(ReleaseVersion Version, IReadOnlyList<ReleaseEntry> Entries);