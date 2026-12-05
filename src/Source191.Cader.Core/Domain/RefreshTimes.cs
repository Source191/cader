namespace Source191.Cader.Domain;

/// <summary>
/// Every time that decides how often Cader refreshes, reads again or reuses something, together because they act together.
/// A timeout, a threshold or a retry belongs beside the code it limits instead.
/// </summary>
public static class RefreshTimes
{
    /// <summary>The Sessions tab's timer until it is set: a safety net, since the folder watches report most changes within two seconds and each listing runs Claude Code.</summary>
    public static readonly RefreshInterval Sessions = RefreshInterval.From(30);

    /// <summary>The shown Worktrees tab's timer until it is set: a safety net too, which reads every worktree's status.</summary>
    public static readonly RefreshInterval Worktrees = RefreshInterval.From(15);

    /// <summary>How long a change waits for others, so a burst lands as one refresh.</summary>
    public static readonly TimeSpan ChangeGathering = TimeSpan.FromMilliseconds(500);

    /// <summary>The least time between refreshes for changes, so a folder that changes steadily never refreshes without pause.</summary>
    public static readonly TimeSpan ChangeSpacing = TimeSpan.FromSeconds(1);

    /// <summary>How often the wizard reads Claude Code's trust records again after F7 opened a trust tab, so the mark goes soon after the prompt is accepted.</summary>
    public static readonly TimeSpan TrustAgain = TimeSpan.FromSeconds(2);

    /// <summary>How long the selection rests on a row before its detail is read, so rows it only passes are never read.</summary>
    public static readonly TimeSpan DetailRest = TimeSpan.FromMilliseconds(150);

    /// <summary>How long a session folder's place in git is kept: one listing at the default timer.</summary>
    public static readonly TimeSpan SessionFolder = TimeSpan.FromSeconds(30);

    /// <summary>The safety net for a change no watch reported: one full read of each repository in twenty scans at the default timer.</summary>
    public static readonly TimeSpan WorktreeLayout = TimeSpan.FromMinutes(5);

    /// <summary>How long a repository's listed pull requests are kept: one gh or az run a minute for each repository on screen.</summary>
    public static readonly TimeSpan PullRequests = TimeSpan.FromSeconds(60);

    /// <summary>How long a listing that could not be made is kept, so a missing or signed-out CLI is asked less often.</summary>
    public static readonly TimeSpan PullRequestsUnavailable = TimeSpan.FromMinutes(3);

    /// <summary>How long a branch beyond a repository's latest listing is kept after it was looked up on its own.</summary>
    public static readonly TimeSpan PullRequestBranch = TimeSpan.FromMinutes(15);

    /// <summary>How long the login is kept: reading it runs Claude Code for about a second.</summary>
    public static readonly TimeSpan Login = TimeSpan.FromMinutes(15);

    /// <summary>The same while a listed session's account has not been seen, or a read failed, so logging in as it shows soon.</summary>
    public static readonly TimeSpan LoginWhileUnseen = TimeSpan.FromMinutes(1);

    /// <summary>How long a repository's user email is kept: a change is rare and only flips an origin branch's yours-flag.</summary>
    public static readonly TimeSpan GitEmail = TimeSpan.FromMinutes(10);

    /// <summary>The least time between prunes of a repository's records of origin.</summary>
    public static readonly TimeSpan OriginPrune = TimeSpan.FromHours(1);

    /// <summary>How long a base fetched while the wizard is open counts as fetched.</summary>
    public static readonly TimeSpan FetchedBase = TimeSpan.FromMinutes(1);

    /// <summary>The least time between checks for a newer release.</summary>
    public static readonly TimeSpan UpdateCheck = TimeSpan.FromHours(24);

    /// <summary>How often an open console looks whether that check is due: a laptop's sleep and a failed check are caught up within it.</summary>
    public static readonly TimeSpan UpdateDue = TimeSpan.FromHours(1);

    /// <summary>The least time between requests the update key makes, well inside GitHub's 60 an hour for an address, which other tools share.</summary>
    public static readonly TimeSpan UpdateAskAgain = TimeSpan.FromMinutes(5);
}