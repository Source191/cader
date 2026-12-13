using Source191.Cader.Application.Effects;
using Source191.Cader.Application.Launch;
using Source191.Cader.Domain;

namespace Source191.Cader.Application.Views;

/// <summary>
/// What the status line says, as a fact rather than a sentence; <see cref="Wording"/> turns each case into the words shown.
/// Reducers return these, dialogs set them, and the screen renders them at the last moment.
/// </summary>
public abstract record StatusMessage
{
    public static readonly StatusMessage None = new Blank();

    /// <summary>No message: the console shows no status line.</summary>
    public sealed record Blank : StatusMessage;

    public sealed record NoSessionSelected : StatusMessage;

    /// <summary>A plain claude session in some tab: the console cannot open it in a tab, stop it or delete it from outside.</summary>
    public sealed record RunsInOwnTerminal(ListedName Name, bool HasTranscript) : StatusMessage;

    /// <summary>A stopped session with no transcript: there is nothing to open or resume.</summary>
    public sealed record NeverSentAMessage(ListedName Name) : StatusMessage;

    /// <summary>A session whose folder no longer exists: a resume could not land there, so nothing is removed or resumed.</summary>
    public sealed record FolderGone(ListedName Name) : StatusMessage;

    public sealed record NoEmptyTerminals : StatusMessage;

    public sealed record NoMessagesToRename(ListedName Name) : StatusMessage;

    public sealed record WorkingSoRenameWaits(ListedName Name) : StatusMessage;

    public sealed record RenameCancelled : StatusMessage;

    /// <summary>The typed name was refused, for the domain's reason.</summary>
    public sealed record InvalidName(NameProblem Problem) : StatusMessage;

    /// <summary>The typed account label was refused, for the domain's reason or because another account uses it.</summary>
    public sealed record InvalidAccountLabel(AccountLabelProblem Problem) : StatusMessage;

    public sealed record AlreadyInBackground(ListedName Name) : StatusMessage;

    public sealed record WorkingSoAdoptWaits(ListedName Name) : StatusMessage;

    public sealed record NoWorktreeSelected : StatusMessage;

    /// <summary>The removal rules said no; the reason is the domain's, and the force key is offered when the rules allow it.</summary>
    public sealed record NotRemoved(RemovalReason Reason, bool OfferForce) : StatusMessage;

    public sealed record ForceCancelled : StatusMessage;

    public sealed record NothingTyped : StatusMessage;

    public sealed record TypedWrongName(string Typed, string Expected) : StatusMessage;

    public sealed record NothingToPrune(string RepositoryName) : StatusMessage;

    public sealed record LeftoverFolder(string FolderName) : StatusMessage;

    public sealed record NoSessionIn(string FolderName) : StatusMessage;

    /// <summary>A folder or session key on a branch or origin row: the branch has no worktree to act in.</summary>
    public sealed record NoWorktree(BranchName Branch) : StatusMessage;

    /// <summary>d or D on an origin row: Cader never deletes a branch on origin.</summary>
    public sealed record NotDeletedOnOrigin(BranchName Branch) : StatusMessage;

    /// <summary>Enter on a worktree whose session the Sessions tab's latest listing no longer holds.</summary>
    public sealed record SessionNotListed(ListedName Name) : StatusMessage;

    /// <summary>The pull request key found none for the row: Gap says why, and Host names the CLI when the remote was read.</summary>
    public sealed record NoPullRequest(string RowName, PullRequestGap Gap, LookupHost Host) : StatusMessage;

    /// <summary>The memory key on a session with no process: it is stopped, so there is nothing to measure.</summary>
    public sealed record NothingToMeasure(ListedName Name) : StatusMessage;

    /// <summary>The solution key found no .sln or .slnx in the folder or its src folder.</summary>
    public sealed record NoSolution(string FolderName) : StatusMessage;

    /// <summary>The terminal is smaller than the new-session wizard needs, so it was not opened.</summary>
    public sealed record WizardTooSmall(int NeededColumns, int NeededRows, int Columns, int Rows) : StatusMessage;

    /// <summary>The close-empty-tabs question was answered with Keep.</summary>
    public sealed record Kept : StatusMessage;

    /// <summary>A typed description refused, for this reason.</summary>
    public sealed record InvalidDescription(SessionDescriptionProblem Problem) : StatusMessage;

    /// <summary>i on a session whose id gives no job id to keep a description under.</summary>
    public sealed record CannotBeDescribed(ListedName Name) : StatusMessage;

    /// <summary>R found no stopped or failed session among the shown rows.</summary>
    public sealed record NothingToResume : StatusMessage;

    /// <summary>T before the first worktrees scan has finished: the tidy-up has nothing to build from yet.</summary>
    public sealed record NotScannedYet : StatusMessage;

    /// <summary>T found nothing that looks finished.</summary>
    public sealed record NothingToTidy : StatusMessage;

    /// <summary>The tidy-up dialog was confirmed with every tick taken off.</summary>
    public sealed record NothingTicked : StatusMessage;

    /// <summary>w found no shown session that needs input.</summary>
    public sealed record NoSessionNeedsInput : StatusMessage;

    /// <summary>The update key found no newer release, and how long ago the source was asked.</summary>
    public sealed record UpToDate(ReleaseVersion Current, TimeSpan AskedAgo) : StatusMessage;

    /// <summary>The update key could not ask, and no newer release is recorded.</summary>
    public sealed record ReleasesNotReached : StatusMessage;

    /// <summary>The update check has just found a release newer than the running one and than the one it had recorded; said once.</summary>
    public sealed record NewerReleaseFound(ReleaseVersion Version) : StatusMessage;

    /// <summary>The first start of a version updated outside the update key: it says so and that the key shows what's new.</summary>
    public sealed record UpdatedTo(ReleaseVersion Version) : StatusMessage;

    /// <summary>The update key on a build that never checks: the setting is off, or it is a development build.</summary>
    public sealed record UpdateCheckOff : StatusMessage;

    /// <summary>The update key in a build of <c>tools\install-local.ps1</c>, which follows no releases.</summary>
    public sealed record LocalBuild : StatusMessage;

    public sealed record NoDialogFor(string EffectName) : StatusMessage;

    /// <summary>The effect is running off the UI thread.</summary>
    public sealed record Working(ViewEffect Effect) : StatusMessage;

    /// <summary>The same action on the same row was asked for again while the first is still running, so it was not started twice.</summary>
    public sealed record StillRunning(ViewEffect Effect) : StatusMessage;

    /// <summary>A session started from the console is being launched, and has begun this step.</summary>
    public sealed record Launching(LaunchStep Step) : StatusMessage;

    /// <summary>What a handler did.</summary>
    public sealed record Reported(Outcome Outcome) : StatusMessage;

    /// <summary>A removal, then the user's answer to keep the branch it left.</summary>
    public sealed record BranchKept(Outcome Removal) : StatusMessage;

    /// <summary>A removal, then what deleting the branch it left did.</summary>
    public sealed record Followed(Outcome First, Outcome Then) : StatusMessage;

    /// <summary>Background work threw; the message is the exception's.</summary>
    public sealed record Failed(string Message) : StatusMessage;

    /// <summary>Enter on a setup row: how that setup is changed, since the tab only reads it.</summary>
    public sealed record SetupAdvice(SetupItem Item) : StatusMessage;

    /// <summary>c or f on a Config row whose value is not a path.</summary>
    public sealed record NoPathHere : StatusMessage;

    public sealed record NoSettingSelected : StatusMessage;

    /// <summary>d on a diagnostic log row while neither file is there.</summary>
    public sealed record NoLogToClear : StatusMessage;

    /// <summary>d on a diagnostic log row before its files have been read.</summary>
    public sealed record LogFilesNotRead : StatusMessage;

    /// <summary>d on a Config row other than the two diagnostic log file rows.</summary>
    public sealed record ClearsOnlyTheLog : StatusMessage;

    /// <summary>r on a Config row that is not a setting.</summary>
    public sealed record ResetsOnlySettings : StatusMessage;

    /// <summary>r on a setting, or R on every one, that is already its default.</summary>
    public sealed record AlreadyDefault(ResetTarget Target) : StatusMessage;
}