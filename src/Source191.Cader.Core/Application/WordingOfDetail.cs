using Source191.Cader.Application.Detail;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using System.Globalization;

namespace Source191.Cader.Application;

/// <summary>The detail pane's words: what the selected session's or worktree's row does not show.</summary>
public static partial class Wording
{
    /// <summary>The rows a session's facts take.</summary>
    public const int SessionFactRows = 7;

    /// <summary>The rows a worktree's facts take.</summary>
    public const int WorktreeFactRows = 4;

    /// <summary>The most commits or changed files a worktree's pane lists; a line beneath says how many more.</summary>
    public const int DetailListedItems = 5;

    private const string Unavailable = "unavailable";
    private const string NotInARepository = "not in a repository";
    private const string FolderGoneWords = "folder gone";

    /// <summary>A session's facts in five rows of two columns, the left one two of the pane's columns wide, then its account and its description, each across the pane; its state and pull request are in the row.</summary>
    public static DetailContent Detail(SessionDetail detail, DateTimeOffset now, TimeZoneInfo zone)
    {
        SessionRow row = detail.Row;
        Session session = row.Session;
        IReadOnlyList<IReadOnlyList<DetailLine>> facts =
        [
            [WaitingLine(WaitingFor(row)), new("Started", TimeAgo(session.StartedAt, now, zone), TextTone.Plain, Span: 1)],
            [
                new("Folder", session.WorkingDirectory.Value, TextTone.Plain, Span: 2),
                new("Prompted", detail.LastPromptedAt is LastPrompt.Seen prompted ? TimeAgo(prompted.At, now, zone) : "not seen since the console started", TextTone.Plain, Span: 1),
            ],
            [new("Worktree", PlaceOf(row), TextTone.Plain, Span: 2), new("Session", session.SessionId.Value, TextTone.Plain, Span: 1)],
            [new("Branch", HeadLine(row.Head), TextTone.Plain, Span: 2), new("Tab", TabLine(row), TextTone.Plain, Span: 1)],
            [new("Changes", CountsLine(detail.Counts, row, now), TextTone.Plain, Span: 2), new("Memory", MemoryLine(row.Memory), TextTone.Plain, Span: 1)],
            [AccountLine(row.Account)],
            [new("Description", DescriptionLine(row.Description), TextTone.Plain, Span: 3)],
        ];

        return new DetailContent(Name(session.Name), facts, []);
    }

    /// <summary>A worktree's facts in four rows, its health and changes across the pane, and its unpushed commits or changed files beneath.</summary>
    public static DetailContent Detail(WorktreeDetail detail, DateTimeOffset now, TimeZoneInfo zone)
    {
        WorktreeRow row = detail.Row;
        IReadOnlyList<DetailLine> health = [new("Health", HealthLine(row.Health), ToneOf(row.Health.Kind), Span: 3)];
        IReadOnlyList<DetailLine> branch = [new("Branch", FlaggedBranchLine(row, detail.Merge), TextTone.Plain, Span: 2), new("PR", PullRequestLine(row.PullRequest), TextTone.Plain, Span: 1)];
        IReadOnlyList<IReadOnlyList<DetailLine>> facts = row.Placement switch
        {
            Placement.Folder =>
            [
                health,
                branch,
                [
                    new("Folder", row.Path.Value, TextTone.Plain, Span: 2),
                    new("Created", detail.Created is WorktreeOrigin.CreatedHere created ? $"by Cader, {DayAndTime(created.Record.CreatedAt, now, zone)}" : "not by Cader", TextTone.Plain, Span: 1),
                ],
                [new("Changes", $"{Count(row.DirtyFiles, "changed file")} · {Count(row.UnpushedCommits, "unpushed commit")}", row.DirtyFiles + row.UnpushedCommits > 0 ? TextTone.Amber : TextTone.Plain, Span: 3)],
            ],
            Placement.NoFolder => [health, branch, [new("Repository", row.Repository.Value, TextTone.Plain, Span: 3)], [NoFolderChanges(row)]],
        };

        return new DetailContent(row.Name, facts, row.Placement is Placement.Folder ? Listing(detail, now) : []);
    }

    /// <summary>A branch row's commits at risk, which d and D weigh; an origin row has no local branch to lose anything from.</summary>
    private static DetailLine NoFolderChanges(WorktreeRow row) => row switch
    {
        { Health.Kind: WorktreeHealthKind.Origin } => new("Changes", "no local branch", TextTone.Plain, Span: 3),
        { UnpushedCommits: > 0 } => new("Changes", Count(row.UnpushedCommits, "unpushed commit"), TextTone.Amber, Span: 3),
        _ => new("Changes", Count(row.UnpushedCommits, "unpushed commit"), TextTone.Plain, Span: 3),
    };

    /// <summary>
    /// A flagged branch, then its flag's reason in the merge words' place ("c-new-bug · 1 commit after #298 merged"), so
    /// the reason fits in full beside the pull request; an unflagged branch with its merge state.
    /// </summary>
    private static string FlaggedBranchLine(WorktreeRow row, DetailFact<MergeState> merge)
    {
        string reason = BranchReason(row);

        return reason.Length == 0 ? BranchLine(row.Head, merge) : $"{HeadLine(row.Head)} · {reason}";
    }

    /// <summary>The listing's reason, a first prompt for a session that needs input and has never had one, or nothing.</summary>
    private static WaitingReason WaitingFor(SessionRow row) => row switch
    {
        { Session.WaitingFor: WaitingReason.Given given } => given,
        { Session.State.Kind: DisplayStateKind.NeedsInput, HasTranscript: false } => new WaitingReason.Given("a first prompt"),
        _ => new WaitingReason.None(),
    };

    private static DetailLine WaitingLine(WaitingReason reason) => reason switch
    {
        WaitingReason.Given given => new("Waiting", given.Text, TextTone.Amber, Span: 2),
        WaitingReason.None => new("Waiting", "nothing", TextTone.Plain, Span: 2),
    };

    private static string MemoryLine(SessionMemory memory) => memory switch
    {
        SessionMemory.Measured measured => $"{Memory(measured.Size)} (m for the breakdown)",
        SessionMemory.NothingToMeasure => "nothing to measure",
    };

    /// <summary>Where in its repository the session runs: the main checkout, a path inside it, or a linked worktree's slug (its folder's name without the repository's).</summary>
    private static string PlaceOf(SessionRow row) => row.Location switch
    {
        SessionLocation.InRepository inRepository => PlaceIn(inRepository, row.Session.WorkingDirectory),
        SessionLocation.Outside => NotInARepository,
        SessionLocation.FolderGone => FolderGoneWords,
    };

    private static string PlaceIn(SessionLocation.InRepository repository, FolderPath folder)
    {
        FolderPath checkout = repository.Checkout;
        if (folder.Equals(checkout))
        {
            return "main checkout";
        }

        if (folder.IsUnder(checkout))
        {
            return folder.Value[(checkout.Value.Length + 1)..];
        }

        string prefix = repository.Name + "-";

        return folder.Name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? folder.Name[prefix.Length..] : folder.Name;
    }

    private static string TabLine(SessionRow row) => row switch
    {
        { Session: Session.Interactive } => "its own terminal",
        { Tab: LiveTab.Open open } => $"open, {open.Colour.Name.ToLowerInvariant()}",
        _ => "none",
    };

    private static string HeadLine(Head head) => head switch
    {
        Head.OnBranch on => on.Branch.Value,
        Head.Detached => "none",
        Head.Unknown => "none",
    };

    /// <summary>The pull request, or why none is shown: none itself only when the host listed none for the branch.</summary>
    private static string PullRequestLine(PullRequestLookup lookup) => lookup switch
    {
        PullRequestLookup.Found => $"{PullRequestCell(lookup)} (p opens it)",
        PullRequestLookup.Missing missing => PullRequestGapLine(missing),
    };

    private static string PullRequestGapLine(PullRequestLookup.Missing missing) => missing.Gap switch
    {
        PullRequestGap.NoBranch => "no branch",
        PullRequestGap.NoRemote => "no origin remote",
        PullRequestGap.UnknownHost => "not on GitHub or Azure DevOps",
        PullRequestGap.CliMissing => $"needs {Cli(missing.Host)}",
        PullRequestGap.NotSignedIn => $"sign in with {SignIn(missing.Host)}",
        PullRequestGap.Looking => "being looked up",
        PullRequestGap.Failed => "could not be looked up",
        PullRequestGap.NoPullRequest => "none",
        PullRequestGap.BranchNotGivenToAz => "branch name not given to az",
    };

    /// <summary>The counts git gave, or why none were read: outside a repository, or a folder that has gone.</summary>
    private static string CountsLine(DetailFact<WorktreeCounts> counts, SessionRow row, DateTimeOffset now) => counts switch
    {
        DetailFact<WorktreeCounts>.Known known => CountsText(known.Value, now),
        DetailFact<WorktreeCounts>.NotApplicable when row.Location is SessionLocation.FolderGone => FolderGoneWords,
        DetailFact<WorktreeCounts>.NotApplicable => NotInARepository,
        _ => Unavailable,
    };

    private static string CountsText(WorktreeCounts counts, DateTimeOffset now)
    {
        string last = counts.LastCommitAt is LastCommit.Made made ? $" · last commit {Durations.Age(now - made.At)} ago" : string.Empty;

        return $"{Count(counts.DirtyFiles, "changed file")} · {Count(counts.UnpushedCommits, "unpushed commit")}{last}";
    }

    private static string HealthLine(WorktreeHealth health)
    {
        string kind = HealthWord(health.Kind);

        return health.Reason is HealthReason.None ? kind : $"{kind}: {Describe(health.Reason)}";
    }

    private static string BranchLine(Head head, DetailFact<MergeState> merge) => (head, merge) switch
    {
        (Head.Detached, _) => "none",
        (Head.Unknown, _) => "none",
        (Head.OnBranch on, DetailFact<MergeState>.Known known) => $"{on.Branch.Value}, {(known.Value.Merged ? "merged" : "not merged")} into {known.Value.Into}",
        (Head.OnBranch on, DetailFact<MergeState>.Unavailable) => $"{on.Branch.Value}, merge state unavailable",
        (Head.OnBranch on, _) => on.Branch.Value,
    };

    /// <summary>The unpushed commits as far as they were read, then how many more; or the changed files; or that git could not be read.</summary>
    private static List<DetailLine> Listing(WorktreeDetail detail, DateTimeOffset now) => (detail.Commits, detail.ChangedFiles) switch
    {
        (DetailFact<IReadOnlyList<UnpushedCommit>>.Known commits, _) => Listed("Unpushed", [.. commits.Value.Select(commit => $"{commit.Hash}  {Durations.Age(now - commit.At)}  {commit.Subject}")], detail.Row.UnpushedCommits),
        (_, DetailFact<IReadOnlyList<string>>.Known files) => Listed("Changed", files.Value, detail.Row.DirtyFiles),
        (DetailFact<IReadOnlyList<UnpushedCommit>>.Unavailable, _) or (_, DetailFact<IReadOnlyList<string>>.Unavailable) => [new("Git", Unavailable, TextTone.Plain, Span: 1)],
        _ => [],
    };

    private static List<DetailLine> Listed(string label, IReadOnlyList<string> items, int total)
    {
        List<DetailLine> lines = [.. items.Select((item, index) => new DetailLine(index == 0 ? label : string.Empty, item, TextTone.Plain, 1))];
        if (total > items.Count)
        {
            lines.Add(new DetailLine(items.Count == 0 ? label : string.Empty, $"… {total - items.Count} more", TextTone.Grey, 1));
        }

        return lines;
    }

    /// <summary>A time today as its hour and minute with how long ago; another day with its date; both in the local zone.</summary>
    private static string TimeAgo(DateTimeOffset at, DateTimeOffset now, TimeZoneInfo zone) => $"{DayAndTime(at, now, zone)} ({Durations.Age(now - at)} ago)";

    /// <summary>Each moment takes the offset the zone had then, so a time from before the clocks changed keeps its own.</summary>
    private static string DayAndTime(DateTimeOffset at, DateTimeOffset now, TimeZoneInfo zone)
    {
        DateTimeOffset local = TimeZoneInfo.ConvertTime(at, zone);

        return IsToday(local, now, zone) ? local.ToString("HH:mm", CultureInfo.InvariantCulture) : local.ToString("d MMM HH:mm", CultureInfo.InvariantCulture);
    }
}