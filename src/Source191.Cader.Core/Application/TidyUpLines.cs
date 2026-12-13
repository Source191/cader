using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using System.Diagnostics;

namespace Source191.Cader.Application;

/// <summary>
/// The tidy-up dialog's lines: every row that looks finished and every stopped session whose folder has gone, each
/// judged by <see cref="TidyVerdicts"/>, grouped under headings and A to Z within each. A worktree's ignored files are
/// listed only when nothing else blocks it, since the listing walks the folder.
/// </summary>
public sealed class TidyUpLines(IGit git, IFolders folders, TimeProvider clock, LatestWorktrees worktrees, LatestSessions sessions)
{
    /// <summary>The lines from the latest scan and the latest session listing, once the first listing has returned.</summary>
    public async Task<TidyUpBuild> BuildAsync(CancellationToken cancellationToken)
    {
        if (worktrees.Value is not WorktreeScan.Scanned scanned)
        {
            return new TidyUpBuild.NotScannedYet();
        }

        IReadOnlyList<TidyLine> lines = await LinesAsync(scanned.Rows, await sessions.SessionsAsync(cancellationToken), cancellationToken);

        return lines.Count > 0 ? new TidyUpBuild.Lines(lines) : new TidyUpBuild.NothingToTidy();
    }

    public async Task<IReadOnlyList<TidyLine>> LinesAsync(IReadOnlyList<WorktreeRow> rows, IReadOnlyList<Session> listed, CancellationToken cancellationToken)
    {
        DateTimeOffset now = clock.GetUtcNow();
        TidyLine.Item[] items = await Task.WhenAll(rows.SelectMany(row => GroupOf(row) is TidyGroup group ? [ItemAsync(row, group, listed, now, cancellationToken)] : Array.Empty<Task<TidyLine.Item>>()));

        return Grouped([.. items, .. StaleSessions(listed)]);
    }

    private IEnumerable<TidyLine.Item> StaleSessions(IReadOnlyList<Session> sessions) =>
        sessions.OfType<Session.Background>()
            .Where(session => session.Process is JobProcess.None && !folders.DirectoryExists(session.WorkingDirectory.Value))
            .Select(session => new TidyLine.Item($"session|{session.JobId.Value}", TidyGroup.Sessions, NameOf(session.Name), new TidyVerdict.Ready(), new TidyTarget.StaleSession(session)));

    private static IReadOnlyList<TidyLine> Grouped(IEnumerable<TidyLine.Item> items) =>
    [
        .. items.GroupBy(item => item.Group).OrderBy(group => group.Key)
            .SelectMany(group => (IEnumerable<TidyLine>)[new TidyLine.Heading(group.Key), .. group.OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)]),
    ];

    private static TidyGroup? GroupOf(WorktreeRow row) => row.Health.Kind switch
    {
        WorktreeHealthKind.Orphan or WorktreeHealthKind.Broken or WorktreeHealthKind.Empty => TidyGroup.LeftoverFolders,
        WorktreeHealthKind.Ok or WorktreeHealthKind.Locked when LooksFinished(row) => TidyGroup.Worktrees,
        WorktreeHealthKind.Branch when LooksFinished(row) => TidyGroup.Branches,
        _ => null,
    };

    private static bool LooksFinished(WorktreeRow row) =>
        row.Flag is BranchFlagKind.Gone or BranchFlagKind.Closed or BranchFlagKind.LeftBehind
        || row.PullRequest is PullRequestLookup.Found { PullRequest.State: PullRequestState.Merged or PullRequestState.Completed };

    private async Task<TidyLine.Item> ItemAsync(WorktreeRow row, TidyGroup group, IReadOnlyList<Session> sessions, DateTimeOffset now, CancellationToken cancellationToken)
    {
        IReadOnlyList<Session.Background> stopped = group is TidyGroup.Worktrees ? StoppedIn(row.Path, sessions) : [];
        TidyFacts facts = FactsOf(row, sessions, stopped);
        if (group is TidyGroup.Worktrees && TidyVerdicts.Of(facts, now) is not TidyVerdict.Blocked)
        {
            facts = facts with { IgnoredFiles = await IgnoredFilesAsync(row.Path, cancellationToken) };
        }

        return new TidyLine.Item(row.Key, group, row.Name, TidyVerdicts.Of(facts, now), TargetOf(row, group, stopped));
    }

    private static TidyTarget TargetOf(WorktreeRow row, TidyGroup group, IReadOnlyList<Session.Background> stopped) => group switch
    {
        TidyGroup.Worktrees => new TidyTarget.Worktree(row, stopped),
        TidyGroup.Branches => new TidyTarget.Branch(row),
        TidyGroup.LeftoverFolders => new TidyTarget.Leftover(row),
        TidyGroup.Sessions => throw new UnreachableException(),
    };

    private static TidyFacts FactsOf(WorktreeRow row, IReadOnlyList<Session> sessions, IReadOnlyList<Session.Background> stopped) => new(
        ChangedFiles: row.DirtyFiles,
        CommitsAtRisk: InsideMergedHead(row) ? 0 : row.UnpushedCommits,
        LeftoverFiles: row.LeftoverFileCount,
        Locked: row.Health.Kind is WorktreeHealthKind.Locked,
        Running: WorktreeInventory.WithSessions([row], sessions)[0].Session,
        StoppedSessions: new SessionNames([.. stopped.Select(session => session.Name)]),
        IgnoredFiles: IgnoredFileCount.None,
        LastCommit: row.LastCommitAt is LastCommit.Made made ? new RecordedTime.At(made.At) : new RecordedTime.NotRecorded(),
        Merged: row.PullRequest is PullRequestLookup.Found { PullRequest: { State: PullRequestState.Merged or PullRequestState.Completed } merged } ? merged.Finished : new RecordedTime.NotRecorded());

    /// <summary>Every commit on the branch is inside its merged pull request's head, so commits on no remote branch lose nothing.</summary>
    private static bool InsideMergedHead(WorktreeRow row) => BranchFlags.TryMergedHead(row.PullRequest, out _) && row.CommitsAfterMerge == 0;

    private static IReadOnlyList<Session.Background> StoppedIn(FolderPath folder, IReadOnlyList<Session> sessions) =>
        [.. sessions.OfType<Session.Background>().Where(session => session.Process is JobProcess.None && session.WorkingDirectory.IsUnder(folder))];

    private async Task<IgnoredFileCount> IgnoredFilesAsync(FolderPath worktree, CancellationToken cancellationToken)
    {
        try
        {
            return new IgnoredFileCount.Counted(TidyRules.OutsideBuildOutput(await git.ListIgnoredFilesAsync(worktree.Value, cancellationToken)));
        }
        catch (GitException)
        {
            return new IgnoredFileCount.NotRead();
        }
    }

    private static string NameOf(ListedName name) => name switch
    {
        ListedName.Named named => named.Name.Value,
        ListedName.Unnamed => string.Empty,
    };
}