using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using IOPath = System.IO.Path;

namespace Source191.Cader.Application;

/// <summary>
/// Everything under the repository roots and the worktree root that is, or was, a worktree: git's own listing per repository, plus the
/// leftovers git has forgotten (orphans under .claude\worktrees, folders under a root or the worktree root whose registration is gone, empty folders
/// that worktree tools leave behind, and any empty folder under the worktree root, which git leaves when a program held a worktree's folder as it
/// was removed). Read-only: nothing here deletes or changes git state but the origin pruner it starts after a scan that shows an origin row.
/// </summary>
public sealed class WorktreeInventory(IGit git, IFolders folders, CurrentSettings settings, PullRequestCatalogue pullRequests, OriginPruner pruner, StaleRepositories stale, TimeProvider clock, DiagnosticLog log)
{
    private readonly ConcurrentDictionary<FolderPath, RepositoryLayout> layouts = new();
    private readonly WorktreeInspector inspector = new(git);
    private readonly OncePerFolder unreadableRepositories = new(log, FailureSite.Load, CodeName.For(typeof(WorktreeInventory)));
    private readonly OncePerFolder unreadableWorktrees = new(log, FailureSite.Load, CodeName.For(typeof(WorktreeInventory)));
    private readonly OncePerFolder unreadableBranches = new(log, FailureSite.Load, CodeName.For(typeof(WorktreeInventory)));
    private readonly OncePerFolder uncountableBranches = new(log, FailureSite.Load, CodeName.For(typeof(WorktreeInventory)));

    private readonly SharedSnapshot<IReadOnlyList<FolderPath>> latestRepositories = new([]);

    private const string GitDirPrefix = "gitdir:";

    // A git read is mostly process start-up (about 80 ms); eight at once brings a scan of about 120 reads under the 3-second slow line without crowding the machine.
    private const int ScanSlots = 8;

    /// <summary>What a child of a repository root is: a repository, a worktree whose registration may be gone, an empty folder a tool left behind, or none of these.</summary>
    private enum FolderKind
    {
        Repository,
        Candidate,
        EmptyLeftover,
        Other,
    }

    /// <summary>The repositories under the roots that the latest scan found, in name order; none before the first scan.</summary>
    public IReadOnlyList<FolderPath> Repositories => latestRepositories.Value;

    /// <summary>
    /// A scan that reads every repository again, for F5 and the reload after an action: every repository is marked first,
    /// so a scan still running from before also leaves nothing it read for the next to reuse.
    /// </summary>
    public Task<IReadOnlyList<WorktreeRow>> ScanEveryRepositoryAsync(IProgress<ScanProgress> progress, CancellationToken cancellationToken)
    {
        stale.MarkEvery();

        return ScanAsync(progress, cancellationToken);
    }

    /// <summary>
    /// The rows as git and the disc give them, each with no session; <see cref="WithSessions"/> marks the sessions once a
    /// listing has arrived, so no git read waits for one. A repository's layout is read again only when it is stale; each
    /// live worktree's counts and everything on disc are read every time. A scan that reads more than one layout again
    /// reports its progress as each repository's reads return (<see cref="ScanProgress"/>); any other reports nothing.
    /// </summary>
    public async Task<IReadOnlyList<WorktreeRow>> ScanAsync(IProgress<ScanProgress> progress, CancellationToken cancellationToken)
    {
        // Taken before anything is read, so every change heard from now on is newer than each layout this scan reads.
        ScanStart start = new(stale.Stamp(), clock.GetUtcNow());
        Settings snapshot = settings.Value;
        List<WorktreeRow> rootLeftovers = [];
        List<FolderPath> repositories = [];
        List<FolderPath> candidates = [];

        foreach (FolderPath root in snapshot.RepositoryRoots.Where(root => folders.DirectoryExists(root.Value)))
        {
            foreach (FolderPath child in Paths(folders.Directories(root.Value)).OrderBy(child => child.Key, StringComparer.Ordinal))
            {
                switch (Classify(child))
                {
                    case FolderKind.Repository:
                        repositories.Add(child);
                        break;
                    case FolderKind.Candidate:
                        candidates.Add(child);
                        break;
                    case FolderKind.EmptyLeftover:
                        rootLeftovers.Add(EmptyLeftover(root, child));
                        break;
                    case FolderKind.Other:
                        break;
                }
            }
        }

        latestRepositories.Replace([.. repositories]);
        // A repository gone from the roots takes its layout with it, so one cloned again in its place is read afresh.
        foreach (FolderPath gone in layouts.Keys.Except(repositories).ToList())
        {
            layouts.TryRemove(gone, out _);
        }

        IReadOnlyList<FolderPath> underWorktreeRoot = [.. WorktreeRootChildren(snapshot)];
        candidates.AddRange(underWorktreeRoot.Where(child => folders.FileExists(IOPath.Combine(child.Value, ".git"))));

        // Read together, merged in name order: a repository's orphans are judged against its own registrations and those before it, as a serial scan judged them.
        using ReadSlots slots = new(ScanSlots);
        RepositoryLayout?[] held = [.. repositories.Select(repository => Reusable(repository, start))];
        Task<Registrations>[] reading = [.. repositories.Zip(held, (repository, layout) => RegisteredRowsAsync(repository, layout, start, slots, cancellationToken))];
        Task<Registrations[]> all = Task.WhenAll(reading);
        Merged merged = new();
        try
        {
            // Only a scan with more than one layout to read takes long enough to be worth following.
            if (held.Count(layout => layout is null) > 1)
            {
                await ReportAsReadAsync(progress, repositories, reading, merged, slots, cancellationToken);
            }
        }
        finally
        {
            // Every read ends before the scan does, whatever the reports met, so none outlives the slots it holds.
            await ((Task)all).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }

        Registrations[] found = await all;
        for (int index = merged.Count; index < repositories.Count; index++)
        {
            Merge(merged, repositories[index], found[index]);
        }

        List<WorktreeRow> rows = [.. rootLeftovers, .. merged.Rows];
        rows.AddRange(merged.LivePointers.Where(pointer => !merged.Registered.Contains(pointer.Folder)).Select(pointer => UnlistedLiveWorktree(pointer, repositories)));
        rows.AddRange(candidates.Where(candidate => !merged.Registered.Contains(candidate)).Select(BrokenWorktree));
        rows.AddRange(underWorktreeRoot.Where(child => !merged.Registered.Contains(child) && folders.IsEmpty(child.Value)).Select(child => EmptyLeftover(snapshot.WorktreeRoot, child)));

        // Never awaited: the rows show what the catalogue already holds, and the next rescan picks up what lands.
        _ = pullRequests.RefreshStaleAsync(BranchesOf([.. rows, .. merged.OriginCandidates]));

        IReadOnlyList<WorktreeRow> shown = await ShownAsync(rows, merged, slots, cancellationToken);

        // Never awaited: only the prune reaches origin, and the next rescan stops listing what it removed.
        _ = pruner.PruneDueAsync(shown.Where(row => row.Health.Kind is WorktreeHealthKind.Origin).Select(row => row.Repository));

        return shown;
    }

    private FolderKind Classify(FolderPath child)
    {
        string gitPath = IOPath.Combine(child.Value, ".git");
        if (folders.DirectoryExists(gitPath))
        {
            return FolderKind.Repository;
        }

        if (folders.FileExists(gitPath))
        {
            return FolderKind.Candidate;
        }

        return IsEmptyLeftover(child) ? FolderKind.EmptyLeftover : FolderKind.Other;
    }

    /// <summary>Each row's repository and branch, for the rows whose head is on one.</summary>
    private static IEnumerable<(FolderPath Checkout, BranchName Branch)> BranchesOf(IEnumerable<WorktreeRow> rows)
    {
        foreach (WorktreeRow row in rows)
        {
            if (row.Head is Head.OnBranch on)
            {
                yield return (row.Repository, on.Branch);
            }
        }
    }

    /// <summary>A leftover's head is Unknown, so the catalogue answers no branch to look up, as the row's default does.</summary>
    private WorktreeRow WithPullRequest(WorktreeRow row) => row with { PullRequest = pullRequests.Find(row.Repository, row.Head) };

    /// <summary>The paths among folder listings that are full paths; anything else is skipped.</summary>
    private static IEnumerable<FolderPath> Paths(IEnumerable<string> texts) => texts.Parsed<FolderPath>();

    /// <summary>
    /// The worktree root's children. Those with a .git file are broken when no repository lists them, or elsewhere when
    /// their gitdir still exists (see <see cref="BrokenWorktree"/>); empty ones are empty leftovers, which is what git
    /// leaves when a program held a worktree's folder as it was removed. A root that is also a repository root was
    /// scanned already.
    /// </summary>
    private IEnumerable<FolderPath> WorktreeRootChildren(Settings snapshot)
    {
        FolderPath worktreeRoot = snapshot.WorktreeRoot;
        if (snapshot.RepositoryRoots.Contains(worktreeRoot) || !folders.DirectoryExists(worktreeRoot.Value))
        {
            return [];
        }

        return Paths(folders.Directories(worktreeRoot.Value)).OrderBy(child => child.Key, StringComparer.Ordinal);
    }

    /// <summary>An empty folder no repository explains, its root standing in for the repository nothing on disc names.</summary>
    private WorktreeRow EmptyLeftover(FolderPath root, FolderPath folder) =>
        Leftover(root, folder, new WorktreeObservation.Unregistered(new GitPointer.NoGitFile(), UnregisteredFolder.EmptyLeftover), ownerExists: false);

    /// <summary>The scanned rows with the live session working in each folder; a row with no folder of its own (a branch or origin row) has none.</summary>
    public static IReadOnlyList<WorktreeRow> WithSessions(IReadOnlyList<WorktreeRow> rows, IReadOnlyList<Session> sessions) =>
        // A branch row's path is its repository, so a session in the main checkout is not the branch's.
        [.. rows.Select(row => row.Placement is Placement.NoFolder ? row : row with { Session = LiveSessionIn(row.Path, sessions) })];

    /// <summary>
    /// The rows with their pull requests and branch flags, then each origin candidate of the merged repositories whose
    /// landed lookup flags it left behind or closed; one still looking, or flagged nothing, waits for a later scan.
    /// </summary>
    private async Task<IReadOnlyList<WorktreeRow>> ShownAsync(List<WorktreeRow> rows, Merged merged, ReadSlots slots, CancellationToken cancellationToken)
    {
        // Every row is checked at once, each count in a slot, and the rows keep their order whichever answers first.
        WorktreeRow[] flagged = await Task.WhenAll(rows.Concat(merged.OriginCandidates).Select(row => FlaggedAsync(WithPullRequest(row), merged.Upstreams, merged.Read.GetValueOrDefault(row.Repository), slots, cancellationToken)));

        return [.. flagged.Take(rows.Count), .. flagged.Skip(rows.Count).Where(candidate => candidate.Flag is BranchFlagKind.LeftBehind or BranchFlagKind.Closed)];
    }

    /// <summary>
    /// Reports as each repository's reads return: how many have, in any order, and the rows of the longest run in name
    /// order whose reads all have, merged as the finished scan merges them, with their pull requests and flags. Stops at a
    /// read that failed, which the scan throws once every read has ended.
    /// </summary>
    private async Task ReportAsReadAsync(IProgress<ScanProgress> progress, List<FolderPath> repositories, Task<Registrations>[] reading, Merged merged, ReadSlots slots, CancellationToken cancellationToken)
    {
        IReadOnlyList<WorktreeRow> prefix = [];
        List<Task<Registrations>> pending = [.. reading];
        progress.Report(new ScanProgress(prefix, 0, reading.Length));
        while (pending.Count > 0)
        {
            if (!(await Task.WhenAny(pending)).IsCompletedSuccessfully)
            {
                return;
            }

            pending.RemoveAll(read => read.IsCompletedSuccessfully);
            while (merged.Count < reading.Length && reading[merged.Count].IsCompletedSuccessfully)
            {
                Merge(merged, repositories[merged.Count], await reading[merged.Count]);
            }

            // Shown again even when this read merged nothing new, so the report carries the pull requests landed meanwhile.
            prefix = await ShownAsync([.. merged.Rows], merged, slots, cancellationToken);
            progress.Report(new ScanProgress(prefix, reading.Length - pending.Count, reading.Length));
        }
    }

    /// <summary>Adds the next repository in name order: its rows, its orphans judged against every registration so far, its branch rows, its origin candidates, its upstreams and its layout.</summary>
    private void Merge(Merged merged, FolderPath repository, Registrations registrations)
    {
        merged.Read[repository] = registrations.Layout;
        merged.Registered.UnionWith(registrations.Folders);
        merged.Rows.AddRange(registrations.Rows);
        merged.Rows.AddRange(OrphanRows(repository, merged));
        merged.Rows.AddRange(registrations.Branches.Rows);
        merged.OriginCandidates.AddRange(registrations.Branches.OriginCandidates);
        foreach (GitBranch.Local local in registrations.Branches.Locals)
        {
            merged.Upstreams[(repository, local.Name)] = local.Upstream;
        }

        merged.Count++;
    }

    /// <summary>The repositories a scan has merged so far, in name order, and what they gave: their rows, the folders they register, their origin candidates, every local branch's upstream and each layout.</summary>
    private sealed class Merged
    {
        public int Count { get; set; }

        public HashSet<FolderPath> Registered { get; } = [];

        /// <summary>Folders under a repository's .claude\worktrees whose .git file points at a gitdir that exists, judged once every repository is merged.</summary>
        public List<LivePointer> LivePointers { get; } = [];

        public List<WorktreeRow> Rows { get; } = [];

        public List<WorktreeRow> OriginCandidates { get; } = [];

        public Dictionary<(FolderPath, BranchName), Upstream> Upstreams { get; } = [];

        public Dictionary<FolderPath, RepositoryLayout> Read { get; } = [];
    }

    /// <summary>
    /// The row's branch flag, counting the branch's commits after its pull request's head only when that pull request has
    /// merged with a recorded head. A branch row's commits at risk are none only when that count is exactly zero: they are
    /// inside what merged. A count git could not make leaves them as they were.
    /// </summary>
    private async Task<WorktreeRow> FlaggedAsync(WorktreeRow row, IReadOnlyDictionary<(FolderPath, BranchName), Upstream> upstreams, RepositoryLayout? layout, ReadSlots slots, CancellationToken cancellationToken)
    {
        if (row.Head is not Head.OnBranch on)
        {
            return row;
        }

        int? after = BranchFlags.TryMergedHead(row.PullRequest, out CommitId? head) ? await CommitsAfterAsync(row.Repository, RevisionOf(row, on.Branch), head, layout, slots, cancellationToken) : null;
        Upstream upstream = upstreams.GetValueOrDefault((row.Repository, on.Branch), new Upstream.None());

        return row with
        {
            Flag = BranchFlags.Of(row.PullRequest, upstream, after),
            CommitsAfterMerge = after ?? 0,
            UnpushedCommits = row.Health.Kind is WorktreeHealthKind.Branch && after == 0 ? 0 : row.UnpushedCommits,
        };
    }

    /// <summary>The count the layout holds for this revision and head, else git's, held with the layout when git could make it.</summary>
    private async Task<int?> CommitsAfterAsync(FolderPath repository, string revision, CommitId head, RepositoryLayout? layout, ReadSlots slots, CancellationToken cancellationToken)
    {
        if (layout is not null && layout.AfterMerge.TryGetValue((revision, head), out int held))
        {
            return held;
        }

        int? counted = await slots.InSlotAsync(() => git.CountCommitsAfterAsync(repository, revision, head, cancellationToken), cancellationToken);
        if (layout is not null && counted is int count)
        {
            layout.AfterMerge[(revision, head)] = count;
        }

        return counted;
    }

    /// <summary>An origin row's branch is origin's copy; every other row's is the local branch.</summary>
    private static string RevisionOf(WorktreeRow row, BranchName branch) => row.Health.Kind is WorktreeHealthKind.Origin ? $"refs/remotes/origin/{branch.Value}" : $"refs/heads/{branch.Value}";

    /// <summary>
    /// One branch listing per repository. An empty worktree listing is one git could not give (a real one always has the
    /// main checkout), so nothing says which branches are free, and no branch is listed.
    /// </summary>
    private async Task<RepositoryBranches> BranchesAsync(FolderPath repository, IReadOnlyList<GitWorktreeEntry> entries, ReadSlots slots, CancellationToken cancellationToken)
    {
        if (entries.Count == 0)
        {
            return RepositoryBranches.Unread;
        }

        HashSet<BranchName> checkedOut = [.. entries.Select(entry => entry.Head).OfType<Head.OnBranch>().Select(on => on.Branch)];

        return await unreadableBranches.RunAsync(repository, () => ListedBranchesAsync(repository, checkedOut, slots, cancellationToken), IsGitFailure, _ => RepositoryBranches.Unread);
    }

    /// <summary>
    /// A row for each local branch checked out nowhere, leaving out the one that tracks origin's default branch, and an
    /// origin candidate for each branch of yours only on origin but its default; origin's default is asked for only when
    /// there is either. A branch row whose commits at risk git cannot count is left out: nothing at risk is never guessed.
    /// </summary>
    private async Task<RepositoryBranches> ListedBranchesAsync(FolderPath repository, HashSet<BranchName> checkedOut, ReadSlots slots, CancellationToken cancellationToken)
    {
        IReadOnlyList<GitBranch> listed = await slots.InSlotAsync(() => git.ListBranchesAsync(repository, cancellationToken), cancellationToken);
        IReadOnlyList<GitBranch.Local> locals = [.. listed.OfType<GitBranch.Local>()];
        IReadOnlyList<GitBranch.Local> free = [.. locals.Where(branch => !checkedOut.Contains(branch.Name))];
        IReadOnlyList<GitBranch.OriginOnly> yours = [.. listed.OfType<GitBranch.OriginOnly>().Where(branch => branch.Mine)];
        if (free.Count == 0 && yours.Count == 0)
        {
            return new RepositoryBranches([], [], locals, Complete: true);
        }

        RemoteBranch? originDefault = RemoteBranch.TryParse(await slots.InSlotAsync(() => git.DefaultRemoteBranchAsync(repository.Value, cancellationToken), cancellationToken), out RemoteBranch? parsed) ? parsed : null;
        // Counted together, each in a slot, and kept in the listing's order whichever answers first.
        IReadOnlyList<GitBranch.Local> unused = [.. free.Where(branch => !(branch.Upstream is Upstream.Tracking tracking && tracking.Branch == originDefault))];
        int?[] atRisk = await Task.WhenAll(unused.Select(branch => uncountableBranches.RunAsync<int?>(repository, async () => await slots.InSlotAsync(() => git.CountCommitsOnNoRemoteAsync(repository, branch.Name, cancellationToken), cancellationToken), IsGitFailure, _ => null)));
        List<WorktreeRow> rows = [];
        foreach ((GitBranch.Local branch, int? counted) in unused.Zip(atRisk))
        {
            rows.AddRange(counted is int count ? [BranchRow(repository, branch, WorktreeHealth.CheckedOutNowhere) with { UnpushedCommits = count }] : []);
        }

        return new RepositoryBranches(rows, [.. yours.Where(branch => branch.Name != originDefault?.Branch).Select(branch => BranchRow(repository, branch, WorktreeHealth.OnlyOnOrigin))], locals, Complete: atRisk.All(counted => counted is not null));
    }

    private static WorktreeRow BranchRow(FolderPath repository, GitBranch branch, WorktreeHealth health) =>
        new(repository, repository, new Head.OnBranch(branch.Name), health, 0, 0, new LastCommit.Made(branch.TipAt), new WorktreeSession.None(), 0, OwnerExists: true, FolderExists: true);

    /// <summary>
    /// One repository's branches as the scan uses them: the branch rows, the origin rows that wait on their lookup, and
    /// every local branch for its upstream. Complete says no read behind them failed, so they may be kept for the next scan.
    /// </summary>
    private sealed record RepositoryBranches(IReadOnlyList<WorktreeRow> Rows, IReadOnlyList<WorktreeRow> OriginCandidates, IReadOnlyList<GitBranch.Local> Locals, bool Complete)
    {
        public static RepositoryBranches Unread => new([], [], [], Complete: false);
    }

    /// <summary>
    /// The layout a scan kept for this repository, unless it is five minutes old (the safety net for a change no watch
    /// reported), the repository was marked stale after its read began, or a linked worktree's folder or .git file has come
    /// or gone on disc since, which git's listing reads (as prunable) but nothing in the git folder records.
    /// </summary>
    private RepositoryLayout? Reusable(FolderPath repository, ScanStart start) =>
        layouts.TryGetValue(repository, out RepositoryLayout? layout)
        && start.At - layout.Start.At < RefreshTimes.WorktreeLayout
        && !stale.MarkedSince(repository, layout.Start.Stamp)
        && layout.OnDisc.SequenceEqual(OnDisc(layout.Entries))
            ? layout
            : null;

    /// <summary>Whether each linked worktree's folder and its .git file exist, in the listing's order; a path that is not a full path has no row, so it is left out.</summary>
    private IReadOnlyList<(bool Folder, bool GitFile)> OnDisc(IReadOnlyList<GitWorktreeEntry> entries) =>
        [.. Paths(entries.Where(entry => !entry.IsMain).Select(entry => entry.Path)).Select(path => (folders.DirectoryExists(path.Value), folders.FileExists(IOPath.Combine(path.Value, ".git"))))];

    /// <summary>
    /// Keeps a layout unless one read by a later scan is already held, so an earlier scan that ends last never puts back
    /// what it read before. No two scans share a stamp.
    /// </summary>
    private void Keep(FolderPath repository, RepositoryLayout layout) =>
        layouts.AddOrUpdate(repository, layout, (_, held) => Math.Max(held.Start.Stamp, layout.Start.Stamp) == layout.Start.Stamp ? layout : held);

    /// <summary>A layout this scan read, kept for the next unless a read behind it failed; an empty worktree listing is one git could not give, so its branches are unread.</summary>
    private RepositoryLayout Kept(FolderPath repository, RepositoryLayout layout)
    {
        if (layout.Branches.Complete)
        {
            Keep(repository, layout);
        }

        return layout;
    }

    /// <summary>
    /// One repository's rows: its layout (the worktree listing and the branches) from the cache when it may still be used,
    /// otherwise read now and kept; each live worktree's counts are read on every scan.
    /// </summary>
    private async Task<Registrations> RegisteredRowsAsync(FolderPath repository, RepositoryLayout? held, ScanStart start, ReadSlots slots, CancellationToken cancellationToken)
    {
        // One unusable folder must not blank the whole view.
        IReadOnlyList<GitWorktreeEntry> entries = held?.Entries ?? await unreadableRepositories.RunAsync<IReadOnlyList<GitWorktreeEntry>>(repository, () => slots.InSlotAsync(() => git.ListWorktreesAsync(repository.Value, cancellationToken), cancellationToken), IsGitFailure, _ => []);

        List<FolderPath> paths = [];
        List<Task<InspectedRow>> rows = [];
        foreach (GitWorktreeEntry entry in entries.Where(entry => !entry.IsMain))
        {
            if (!FolderPath.TryParse(entry.Path, out FolderPath? path))
            {
                continue;
            }

            paths.Add(path);
            rows.Add(RegisteredRowAsync(repository, path, entry, slots, cancellationToken));
        }

        Task<RepositoryBranches> branches = held is null ? BranchesAsync(repository, entries, slots, cancellationToken) : Task.FromResult(held.Branches);
        InspectedRow[] inspected = await Task.WhenAll(rows);
        RepositoryBranches listed = await branches;
        RepositoryLayout layout = held ?? Kept(repository, new RepositoryLayout(entries, OnDisc(entries), listed, start));

        return new Registrations(paths, await Task.WhenAll(inspected.Select(row => WithLastCommitAsync(row, listed, slots, cancellationToken))), layout);
    }

    /// <summary>When a scan began: the stamp its layouts are judged stale against, and the time their age is counted from.</summary>
    private sealed record ScanStart(long Stamp, DateTimeOffset At);

    /// <summary>
    /// What the scan reads per repository and keeps between scans: git's worktree listing with what the disc held for it,
    /// the branches with their counts, when the read began, and each merged pull request's count of commits after its head
    /// by revision and head. Those counts also rest on origin's default branch, so they live and go with the layout, which
    /// any reference change marks stale; scans that share a layout add to them at once.
    /// </summary>
    private sealed record RepositoryLayout(IReadOnlyList<GitWorktreeEntry> Entries, IReadOnlyList<(bool Folder, bool GitFile)> OnDisc, RepositoryBranches Branches, ScanStart Start)
    {
        public ConcurrentDictionary<(string Revision, CommitId Head), int> AfterMerge { get; } = new();
    }

    /// <summary>A row on a branch the listing covers takes that branch's tip time; only a head the listing does not cover (detached, unknown, or the listing failed) asks git for it.</summary>
    private async Task<WorktreeRow> WithLastCommitAsync(InspectedRow inspected, RepositoryBranches listed, ReadSlots slots, CancellationToken cancellationToken)
    {
        WorktreeRow row = inspected.Row;
        if (!inspected.NeedsLastCommit)
        {
            return row;
        }

        if (row.Head is Head.OnBranch on && listed.Locals.FirstOrDefault(branch => branch.Name == on.Branch) is GitBranch.Local tip)
        {
            return row with { LastCommitAt = new LastCommit.Made(tip.TipAt) };
        }

        return row with { LastCommitAt = await slots.InSlotAsync(() => inspector.LastCommitAsync(row.Path, cancellationToken), cancellationToken) };
    }

    private async Task<InspectedRow> RegisteredRowAsync(FolderPath repository, FolderPath path, GitWorktreeEntry entry, ReadSlots slots, CancellationToken cancellationToken)
    {
        // The disc decides whether the folder exists; git's prunable says only that its .git file is gone, and such a
        // folder may still hold work, so it is counted like any leftover.
        bool folderExists = folders.DirectoryExists(path.Value);
        WorktreeHealth health = WorktreeHealth.From(new WorktreeObservation.Registered(folderExists, entry.Lock, entry.IsPrunable));

        return folderExists && !entry.IsPrunable
            ? await InspectedAsync(repository, path, entry, health, slots, cancellationToken)
            : new InspectedRow(new WorktreeRow(repository, path, entry.Head, health, 0, 0, new LastCommit.Unknown(), new WorktreeSession.None(), CountLeftoverFiles(path), OwnerExists: true, FolderExists: folderExists), NeedsLastCommit: false);
    }

    /// <summary>A registered worktree's row as far as its own counts go; NeedsLastCommit says its last commit is still to come from the branch listing or git.</summary>
    private sealed record InspectedRow(WorktreeRow Row, bool NeedsLastCommit);

    private async Task<InspectedRow> InspectedAsync(FolderPath repository, FolderPath path, GitWorktreeEntry entry, WorktreeHealth health, ReadSlots slots, CancellationToken cancellationToken)
    {
        return await unreadableWorktrees.RunAsync(
            path,
            async () =>
            {
                WorktreeCounts counts = await inspector.CountWithoutLastCommitAsync(path, slots, cancellationToken);

                return new InspectedRow(
                    new WorktreeRow(
                        repository,
                        path,
                        entry.Head,
                        health,
                        counts.DirtyFiles,
                        counts.UnpushedCommits,
                        counts.LastCommitAt,
                        new WorktreeSession.None(),
                        LeftoverFileCount: 0,
                        OwnerExists: true,
                        FolderExists: true),
                    NeedsLastCommit: true);
            },
            IsGitFailure,
            _ => new InspectedRow(new WorktreeRow(repository, path, entry.Head, health, 0, 0, new LastCommit.Unknown(), new WorktreeSession.None(), 0, OwnerExists: true, FolderExists: true), NeedsLastCommit: false));
    }

    private static bool IsGitFailure(Exception exception) => exception is GitException;

    /// <summary>
    /// The folders under the repository's .claude\worktrees that no repository merged so far lists. One whose .git file
    /// points at a gitdir that exists may be a live worktree of a repository not merged yet or outside the roots, so it
    /// is set aside for <see cref="UnlistedLiveWorktree"/>; the rest are orphans, or broken when their pointer leads nowhere.
    /// </summary>
    private List<WorktreeRow> OrphanRows(FolderPath repository, Merged merged)
    {
        FolderPath claudeWorktrees = repository.Combine(IOPath.Combine(".claude", "worktrees"));
        if (!folders.DirectoryExists(claudeWorktrees.Value))
        {
            return [];
        }

        List<WorktreeRow> orphans = [];
        foreach (FolderPath folder in Paths(folders.Directories(claudeWorktrees.Value)).Where(folder => !merged.Registered.Contains(folder)).OrderBy(folder => folder.Key, StringComparer.Ordinal))
        {
            bool hasGitFile = folders.FileExists(IOPath.Combine(folder.Value, ".git"));
            if (hasGitFile && TryGitDirOf(folder, out FolderPath? gitDir) && folders.DirectoryExists(gitDir.Value))
            {
                merged.LivePointers.Add(new LivePointer(repository, folder, gitDir));
                continue;
            }

            GitPointer pointer = hasGitFile ? new GitPointer.TargetGone() : new GitPointer.NoGitFile();
            orphans.Add(Leftover(repository, folder, new WorktreeObservation.Unregistered(pointer, UnregisteredFolder.UnderClaudeWorktrees), ownerExists: true));
        }

        return orphans;
    }

    /// <summary>A .claude\worktrees folder whose .git file points at a gitdir that exists, found in <see cref="OrphanRows"/>.</summary>
    private sealed record LivePointer(FolderPath Repository, FolderPath Folder, FolderPath GitDir);

    /// <summary>
    /// A set-aside folder no repository lists once all are merged. Its gitdir's repository was scanned and lists the
    /// registration at another folder, so this is a copy of a worktree's folder: an orphan. Any other repository is
    /// outside the roots, so this is a live checkout of it: elsewhere, never deleted as a leftover.
    /// </summary>
    private WorktreeRow UnlistedLiveWorktree(LivePointer pointer, List<FolderPath> scanned)
    {
        FolderPath owner = RepositoryOf(pointer.GitDir);

        return scanned.Contains(owner)
            ? Leftover(pointer.Repository, pointer.Folder, new WorktreeObservation.Unregistered(new GitPointer.TargetExists(), UnregisteredFolder.UnderClaudeWorktrees), ownerExists: true)
            : Leftover(owner, pointer.Folder, new WorktreeObservation.Unregistered(new GitPointer.RegisteredElsewhere(owner), UnregisteredFolder.UnderClaudeWorktrees), ownerExists: true);
    }

    /// <summary>
    /// A direct child of a root or the worktree root with a .git file that no repository under the roots lists. Its
    /// .git file names a folder that exists: a live checkout of a repository outside the roots (a linked worktree, one
    /// of a bare repository, or a checkout made with a separate git directory), so elsewhere, never a leftover. It names
    /// a folder that is gone, or none: broken, its registration gone.
    /// </summary>
    private WorktreeRow BrokenWorktree(FolderPath folder)
    {
        if (TryGitDirOf(folder, out FolderPath? gitDir) && folders.DirectoryExists(gitDir.Value))
        {
            FolderPath repository = RepositoryOf(gitDir);
            WorktreeObservation elsewhere = new WorktreeObservation.Unregistered(new GitPointer.RegisteredElsewhere(repository), UnregisteredFolder.Other);

            return Leftover(repository, folder, elsewhere, ownerExists: true);
        }

        FolderPath owner = gitDir is not null && IsRegistration(gitDir) ? RepositoryOf(gitDir) : folder.Parent ?? folder;
        bool ownerExists = folders.DirectoryExists(IOPath.Combine(owner.Value, ".git"));
        WorktreeObservation observation = new WorktreeObservation.Unregistered(new GitPointer.TargetGone(), UnregisteredFolder.Other);

        return Leftover(owner, folder, observation, ownerExists);
    }

    /// <summary>
    /// The folder the .git file's gitdir line names, a relative one read from the .git file's own folder as git does;
    /// false when the file names none or the text is no path.
    /// </summary>
    private bool TryGitDirOf(FolderPath folder, [MaybeNullWhen(false)] out FolderPath gitDir)
    {
        string? text = folders.Lines(IOPath.Combine(folder.Value, ".git"))
            .Where(candidate => candidate.StartsWith(GitDirPrefix, StringComparison.Ordinal))
            .Select(line => line[GitDirPrefix.Length..].Trim().Replace(IOPath.AltDirectorySeparatorChar, IOPath.DirectorySeparatorChar))
            .FirstOrDefault();

        return FolderPath.TryParse(text is null || IOPath.IsPathFullyQualified(text) ? text : IOPath.Combine(folder.Value, text), out gitDir);
    }

    /// <summary>A registration sits at <c>&lt;git directory&gt;\worktrees\&lt;name&gt;</c>.</summary>
    private static bool IsRegistration(FolderPath gitDir) => gitDir.Parent is FolderPath worktrees && string.Equals(worktrees.Name, "worktrees", StringComparison.OrdinalIgnoreCase) && worktrees.Parent is not null;

    /// <summary>
    /// The repository a gitdir belongs to, read from its shape: a registration's git directory is two levels up, and is
    /// the repository itself when it is a bare one or the parent of a folder named .git; a gitdir that is no
    /// registration is a git directory of its own (a checkout made with <c>--separate-git-dir</c>).
    /// </summary>
    private static FolderPath RepositoryOf(FolderPath gitDir)
    {
        FolderPath gitDirectory = IsRegistration(gitDir) && gitDir.Parent?.Parent is FolderPath twoUp ? twoUp : gitDir;

        return string.Equals(gitDirectory.Name, ".git", StringComparison.OrdinalIgnoreCase) && gitDirectory.Parent is FolderPath repository ? repository : gitDirectory;
    }

    private WorktreeRow Leftover(FolderPath repository, FolderPath folder, WorktreeObservation observation, bool ownerExists) => new(repository, folder, new Head.Unknown(), WorktreeHealth.From(observation), 0, 0, new LastCommit.Unknown(), new WorktreeSession.None(), CountLeftoverFiles(folder), ownerExists, FolderExists: folders.DirectoryExists(folder.Value));

    private bool IsEmptyLeftover(FolderPath folder)
    {
        bool leftoverName = folder.Name.EndsWith(".worktrees", StringComparison.OrdinalIgnoreCase);

        return leftoverName && folders.IsEmpty(folder.Value);
    }

    private int CountLeftoverFiles(FolderPath folder) => LeftoverFiles.Count(folders, folder);

    /// <summary>The first session with a process working in the worktree or a folder inside it.</summary>
    private static WorktreeSession LiveSessionIn(FolderPath worktree, IReadOnlyList<Session> sessions)
    {
        return sessions
            .Where(session => session is Session.Interactive or Session.Background { Process: JobProcess.Running })
            .Where(session => session.WorkingDirectory.IsUnder(worktree))
            .Select(WorktreeSession (session) => new WorktreeSession.Running(session.SessionId, session.Name))
            .FirstOrDefault(new WorktreeSession.None());
    }

    /// <summary>One repository's registered worktree folders and its rows, both in git's order, and the layout they came from, merged into the scan in repository order.</summary>
    private sealed record Registrations(IReadOnlyList<FolderPath> Folders, IReadOnlyList<WorktreeRow> Rows, RepositoryLayout Layout)
    {
        public RepositoryBranches Branches => Layout.Branches;
    }
}