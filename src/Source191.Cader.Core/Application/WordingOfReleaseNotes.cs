using Source191.Cader.Application.Views;
using Source191.Cader.Domain;

namespace Source191.Cader.Application;

/// <summary>The words of the What's new dialog: its titles, buttons and lines, before an update and with nothing to update.</summary>
public static partial class Wording
{
    public const string Bullet = "•";

    public static string UpdateNowButton => "Update now";

    public static string LaterButton => "Later";

    public static string CloseButton => "Close";

    /// <summary>The dialog's title before an update: from the running version to the newest release.</summary>
    public static string WhatsNewBeforeUpdateTitle(ReleaseVersion current, ReleaseVersion newest) => $"Update Cader {current} to {newest}";

    /// <summary>The dialog's title with nothing to update: what is new in the running version.</summary>
    public static string WhatsNewAfterUpdateTitle(ReleaseVersion running) => $"What's new in {running}";

    /// <summary>The dialog's lines before an update: what changed, newest release first, then what Update now does for this install.</summary>
    public static IReadOnlyList<string> WhatsNewBeforeUpdate(UpdateOffer offer) => [.. ChangeLines(offer.Changes, offer.Newest), string.Empty, RouteLine(offer.Route)];

    /// <summary>
    /// The dialog's lines with nothing to update: every release up to the running one, newest first, led on a prerelease or
    /// development build by its own Unreleased entries; Internal entries are left out.
    /// </summary>
    public static IReadOnlyList<string> WhatsNewIn(ReleaseNotes notes, ReleaseVersion running) => WhatsNewLines([.. notes.OwnUnreleased(running), .. notes.UpTo(running)]);

    private static string RouteLine(UpdateRoute route) => route switch
    {
        UpdateRoute.InTab => "Update now quits the console and updates it in a new tab; background sessions keep running.",
        UpdateRoute.ReleasePage => "This copy cannot update itself: Update now opens the release page on GitHub to download it.",
    };

    /// <summary>Unread notes say so and give the release page's address as text; notes read with nothing in the range say there is nothing to notice, never that they could not be read.</summary>
    private static IReadOnlyList<string> ChangeLines(ReleaseChanges changes, ReleaseVersion newest) => changes switch
    {
        ReleaseChanges.Unread => ["The notes for this release could not be read; they are on GitHub at", ReleasePage.For(newest).ToString()],
        ReleaseChanges.Listed { Sections.Count: 0 } => ["The notes name no changes you would notice in this update."],
        ReleaseChanges.Listed listed => WhatsNewLines(listed.Sections),
        ReleaseChanges.ListedWithoutOwnNotes listed => ["This copy's own notes could not be read, so some of these changes may already be in it.", string.Empty, .. WhatsNewLines(listed.Sections)],
    };

    /// <summary>
    /// Each release's version, then its entries under their headings in the changelog's order, each ending with its pull
    /// request number as written; a blank line between releases.
    /// </summary>
    private static IReadOnlyList<string> WhatsNewLines(IReadOnlyList<ReleaseSection> sections) =>
        [.. sections.SelectMany((section, index) => index == 0 ? SectionLines(section) : [string.Empty, .. SectionLines(section)])];

    private static IEnumerable<string> SectionLines(ReleaseSection section)
    {
        yield return SectionHeading(section.Version);
        if (section.Entries.Count == 0)
        {
            yield return "  Internal improvements only: tests, build and code quality; Cader works as before.";
        }

        // With no entries there is no group, so nothing follows the line above.
        foreach (IGrouping<ChangeKind, ReleaseEntry> kind in section.Entries.GroupBy(entry => entry.Kind).OrderBy(group => group.Key))
        {
            yield return $"  {ChangeHeading(kind.Key)}";
            foreach (ReleaseEntry entry in kind)
            {
                yield return $"    {Bullet} {entry.Text}";
            }
        }
    }

    /// <summary>A release's version; a prerelease's section, of its Unreleased entries, says it is a preview.</summary>
    private static string SectionHeading(ReleaseVersion version) => version.IsPrerelease ? $"{version} (preview)" : version.ToString();

    private static string ChangeHeading(ChangeKind kind) => kind switch
    {
        ChangeKind.Added => "Added",
        ChangeKind.Changed => "Changed",
        ChangeKind.Fixed => "Fixed",
        ChangeKind.Removed => "Removed",
        ChangeKind.Security => "Security",
        ChangeKind.Internal => "Internal",
    };
}