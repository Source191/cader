using System.Diagnostics.CodeAnalysis;

namespace Source191.Cader.Domain;

/// <summary>
/// The release notes the console shows, read from the changelog (at a release's tag on GitHub, and the file beside the
/// installed program): a narrow
/// <see href="https://keepachangelog.com/">Keep a Changelog</see> of <c>## 0.21.0</c> sections (a <c> - date</c> after
/// the version is allowed), <c>### Added</c> and the other <see cref="ChangeKind"/> headings, and one-line <c>- </c>
/// entries, with the entries of a <c>## Unreleased</c> section, where every preview's changes are written, kept apart.
/// It is text from outside the program, so <see cref="TryParse"/> drops every control character as it reads each line
/// and skips whatever it does not understand; <see cref="None"/> stands for notes that were never read.
/// </summary>
public sealed record ReleaseNotes
{
    private const string SectionMark = "## ";
    private const string HeadingMark = "### ";
    private const string EntryMark = "- ";
    private const string UnreleasedHeading = "Unreleased";

    /// <summary>No notes: none were recorded, or they could not be read.</summary>
    // Stryker disable once String : Equivalent: the update-check record writes this text and reads it back through TryParse, which answers false for any text without a section or an Unreleased entry, so None comes back whatever it holds
    public static readonly ReleaseNotes None = new(string.Empty, [], []);

    private ReleaseNotes(string text, IReadOnlyList<ReleaseSection> sections, IReadOnlyList<ReleaseEntry> unreleased)
    {
        Text = text;
        Sections = sections;
        Unreleased = unreleased;
    }

    /// <summary>The text as it was read, which the update-check record keeps so it is parsed again when read back.</summary>
    public string Text { get; }

    /// <summary>Every version section in the order written, prereleases and Internal entries included.</summary>
    public IReadOnlyList<ReleaseSection> Sections { get; }

    /// <summary>The Unreleased section's entries in the order written, Internal ones included.</summary>
    public IReadOnlyList<ReleaseEntry> Unreleased { get; }

    /// <summary>Reads changelog text; false when it holds neither a version section nor an Unreleased entry, as the link-only notes of earlier packages do.</summary>
    public static bool TryParse(string? text, [MaybeNullWhen(false)] out ReleaseNotes notes)
    {
        if (text is null)
        {
            notes = null;
            return false;
        }

        List<ReleaseSection> sections = [];
        List<ReleaseEntry> unreleased = [];
        SectionReader reader = new(sections, unreleased);
        foreach (string line in text.Split('\n'))
        {
            reader.Read(Visible(line).Trim());
        }

        reader.Close();
        notes = sections.Count > 0 || unreleased.Count > 0 ? new ReleaseNotes(text, sections, unreleased) : null;

        return notes is not null;
    }

    /// <summary>The released (never prerelease) sections after <paramref name="after"/> up to and including <paramref name="upTo"/>, newest first, without their Internal entries.</summary>
    public IReadOnlyList<ReleaseSection> Between(ReleaseVersion after, ReleaseVersion upTo) => Stable(section => section.Version > after && section.Version <= upTo);

    /// <summary>Every released section up to and including <paramref name="running"/>, newest first, without their Internal entries: the history of the running copy.</summary>
    public IReadOnlyList<ReleaseSection> UpTo(ReleaseVersion running) => Stable(section => section.Version <= running);

    /// <summary>
    /// A prerelease's own Unreleased entries outside Internal as one section headed with <paramref name="running"/>; none for a
    /// released version or when every entry is Internal.
    /// </summary>
    public IReadOnlyList<ReleaseSection> OwnUnreleased(ReleaseVersion running)
    {
        ReleaseSection own = PreviewSection(running, None);

        return running.IsPrerelease && own.Entries.Count > 0 ? [own] : [];
    }

    /// <summary>
    /// The Unreleased entries as <paramref name="prerelease"/>'s section, without their Internal entries and without any
    /// entry <paramref name="running"/> (the running copy's own notes) already holds anywhere under the same heading with
    /// the same text; every entry stays when those notes are <see cref="None"/>.
    /// </summary>
    public ReleaseSection PreviewSection(ReleaseVersion prerelease, ReleaseNotes running)
    {
        HashSet<ReleaseEntry> known = [.. running.Unreleased, .. running.Sections.SelectMany(section => section.Entries)];

        return new ReleaseSection(prerelease, [.. Unreleased.Where(entry => entry.Kind != ChangeKind.Internal && !known.Contains(entry))]);
    }

    /// <summary>Notes are equal when their text is, since the sections are read from it.</summary>
    public bool Equals(ReleaseNotes? other) => other is not null && string.Equals(Text, other.Text, StringComparison.Ordinal);

    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Text);

    /// <summary>The released sections <paramref name="chosen"/> keeps, newest first, without their Internal entries.</summary>
    private ReleaseSection[] Stable(Func<ReleaseSection, bool> chosen) =>
    [.. Sections
        .Where(section => !section.Version.IsPrerelease && chosen(section))
        .OrderByDescending(section => section.Version)
        .Select(section => section with { Entries = [.. section.Entries.Where(entry => entry.Kind != ChangeKind.Internal)] })];

    /// <summary>The line without control characters (Unicode category Cc, which holds ESC, BEL and the carriage return).</summary>
    private static string Visible(string line) => string.Concat(line.Where(character => !char.IsControl(character)));

    /// <summary>Follows the headings line by line and collects the entries of each version section and of the Unreleased one.</summary>
    private sealed class SectionReader(List<ReleaseSection> sections, List<ReleaseEntry> unreleased)
    {
        private readonly List<ReleaseSection> sections = sections;
        private readonly List<ReleaseEntry> unreleased = unreleased;
        private readonly List<ReleaseEntry> entries = [];
        private ReleaseVersion? version;
        private bool inUnreleased;
        private ChangeKind? kind;

        public void Read(string line)
        {
            if (line.StartsWith(SectionMark, StringComparison.Ordinal))
            {
                StartSection(line[SectionMark.Length..]);
            }
            else if (line.StartsWith(HeadingMark, StringComparison.Ordinal))
            {
                kind = KindOf(line[HeadingMark.Length..].Trim());
            }
            else if (line.StartsWith(EntryMark, StringComparison.Ordinal) && (version is not null || inUnreleased) && kind is ChangeKind current)
            {
                entries.Add(new ReleaseEntry(current, line[EntryMark.Length..].Trim()));
            }
        }

        public void Close()
        {
            if (version is not null)
            {
                sections.Add(new ReleaseSection(version, [.. entries]));
            }
            else if (inUnreleased)
            {
                unreleased.AddRange(entries);
            }

            entries.Clear();
        }

        /// <summary>A heading's first word is its version (<c>0.21.0 - 2026-11-20</c>) or Unreleased; anything else starts a section whose entries are skipped.</summary>
        private void StartSection(string heading)
        {
            Close();
            string first = heading.Trim().Split(' ')[0];
            version = ReleaseVersion.TryParse(first, out ReleaseVersion? read) ? read : null;
            inUnreleased = string.Equals(first, UnreleasedHeading, StringComparison.Ordinal);
            kind = null;
        }

        /// <summary>One of the names exactly; a number or another word is not a heading the console knows.</summary>
        private static ChangeKind? KindOf(string name) => Enum.GetNames<ChangeKind>().Contains(name, StringComparer.Ordinal) ? Enum.Parse<ChangeKind>(name) : null;
    }
}