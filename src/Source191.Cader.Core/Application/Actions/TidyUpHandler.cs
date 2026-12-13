using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Application.Effects;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Application.Actions;

/// <summary>
/// Carries out the tidy-up dialog's ticked lines in order, judging each again as it comes, and goes on past a line it
/// keeps. A worktree is kept while a session runs in it; its stopped sessions are deleted first, then it goes through git
/// without force, which refuses changes and untracked files, and its branch goes with it. A failure is logged with no
/// name or path and the line is kept.
/// </summary>
public sealed class TidyUpHandler(IClaudeCli claude, IGit git, ICreatedWorktrees createdWorktrees, ISessionDescriptions descriptions, SessionTabs tabs, RemoveWorktreeHandler leftovers, WorktreeRemover remover, DiagnosticLog log) : IEffectHandler<TidyUp>
{
    public async Task<Outcome> HandleAsync(TidyUp effect, CancellationToken cancellationToken) => await TidyAsync(effect, cancellationToken);

    public async Task<TidyUpOutcome> TidyAsync(TidyUp effect, CancellationToken cancellationToken)
    {
        TidyCounts counts = TidyCounts.None;
        List<KeptLine> kept = [];

        foreach (TidyLine.Item line in effect.Lines)
        {
            Tidied tidied = await TidyLineAsync(line, cancellationToken);
            counts = Added(counts, tidied.Counts);
            kept.AddRange(tidied.Kept);
        }

        return new TidyUpOutcome(counts, kept);
    }

    private async Task<Tidied> TidyLineAsync(TidyLine.Item line, CancellationToken cancellationToken)
    {
        try
        {
            return line.Target switch
            {
                TidyTarget.Worktree worktree => await WorktreeAsync(line.Name, worktree, cancellationToken),
                TidyTarget.Branch branch => await BranchAsync(branch.Row, cancellationToken),
                TidyTarget.Leftover leftover => Leftover(line.Name, await leftovers.RemoveAsync(leftover.Row, forced: false, cancellationToken)),
                TidyTarget.StaleSession stale => await StaleSessionAsync(stale.Session),
            };
        }
        catch (Exception failure) when (failure is not OperationCanceledException)
        {
            log.Record(new Failed(FailureSite.TidyUp, CodeName.For(line.Target.GetType()), ExceptionSummary.From(failure)));

            return Tidied.Keeping(line.Name, new KeptBecause.Failed());
        }

        async Task<Tidied> StaleSessionAsync(Session.Background session)
        {
            await DeleteSessionAsync(session, cancellationToken);

            return new Tidied(TidyCounts.None with { Sessions = 1 }, []);
        }
    }

    private async Task<Tidied> WorktreeAsync(string name, TidyTarget.Worktree target, CancellationToken cancellationToken)
    {
        IReadOnlyList<Session> listed = (await claude.ListSessionsAsync(cancellationToken)).Sessions;
        if (WorktreeInventory.WithSessions([target.Row], listed)[0].Session is WorktreeSession.Running running)
        {
            return Tidied.Keeping(name, new KeptBecause.Refused(new RemovalReason.LiveSession(running.Name)));
        }

        // A session removed elsewhere since the scan has nothing left to delete.
        Session.Background[] stopped = [.. target.Stopped.Where(session => listed.Any(other => other is Session.Background background && background.JobId == session.JobId))];
        foreach (Session.Background session in stopped)
        {
            await DeleteSessionAsync(session, cancellationToken);
        }

        bool createdHere = (await createdWorktrees.ReadCreatedWorktreesAsync()).Any(created => created.Path == target.Row.Path);
        RemoveWorktreeOutcome removed = await remover.CarryOutAsync(target.Row, new RemovalDecision.RemoveWorktree(Forced: false), createdHere, cancellationToken);
        TidyCounts sessions = TidyCounts.None with { Sessions = stopped.Length };

        return removed switch
        {
            RemoveWorktreeOutcome.BranchKept branchKept => await WithBranchDeletedAsync(branchKept.Branch, sessions, cancellationToken),
            RemoveWorktreeOutcome.RemovedBranchNotDeleted notDeleted => await WithBranchDeletedAsync(new BranchToConfirm(target.Row.Repository, notDeleted.Branch), sessions, cancellationToken),
            RemoveWorktreeOutcome.Refused refused => new Tidied(sessions, [new KeptLine(name, new KeptBecause.Refused(refused.Reason))]),
            RemoveWorktreeOutcome.InUse => new Tidied(sessions, [new KeptLine(name, new KeptBecause.InUse())]),
            RemoveWorktreeOutcome => new Tidied(sessions with { Worktrees = 1 }, []),
        };
    }

    /// <summary>The worktree is gone; its branch, which the remover would have asked about, goes with it, with force because the line was judged to lose nothing.</summary>
    private async Task<Tidied> WithBranchDeletedAsync(BranchToConfirm branch, TidyCounts sessions, CancellationToken cancellationToken)
    {
        await git.DeleteBranchAsync(branch.Repository.Value, branch.Branch.Value, force: true, cancellationToken);

        return new Tidied(sessions with { Worktrees = 1 }, []);
    }

    private async Task<Tidied> BranchAsync(WorktreeRow row, CancellationToken cancellationToken)
    {
        if (row.Head is Head.OnBranch on)
        {
            await git.DeleteBranchAsync(row.Repository.Value, on.Branch.Value, force: true, cancellationToken);
        }

        return new Tidied(TidyCounts.None with { Branches = 1 }, []);
    }

    private static Tidied Leftover(string name, RemoveWorktreeOutcome removed) => removed switch
    {
        RemoveWorktreeOutcome.Refused refused => Tidied.Keeping(name, new KeptBecause.Refused(refused.Reason)),
        RemoveWorktreeOutcome.InUse => Tidied.Keeping(name, new KeptBecause.InUse()),
        RemoveWorktreeOutcome => new Tidied(TidyCounts.None with { Folders = 1 }, []),
    };

    private async Task DeleteSessionAsync(Session.Background session, CancellationToken cancellationToken)
    {
        await claude.RemoveAsync(session.JobId, cancellationToken);
        await descriptions.ForgetDescriptionAsync(session.JobId);
        await tabs.CloseAsync(session);
    }

    private static TidyCounts Added(TidyCounts total, TidyCounts more) =>
        new(total.Worktrees + more.Worktrees, total.Branches + more.Branches, total.Folders + more.Folders, total.Sessions + more.Sessions);

    private sealed record Tidied(TidyCounts Counts, IReadOnlyList<KeptLine> Kept)
    {
        public static Tidied Keeping(string name, KeptBecause because) => new(TidyCounts.None, [new KeptLine(name, because)]);
    }
}