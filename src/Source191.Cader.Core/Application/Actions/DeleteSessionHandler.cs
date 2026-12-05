using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Application.Actions;

/// <summary>
/// Deletes a session, closes the session tab showing it (waiting for its shell, so nothing holds the folder) and, when
/// it lived in a worktree created here, removes that worktree under the removal rules through the same remover as
/// the worktrees view, unless another live session works in it. Not a dispatcher handler: the screen confirms first and may ask about the branch afterwards.
/// </summary>
public sealed class DeleteSessionHandler(IClaudeCli claude, IGit git, ICreatedWorktrees createdWorktrees, ISessionDescriptions descriptions, SessionTabs tabs, IFolders folders, WorktreeRemover remover)
{
    private readonly WorktreeInspector inspector = new(git);

    public async Task<DeleteSessionOutcome> DeleteAsync(Session.Background session, bool forced, CancellationToken cancellationToken)
    {
        try
        {
            await claude.RemoveAsync(session.JobId, cancellationToken);
        }
        catch (ClaudeCliException refusal)
        {
            return new DeleteSessionOutcome.NotDeleted(session.Name, refusal.Message, TabClosed: false);
        }

        await descriptions.ForgetDescriptionAsync(session.JobId);
        bool tabClosed = await tabs.CloseAsync(session) == TabClosure.Closed;

        return await RemoveWorktreeAsync(session, forced, tabClosed, cancellationToken);
    }

    private async Task<DeleteSessionOutcome> RemoveWorktreeAsync(Session.Background session, bool forced, bool tabClosed, CancellationToken cancellationToken)
    {
        ListedName name = session.Name;
        CreatedWorktree? created = (await createdWorktrees.ReadCreatedWorktreesAsync())
            .FirstOrDefault(worktree => worktree.Path == session.WorkingDirectory);
        if (created is null)
        {
            return new DeleteSessionOutcome.Deleted(name, tabClosed);
        }

        if (!folders.DirectoryExists(created.Repository.Value))
        {
            return new DeleteSessionOutcome.KeptWorktree(name, new RemovalReason.RepositoryGone(created.Repository), tabClosed);
        }

        WorktreeRow row;
        try
        {
            row = await RowAsync(created, cancellationToken);
        }
        catch (GitException failure)
        {
            return new DeleteSessionOutcome.KeptWorktree(name, new RemovalReason.GitFailed(failure.Message), tabClosed);
        }

        IReadOnlyList<Session> others;
        try
        {
            others = await OtherSessionsAsync(session, cancellationToken);
        }
        catch (Exception failure) when (failure is not OperationCanceledException)
        {
            // Without the listing nobody can say no other session works there, so the worktree is kept.
            return new DeleteSessionOutcome.KeptWorktree(name, new RemovalReason.SessionsNotListed(), tabClosed);
        }

        RemovalDecision decision = RemovalDecision.For(WorktreeInventory.WithSessions([row], others)[0].Facts(), forced);

        return await remover.CarryOutAsync(row, decision, createdHere: true, cancellationToken) switch
        {
            RemoveWorktreeOutcome.Refused refused => new DeleteSessionOutcome.KeptWorktree(name, refused.Reason, tabClosed),
            RemoveWorktreeOutcome.RemovedAndDeletedBranch removed => new DeleteSessionOutcome.RemovedWorktreeAndBranch(name, removed.Branch, tabClosed, removed.FolderLeft),
            RemoveWorktreeOutcome.BranchKept kept => new DeleteSessionOutcome.BranchNotMerged(name, kept.Branch, tabClosed, kept.FolderLeft),
            RemoveWorktreeOutcome.InUse inUse => new DeleteSessionOutcome.WorktreeInUse(name, inUse.FolderName, tabClosed),
            RemoveWorktreeOutcome other => new DeleteSessionOutcome.RemovedWorktree(name, other, tabClosed),
        };
    }

    /// <summary>
    /// The sessions listed now, after the job's removal, but for the deleted one should the listing still hold it: the
    /// latest listing the console holds may be minutes old, and the newest session is the likeliest to share the folder.
    /// </summary>
    private async Task<IReadOnlyList<Session>> OtherSessionsAsync(Session.Background deleted, CancellationToken cancellationToken)
    {
        SessionListing listing = await claude.ListSessionsAsync(cancellationToken);

        return [.. listing.Sessions.Where(listed => listed.SessionId != deleted.SessionId)];
    }
    /// <summary>
    /// The worktree as the worktrees view would list it, judged by git's listing and the folder on disc together: a
    /// folder that exists is never taken to be gone, and for any health but ok its files are counted, so a worktree
    /// whose .git file has gone, or that git lists under another spelling of its path, is kept while it holds work.
    /// </summary>
    private async Task<WorktreeRow> RowAsync(CreatedWorktree created, CancellationToken cancellationToken)
    {
        bool folderExists = folders.DirectoryExists(created.Path.Value);
        WorktreeHealth health = await inspector.HealthAsync(created.Repository, created.Path, folderExists, cancellationToken);
        bool healthy = health.Kind == WorktreeHealthKind.Ok;
        WorktreeCounts counts = healthy
            ? await inspector.CountAsync(created.Path, cancellationToken)
            : new WorktreeCounts(0, 0, new LastCommit.Unknown());
        int leftoverFiles = healthy ? 0 : LeftoverFiles.Count(folders, created.Path);

        return new WorktreeRow(created.Repository, created.Path, new Head.OnBranch(created.Branch), health, counts.DirtyFiles, counts.UnpushedCommits, counts.LastCommitAt, new WorktreeSession.None(), leftoverFiles, OwnerExists: true, folderExists);
    }
}