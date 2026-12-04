using Source191.Cader.Domain;
using System.Diagnostics;

namespace Source191.Cader.Application.Views;

/// <summary>
/// The update key, from any tab. With a newer release recorded it offers the update with what changed, at once; otherwise
/// the update check asks for the newest release and the status line gives the answer.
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
    /// The update from the running version to the newest release, with what changed from the newest release's
    /// <paramref name="notes"/> and, for a prerelease, the running copy's <paramref name="ownNotes"/>, and what Update now
    /// does for the <paramref name="installed"/> copy.
    /// </summary>
    public static UpdateOffer Offer(UpdateStatus.Available available, InstallKind installed, ReleaseNotes notes, ReleaseNotes ownNotes) =>
        new(available.Current, available.Newest, Changes(available, notes, ownNotes), RouteFor(installed));

    /// <summary>
    /// What the status line says once the key has asked: a newer release found, that this is the newest release only when the
    /// source answered, or why nothing was asked.
    /// </summary>
    public static StatusMessage Answer(UpdateStatus status, UpdateAnswer answer)
    {
        return (status, answer) switch
        {
            (UpdateStatus.Available available, _) => new StatusMessage.NewerReleaseFound(available.Newest),
            (UpdateStatus.UpToDate newest, UpdateAnswer.Known asked) => new StatusMessage.UpToDate(newest.Current, asked.Ago),
            (UpdateStatus.UpToDate, UpdateAnswer.Unreachable) => new StatusMessage.ReleasesNotReached(),
            (UpdateStatus.Off, _) => new StatusMessage.UpdateCheckOff(),
            (UpdateStatus.LocalBuild, _) => new StatusMessage.LocalBuild(),
            _ => throw new UnreachableException(),
        };
    }

    private static UpdateRoute RouteFor(InstallKind installed) => installed switch
    {
        InstallKind.Winget or InstallKind.Script => UpdateRoute.InTab,
        InstallKind.ByHand or InstallKind.LocalBuild => UpdateRoute.ReleasePage,
    };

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
