using Source191.Cader.Domain;

namespace Source191.Cader.Application.Views;

/// <summary>
/// The update key, from any tab. Its flow asks the update check what is known: with a newer release it shows what
/// changed and offers <see cref="StartUpdate"/>, otherwise the status line says why there is nothing to do.
/// </summary>
public sealed record SelfUpdate : ViewEffect, IDialogEffect
{
    /// <summary>
    /// Show what changed since the running version when an update is available, from the newest release's
    /// <paramref name="notes"/> and, for a prerelease, the running copy's <paramref name="ownNotes"/>; otherwise refuse with
    /// the status message that says why there is nothing to update to.
    /// </summary>
    public static UpdateDecision Decide(UpdateStatus status, ReleaseNotes notes, ReleaseNotes ownNotes)
    {
        return status switch
        {
            UpdateStatus.Available available => new UpdateDecision.Ask(available.Current, available.Newest, Changes(available, notes, ownNotes)),
            UpdateStatus.UpToDate => new UpdateDecision.Refuse(new StatusMessage.UpToDate()),
            UpdateStatus.Off => new UpdateDecision.Refuse(new StatusMessage.UpdateCheckOff()),
            UpdateStatus.LocalBuild => new UpdateDecision.Refuse(new StatusMessage.LocalBuild()),
        };
    }

    /// <summary>The stable sections in the range, after a prerelease's own section of the entries the running copy lacks; unread notes say so.</summary>
    private static ReleaseChanges Changes(UpdateStatus.Available available, ReleaseNotes notes, ReleaseNotes ownNotes)
    {
        if (notes == ReleaseNotes.None)
        {
            return new ReleaseChanges.Unread();
        }

        IReadOnlyList<ReleaseSection> stable = notes.Between(available.Current, available.Newest);
        if (!available.Newest.IsPrerelease)
        {
            return new ReleaseChanges.Listed(stable);
        }

        IReadOnlyList<ReleaseSection> sections = [notes.PreviewSection(available.Newest, ownNotes), .. stable];

        return ownNotes == ReleaseNotes.None ? new ReleaseChanges.ListedWithoutOwnNotes(sections) : new ReleaseChanges.Listed(sections);
    }
}
