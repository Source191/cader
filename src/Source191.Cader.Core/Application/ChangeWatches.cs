using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Application;

/// <summary>
/// Keeps one watch per planned folder, telling the schedule each feeds about the changes <see cref="ChangeFilter"/>
/// rescans for, and marking stale the repository of each git folder change it rescans or marks for (every repository
/// when a repository's watch overflows). <see cref="Follow"/> runs as the console opens and after each scan, on whichever
/// thread the scan ended on, and the changes arrive on pool threads, so the watches sit behind a lock; nothing a change
/// does takes it. Once disposed, a scan that ends as the console closes starts nothing.
/// </summary>
public sealed class ChangeWatches(IFolderChanges changes, RefreshSchedule sessions, RefreshSchedule worktrees, StaleRepositories stale, DiagnosticLog log) : IDisposable
{
    private readonly Lock gate = new();
    private readonly Dictionary<PlannedWatch, IDisposable> live = [];
    private bool disposed;

    /// <summary>Stops the watches no longer planned and starts the newly planned ones, leaving the rest running.</summary>
    public void Follow(IReadOnlyList<PlannedWatch> plan)
    {
        lock (gate)
        {
            if (disposed)
            {
                return;
            }

            foreach (PlannedWatch gone in live.Keys.Except(plan).ToList())
            {
                live[gone].Dispose();
                live.Remove(gone);
            }

            foreach (PlannedWatch added in plan.Where(watch => !live.ContainsKey(watch)).ToList())
            {
                live[added] = Start(added);
            }
        }
    }

    public void Dispose()
    {
        lock (gate)
        {
            disposed = true;
            foreach (IDisposable watch in live.Values)
            {
                watch.Dispose();
            }
        }
    }

    private IDisposable Start(PlannedWatch watch)
    {
        RefreshSchedule schedule = watch.Feeds switch
        {
            RefreshedTab.Sessions => sessions,
            RefreshedTab.Worktrees => worktrees,
        };

        try
        {
            return changes.Watch(watch.Folder, watch.Subfolders, change => Heard(watch, schedule, change));
        }
        catch (FolderWatchException)
        {
            // Kept in the plan as no watch, so it is recorded once and tried again only once it has left the plan and come back.
            log.Record(new WatchTrouble(watch.Kind, WatchTroubleKind.CouldNotStart));

            return new Unwatched();
        }
    }

    private void Heard(PlannedWatch watch, RefreshSchedule schedule, FolderChange change)
    {
        if (change.Kind is FolderChangeKind.Overflowed)
        {
            log.Record(new WatchTrouble(watch.Kind, WatchTroubleKind.Overflowed));
        }

        ChangeEffect effect = ChangeFilter.EffectOf(watch.Kind, change);
        if (watch.Kind is WatchKind.Repository && effect is not ChangeEffect.None)
        {
            Mark(watch.Folder, change);
        }

        if (effect is ChangeEffect.Rescan)
        {
            schedule.Changed();
        }
    }

    /// <summary>The repository is the git folder's parent; an overflow lost changes that may have been in any repository.</summary>
    private void Mark(FolderPath gitFolder, FolderChange change)
    {
        if (change.Kind is FolderChangeKind.Overflowed)
        {
            stale.MarkEvery();
        }
        else if (gitFolder.Parent is FolderPath repository)
        {
            stale.Mark(repository);
        }
    }

    /// <summary>A watch Windows refused: nothing to stop.</summary>
    private sealed class Unwatched : IDisposable
    {
        public void Dispose()
        {
            // Nothing was watched, so nothing is released.
        }
    }
}