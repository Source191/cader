namespace Source191.Cader.Application;

/// <summary>What a change in a watched folder does: nothing, mark its repository to be read again by the next scan, or start a refresh too.</summary>
public enum ChangeEffect
{
    None,

    /// <summary>A repository's references, its config or a worktree's lock changed: the next scan reads that repository again, but no scan starts for it.</summary>
    StaleOnly,

    /// <summary>Something the tab shows came, went or changed its branch, or changes were lost: a refresh starts, and a repository's change also marks it.</summary>
    Rescan,
}