using Source191.Cader.Domain;
using System.Diagnostics;

namespace Source191.Cader.Application.Views;

/// <summary>
/// The update key, from any tab. Its flow has the update check ask for the newest release: with a newer one it shows what
/// changed and offers <see cref="StartUpdate"/>, otherwise the status line says why there is nothing to do.
/// </summary>
public sealed record SelfUpdate : ViewEffect, IDialogEffect
{
    /// <summary>Whether the key asks for the newest release: not with the check off or in a local build, which make no request.</summary>
    public static bool Asks(UpdateStatus status) => status switch
    {
        UpdateStatus.Available or UpdateStatus.UpToDate => true,
        UpdateStatus.Off or UpdateStatus.LocalBuild => false,
    };

    /// <summary>
    /// Show what changed since the running version when an update is available, from the newest release's
    /// <paramref name="notes"/> and, for a prerelease, the running copy's <paramref name="ownNotes"/>, or only say so while
    /// the tab the key was pressed on is not <paramref name="inFront"/>; otherwise refuse with the status message that says why
    /// there is nothing to update to, which is that this is the newest release only when the source answered.
    /// </summary>
    public static UpdateDecision Decide(UpdateStatus status, UpdateAnswer answer, bool inFront, ReleaseNotes notes, ReleaseNotes ownNotes)
    {
        return (status, answer) switch
        {
            (UpdateStatus.Available available, _) when inFront => new UpdateDecision.Ask(available.Current, available.Newest, Changes(available, notes, ownNotes)),
            (UpdateStatus.Available available, _) => new UpdateDecision.Announce(available.Newest),
            (UpdateStatus.UpToDate newest, UpdateAnswer.Known asked) => new UpdateDecision.Refuse(new StatusMessage.UpToDate(newest.Current, asked.Ago)),
            (UpdateStatus.UpToDate, UpdateAnswer.Unreachable) => new UpdateDecision.Refuse(new StatusMessage.ReleasesNotReached()),
            (UpdateStatus.Off, _) => new UpdateDecision.Refuse(new StatusMessage.UpdateCheckOff()),
            (UpdateStatus.LocalBuild, _) => new UpdateDecision.Refuse(new StatusMessage.LocalBuild()),
            _ => throw new UnreachableException(),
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