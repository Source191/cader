using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Application.Detail;

/// <summary>
/// Reads the selected row's detail, off the UI thread, a worktree's independent facts together: a fact whose read fails is
/// unavailable on its own, so one failing call never blanks the pane, and nothing here throws into the screen.
/// </summary>
public sealed class DetailLoader(IGit git, ICreatedWorktrees created, SessionActivity activity, DiagnosticLog log)
{
    private readonly WorktreeInspector inspector = new(git);
    private readonly OncePerFolder unreadableFacts = new(log, FailureSite.Load, CodeName.For(typeof(DetailLoader)));
    private readonly OncePerFolder unreadableOrigins = new(log, FailureSite.Load, CodeName.For(typeof(DetailLoader)));

    public async Task<SessionDetail> SessionAsync(SessionRow row, CancellationToken cancellationToken)
    {
        DetailFact<WorktreeCounts> counts = row.Location is SessionLocation.Outside or SessionLocation.FolderGone
            ? new DetailFact<WorktreeCounts>.NotApplicable()
            : await Read(row.Session.WorkingDirectory, () => inspector.CountAsync(row.Session.WorkingDirectory, cancellationToken));

        return new SessionDetail(row, activity.LastPromptedAt(row.Session.SessionId), counts);
    }

    /// <param name="row">The selected worktree row.</param>
    /// <param name="listRows">How many commits or changed files the pane has room for.</param>
    /// <param name="cancellationToken">Cancels the git reads still running.</param>
    public async Task<WorktreeDetail> WorktreeAsync(WorktreeRow row, int listRows, CancellationToken cancellationToken)
    {
        if (row.Placement is Placement.NoFolder)
        {
            // A branch or origin row's folder is its repository's main checkout, whose commits and changes are not the branch's.
            return new WorktreeDetail(row, new WorktreeOrigin.NotCreatedHere(), new DetailFact<MergeState>.NotApplicable(), new DetailFact<IReadOnlyList<UnpushedCommit>>.NotApplicable(), new DetailFact<IReadOnlyList<string>>.NotApplicable());
        }
        // Started together and awaited together, so the pane fills in about the time of its slowest fact; each fails on its own.
        Task<WorktreeOrigin> origin = OriginAsync(row);
        Task<DetailFact<MergeState>> merge = row.Head is Head.OnBranch { Branch: BranchName branch } && row.OwnerExists
            ? Read(row.Path, () => inspector.MergeStateAsync(row.Repository, branch, cancellationToken))
            : Task.FromResult<DetailFact<MergeState>>(new DetailFact<MergeState>.NotApplicable());
        if (!row.FolderExists)
        {
            return new WorktreeDetail(row, await origin, await merge, new DetailFact<IReadOnlyList<UnpushedCommit>>.Unavailable(), new DetailFact<IReadOnlyList<string>>.Unavailable());
        }

        Task<DetailFact<IReadOnlyList<UnpushedCommit>>> commits = row.UnpushedCommits > 0
            ? Read(row.Path, () => git.UnpushedCommitsAsync(row.Path.Value, listRows, cancellationToken))
            : Task.FromResult<DetailFact<IReadOnlyList<UnpushedCommit>>>(new DetailFact<IReadOnlyList<UnpushedCommit>>.NotApplicable());
        Task<DetailFact<IReadOnlyList<string>>> changed = row.UnpushedCommits == 0 && row.DirtyFiles > 0
            ? Read(row.Path, () => git.ChangedFilesAsync(row.Path.Value, listRows, cancellationToken))
            : Task.FromResult<DetailFact<IReadOnlyList<string>>>(new DetailFact<IReadOnlyList<string>>.NotApplicable());

        return new WorktreeDetail(row, await origin, await merge, await commits, await changed);
    }

    private Task<WorktreeOrigin> OriginAsync(WorktreeRow row) => unreadableOrigins.RunAsync<WorktreeOrigin>(
        row.Path,
        async () =>
        {
            IReadOnlyList<CreatedWorktree> records = await created.ReadCreatedWorktreesAsync();

            return records.FirstOrDefault(record => record.Path.Equals(row.Path)) is CreatedWorktree record
                ? new WorktreeOrigin.CreatedHere(record)
                : new WorktreeOrigin.NotCreatedHere();
        },
        IsNotCancellation,
        _ => new WorktreeOrigin.NotCreatedHere());

    private Task<DetailFact<T>> Read<T>(FolderPath folder, Func<Task<T>> read) => unreadableFacts.RunAsync<DetailFact<T>>(
        folder,
        async () => new DetailFact<T>.Known(await read()),
        IsNotCancellation,
        _ => new DetailFact<T>.Unavailable());

    private static bool IsNotCancellation(Exception exception) => exception is not OperationCanceledException;
}