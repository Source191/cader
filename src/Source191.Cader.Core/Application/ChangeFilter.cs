using Source191.Cader.Ports;

namespace Source191.Cader.Application;

/// <summary>
/// What a change in a watched folder does, decided from the changed name alone, never the file's contents. An overflow
/// always rescans, since the changes it lost may have counted. A repository's git folder rescans only for a worktree's
/// record coming or going and a checked-out branch changing (<c>HEAD</c>). Its references, <c>packed-refs</c>,
/// <c>FETCH_HEAD</c>, its <c>config</c> (a branch's upstream) and a worktree's <c>locked</c> or <c>gitdir</c> file only
/// mark it stale: they change with git's everyday work and Cader's own prune, so rescanning for them would make every scan
/// start the next. The index, objects, logs and lock files do neither.
/// </summary>
public static class ChangeFilter
{
    private const string Worktrees = "worktrees";
    private const string Head = "HEAD";

    public static ChangeEffect EffectOf(WatchKind watch, FolderChange change) => change.Kind is FolderChangeKind.Overflowed ? ChangeEffect.Rescan : watch switch
    {
        WatchKind.ClaudeSessions => RescanWhen(Parts(change) is [string record] && record.EndsWith(".json", StringComparison.OrdinalIgnoreCase)),
        WatchKind.ClaudeJobs => RescanWhen(Parts(change) is [_, string state] && Named(state, "state.json")),
        WatchKind.Repository => InRepository(change),
        WatchKind.Root => RescanWhen(Parts(change) is [_] && ComesOrGoes(change)),
    };

    private static ChangeEffect RescanWhen(bool counts) => counts ? ChangeEffect.Rescan : ChangeEffect.None;

    private static ChangeEffect InRepository(FolderChange change) => change switch
    {
        _ when IsWorktreeRecord(change) || IsHead(change) => ChangeEffect.Rescan,
        _ when IsLayout(change) => ChangeEffect.StaleOnly,
        _ => ChangeEffect.None,
    };

    /// <summary><c>worktrees</c> itself, made with the first linked worktree and removed with the last, or one worktree's folder in it.</summary>
    private static bool IsWorktreeRecord(FolderChange change) => ComesOrGoes(change) && Parts(change) is { Length: 1 or 2 } and [string folder, ..] && Named(folder, Worktrees);

    /// <summary>The main checkout's <c>HEAD</c> or a linked worktree's, written when a checkout changes its branch.</summary>
    private static bool IsHead(FolderChange change) =>
        change.Kind is FolderChangeKind.Changed or FolderChangeKind.Renamed
        && Parts(change) switch
        {
            [string head] => Named(head, Head),
            [string folder, _, string head] => Named(folder, Worktrees) && Named(head, Head),
            _ => false,
        };

    /// <summary>
    /// A file the scan's worktree and branch listings read: a reference, <c>packed-refs</c>, <c>FETCH_HEAD</c>, <c>config</c>,
    /// or a worktree's <c>locked</c> or <c>gitdir</c>; never git's lock file or <c>packed-refs.new</c>, which a rename to the real name follows.
    /// </summary>
    private static bool IsLayout(FolderChange change) => Parts(change) switch
    {
        [.., string last] when last.EndsWith(".lock", StringComparison.OrdinalIgnoreCase) => false,
        [string first, ..] when Named(first, "refs") => true,
        [string file] => Named(file, "packed-refs") || Named(file, "FETCH_HEAD") || Named(file, "config"),
        [string folder, _, string file] => Named(folder, Worktrees) && (Named(file, "locked") || Named(file, "gitdir")),
        _ => false,
    };

    private static bool ComesOrGoes(FolderChange change) => change.Kind is FolderChangeKind.Created or FolderChangeKind.Deleted or FolderChangeKind.Renamed;

    private static bool Named(string part, string name) => string.Equals(part, name, StringComparison.OrdinalIgnoreCase);

    private static string[] Parts(FolderChange change) => change.Path.Split(['\\', '/'], StringSplitOptions.RemoveEmptyEntries);
}