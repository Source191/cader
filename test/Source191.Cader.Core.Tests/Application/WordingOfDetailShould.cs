using Source191.Cader.Application;
using Source191.Cader.Application.Detail;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application;

public sealed class WordingOfDetailShould
{
    private static readonly DateTimeOffset Now = new(2026, 10, 30, 14, 7, 0, TimeSpan.Zero);
    private static readonly FolderPath Worktree = FolderPath.From(@"C:\Users\me\source\worktrees\Northwind.Orders-fix-123");
    private static readonly FolderPath Repository = FolderPath.From(@"C:\Users\me\source\repos\Northwind.Orders");
    private static readonly TimeZoneInfo UnitedKingdom = TimeZoneInfo.FindSystemTimeZoneById("GMT Standard Time");
    private static readonly TimeZoneInfo Nairobi = TimeZoneInfo.FindSystemTimeZoneById("E. Africa Standard Time");

    [Fact]
    public void DescribeASessionAtAPermissionPrompt()
    {
        SessionRow row = Row(DisplayState.NeedsInput, process: new JobProcess.Running(4242)) with { Tab = new LiveTab.Open(new TabColour("Yellow", "#FFB900")), Memory = new SessionMemory.Measured(MemorySize.FromMegabytes(903)) };
        row = row with { Session = row.Session with { WaitingFor = new WaitingReason.Given("permission prompt") } };
        SessionDetail detail = new(row, new LastPrompt.NotSeen(), new DetailFact<WorktreeCounts>.Known(new WorktreeCounts(3, 0, new LastCommit.Made(Now.AddHours(-2)))));

        DetailContent content = Wording.Detail(detail, Now, TimeZoneInfo.Utc);

        content.Title.ShouldBe("fix-123");
        Rows(content).ShouldBe(
        [
            ["Waiting permission prompt", "Started 14:02 (5m ago)"],
            [@"Folder C:\Users\me\source\worktrees\Northwind.Orders-fix-123", "Prompted not seen since the console started"],
            ["Worktree fix-123", "Session 81cdb0f9-0000-4000-8000-000000000001"],
            ["Branch fix-123", "Tab open, yellow"],
            ["Changes 3 changed files · 0 unpushed commits · last commit 2h00m ago", "Memory 903 MB (m for the breakdown)"],
            ["Account not recorded by Claude Code for this session"],
            ["Description none (i adds one)"],
        ]);
        content.Facts.SelectMany(line => line).Select(line => line.Span).ShouldBe([2, 1, 2, 1, 2, 1, 2, 1, 2, 1, 3, 3]);
        content.Facts[0][0].Tone.ShouldBe(TextTone.Amber);
        content.Below.ShouldBeEmpty();
    }

    [Fact]
    public void SayASessionWaitsForAFirstPrompt()
    {
        SessionRow row = Row(DisplayState.NeedsInput, process: new JobProcess.Running(4242)) with { HasTranscript = false };

        DetailLine waiting = Wording.Detail(Detail(row), Now, TimeZoneInfo.Utc).Facts[0][0];

        (waiting.Text, waiting.Tone).ShouldBe(("a first prompt", TextTone.Amber));
    }

    [Fact]
    public void SayAWorkingSessionWaitsForNothing()
    {
        DetailLine waiting = Wording.Detail(Detail(Row(DisplayState.Working, process: new JobProcess.Running(4242))), Now, TimeZoneInfo.Utc).Facts[0][0];

        (waiting.Text, waiting.Tone).ShouldBe(("nothing", TextTone.Plain));
    }

    [Fact]
    public void LabelTheWaitingLineOfASessionThatWaitsForNothing()
    {
        DetailLine waiting = Wording.Detail(Detail(Row(DisplayState.Working, process: new JobProcess.Running(4242))), Now, TimeZoneInfo.Utc).Facts[0][0];

        waiting.Label.ShouldBe("Waiting");
    }

    [Theory]
    [InlineData(0, 0, TextTone.Plain)]
    [InlineData(1, 0, TextTone.Amber)]
    [InlineData(0, 1, TextTone.Amber)]
    public void ToneTheChangesOfAWorktreeOnlyWhenThereAreSome(int dirty, int unpushed, TextTone tone)
    {
        WorktreeDetail detail = new(WorktreeRowOf(unpushed, dirty), new WorktreeOrigin.NotCreatedHere(), new DetailFact<MergeState>.NotApplicable(), new DetailFact<IReadOnlyList<UnpushedCommit>>.NotApplicable(), new DetailFact<IReadOnlyList<string>>.NotApplicable());

        Wording.Detail(detail, Now, TimeZoneInfo.Utc).Facts[3][0].Tone.ShouldBe(tone);
    }

    [Fact]
    public void NameTheFoundPullRequestAndTheKeyThatOpensIt()
    {
        PullRequestLookup.Found found = new(new PullRequest(PullRequestHost.GitHub, 123, new Uri("https://github.com/northwind/Northwind.Orders/pull/123"), PullRequestState.Open, Now, new HeadCommit.NotRecorded(), new RecordedTime.NotRecorded()));
        WorktreeDetail detail = new(WorktreeRowOf(unpushed: 0, dirty: 0) with { PullRequest = found }, new WorktreeOrigin.NotCreatedHere(), new DetailFact<MergeState>.NotApplicable(), new DetailFact<IReadOnlyList<UnpushedCommit>>.NotApplicable(), new DetailFact<IReadOnlyList<string>>.NotApplicable());

        Rows(Wording.Detail(detail, Now, TimeZoneInfo.Utc))[1][1].ShouldBe($"PR {Wording.PullRequestCell(found)} (p opens it)");
        Wording.PullRequestCell(found).ShouldStartWith("#123");
    }

    [Theory]
    [InlineData(PullRequestGap.NoBranch, null, "no branch")]
    [InlineData(PullRequestGap.NoRemote, null, "no origin remote")]
    [InlineData(PullRequestGap.UnknownHost, null, "not on GitHub or Azure DevOps")]
    [InlineData(PullRequestGap.CliMissing, PullRequestHost.GitHub, "needs the GitHub CLI (gh)")]
    [InlineData(PullRequestGap.CliMissing, PullRequestHost.AzureDevOps, "needs the Azure CLI (az) with the azure-devops extension")]
    [InlineData(PullRequestGap.CliMissing, null, "needs the GitHub CLI (gh) or the Azure CLI (az)")]
    [InlineData(PullRequestGap.NotSignedIn, PullRequestHost.GitHub, "sign in with gh auth login")]
    [InlineData(PullRequestGap.NotSignedIn, PullRequestHost.AzureDevOps, "sign in with az login")]
    [InlineData(PullRequestGap.Looking, null, "being looked up")]
    [InlineData(PullRequestGap.Failed, PullRequestHost.GitHub, "could not be looked up")]
    [InlineData(PullRequestGap.NoPullRequest, PullRequestHost.GitHub, "none")]
    [InlineData(PullRequestGap.BranchNotGivenToAz, PullRequestHost.AzureDevOps, "branch name not given to az")]
    public void SayWhyNoPullRequestIsShown(PullRequestGap gap, PullRequestHost? host, string line)
    {
        LookupHost asked = host is PullRequestHost known ? new LookupHost.Known(known) : new LookupHost.NotRead();
        WorktreeRow row = WorktreeRowOf(unpushed: 0, dirty: 0) with { PullRequest = new PullRequestLookup.Missing(gap, asked) };

        Wording.Detail(NothingRead(row), Now, TimeZoneInfo.Utc).Facts[1][1].Text.ShouldBe(line);
    }

    [Fact]
    public void SayWhyABranchRowShowsNoPullRequest()
    {
        WorktreeRow row = NoFolderRowOf(WorktreeHealth.CheckedOutNowhere, "fix-123") with { PullRequest = new PullRequestLookup.Missing(PullRequestGap.CliMissing, new LookupHost.Known(PullRequestHost.GitHub)) };

        Wording.Detail(NothingRead(row), Now, TimeZoneInfo.Utc).Facts[1][1].Text.ShouldBe("needs the GitHub CLI (gh)");
    }

    [Fact]
    public void SayAMergedBranchIsMerged()
    {
        WorktreeDetail detail = new(WorktreeRowOf(unpushed: 0, dirty: 0), new WorktreeOrigin.NotCreatedHere(), new DetailFact<MergeState>.Known(new MergeState("origin/main", Merged: true)), new DetailFact<IReadOnlyList<UnpushedCommit>>.NotApplicable(), new DetailFact<IReadOnlyList<string>>.NotApplicable());

        Rows(Wording.Detail(detail, Now, TimeZoneInfo.Utc))[1][0].ShouldBe("Branch fix-123, merged into origin/main");
    }

    [Fact]
    public void LeaveOutTheLastCommitOfASessionWhoseLastCommitIsUnknown()
    {
        SessionDetail detail = new(Row(DisplayState.Idle, process: new JobProcess.Running(4242)), new LastPrompt.NotSeen(), new DetailFact<WorktreeCounts>.Known(new WorktreeCounts(3, 0, new LastCommit.Unknown())));

        Rows(Wording.Detail(detail, Now, TimeZoneInfo.Utc))[4][0].ShouldBe("Changes 3 changed files · 0 unpushed commits");
    }

    [Fact]
    public void SayGitIsUnavailableWhenEitherListingCouldNotBeRead()
    {
        WorktreeDetail commitsUnreadable = new(WorktreeRowOf(unpushed: 0, dirty: 0), new WorktreeOrigin.NotCreatedHere(), new DetailFact<MergeState>.NotApplicable(), new DetailFact<IReadOnlyList<UnpushedCommit>>.Unavailable(), new DetailFact<IReadOnlyList<string>>.NotApplicable());
        WorktreeDetail filesUnreadable = new(WorktreeRowOf(unpushed: 0, dirty: 0), new WorktreeOrigin.NotCreatedHere(), new DetailFact<MergeState>.NotApplicable(), new DetailFact<IReadOnlyList<UnpushedCommit>>.NotApplicable(), new DetailFact<IReadOnlyList<string>>.Unavailable());

        Wording.Detail(commitsUnreadable, Now, TimeZoneInfo.Utc).Below.Select(line => $"{line.Label} {line.Text}").ShouldBe(["Git unavailable"]);
        Wording.Detail(filesUnreadable, Now, TimeZoneInfo.Utc).Below.Select(line => $"{line.Label} {line.Text}").ShouldBe(["Git unavailable"]);
    }

    [Fact]
    public void NameTheMainCheckoutAndAFolderInsideIt()
    {
        SessionRow main = Row(DisplayState.Idle, process: new JobProcess.Running(4242), folder: Repository);
        SessionRow inside = Row(DisplayState.Idle, process: new JobProcess.Running(4242), folder: Repository.Combine(@"src\Api"));

        Text(Wording.Detail(Detail(main), Now, TimeZoneInfo.Utc)).ShouldContain("Worktree main checkout");
        Text(Wording.Detail(Detail(inside), Now, TimeZoneInfo.Utc)).ShouldContain(@"Worktree src\Api");
    }

    [Fact]
    public void NameAWorktreeNotNamedAfterItsRepository()
    {
        SessionRow spike = Row(DisplayState.Idle, process: new JobProcess.Running(4242), folder: FolderPath.From(@"C:\Users\me\source\worktrees\spike"));

        Text(Wording.Detail(Detail(spike), Now, TimeZoneInfo.Utc)).ShouldContain("Worktree spike");
    }

    [Fact]
    public void GiveTheLastPromptAndAStoppedSessionsMemory()
    {
        SessionDetail detail = new(Row(DisplayState.Stopped, process: new JobProcess.None()), new LastPrompt.Seen(Now.AddMinutes(-4)), new DetailFact<WorktreeCounts>.Unavailable());

        string[] lines = Text(Wording.Detail(detail, Now, TimeZoneInfo.Utc));

        lines.ShouldContain("Prompted 14:03 (4m ago)");
        lines.ShouldContain("Changes unavailable");
        lines.ShouldContain("Memory nothing to measure");
    }

    [Fact]
    public void NameATerminalSessionsOwnTerminal()
    {
        SessionRow row = Row(DisplayState.Idle, process: new JobProcess.None()) with { Session = new Session.Interactive(SessionId.From("82db48ec-63de-49db-9831-b8147075dc3a"), Listed.As("repos-93"), Worktree, Now, DisplayState.Idle, ProcessId: 51432), Location = new SessionLocation.Outside("Northwind.Orders") };

        string[] lines = Text(Wording.Detail(Detail(row), Now, TimeZoneInfo.Utc));

        lines.ShouldContain("Tab its own terminal");
        lines.ShouldContain("Worktree not in a repository");
        lines.ShouldContain("Changes not in a repository");
    }

    [Fact]
    public void SayFolderGoneForASessionWhoseFolderHasGone()
    {
        SessionRow row = Row(DisplayState.Stopped, process: new JobProcess.None()) with { Location = new SessionLocation.FolderGone("Northwind.Orders-fix-123"), Head = new Head.Unknown() };

        string[] lines = Text(Wording.Detail(Detail(row), Now, TimeZoneInfo.Utc));

        lines.ShouldContain("Worktree folder gone");
        lines.ShouldContain("Changes folder gone");
        lines.ShouldNotContain(line => line.Contains("not in a repository"));
    }

    [Fact]
    public void LabelTheMoreLineWhenNoCommitIsListed()
    {
        WorktreeDetail detail = new(
            WorktreeRowOf(unpushed: 7, dirty: 0),
            new WorktreeOrigin.CreatedHere(new CreatedWorktree(Worktree, BranchName.From("fix-123"), Repository, new DateTimeOffset(2026, 10, 23, 9, 14, 0, TimeSpan.Zero))),
            new DetailFact<MergeState>.Known(new MergeState("origin/main", Merged: false)),
            new DetailFact<IReadOnlyList<UnpushedCommit>>.Known([]),
            new DetailFact<IReadOnlyList<string>>.NotApplicable());

        DetailContent content = Wording.Detail(detail, Now, TimeZoneInfo.Utc);

        content.Below.Select(line => $"{line.Label} {line.Text}").ShouldBe(["Unpushed … 7 more"]);
    }

    [Fact]
    public void DescribeAWorktreeWithUnpushedCommits()
    {
        UnpushedCommit[] commits = [.. Enumerable.Range(1, 5).Select(day => new UnpushedCommit($"a1b2c3{day}", Now.AddDays(-day), $"Invoice change {day}"))];
        WorktreeRow row = WorktreeRowOf(unpushed: 12, dirty: 0);
        WorktreeDetail detail = new(
            row,
            new WorktreeOrigin.CreatedHere(new CreatedWorktree(Worktree, BranchName.From("fix-123"), Repository, new DateTimeOffset(2026, 10, 23, 9, 14, 0, TimeSpan.Zero))),
            new DetailFact<MergeState>.Known(new MergeState("origin/main", Merged: false)),
            new DetailFact<IReadOnlyList<UnpushedCommit>>.Known(commits),
            new DetailFact<IReadOnlyList<string>>.NotApplicable());

        DetailContent content = Wording.Detail(detail, Now, TimeZoneInfo.Utc);

        content.Title.ShouldBe("Northwind.Orders-fix-123");
        Rows(content).ShouldBe(
        [
            ["Health ok"],
            ["Branch fix-123, not merged into origin/main", "PR none"],
            [@"Folder C:\Users\me\source\worktrees\Northwind.Orders-fix-123", "Created by Cader, 23 Oct 09:14"],
            ["Changes 0 changed files · 12 unpushed commits"],
        ]);
        content.Facts.SelectMany(line => line).Select(line => line.Span).ShouldBe([3, 2, 1, 2, 1, 3]);
        content.Facts[3][0].Tone.ShouldBe(TextTone.Amber);
        content.Below.Select(line => $"{line.Label} {line.Text}").ShouldBe(
        [
            "Unpushed a1b2c31  1d0h  Invoice change 1",
            " a1b2c32  2d0h  Invoice change 2",
            " a1b2c33  3d0h  Invoice change 3",
            " a1b2c34  4d0h  Invoice change 4",
            " a1b2c35  5d0h  Invoice change 5",
            " … 7 more",
        ]);
    }

    [Fact]
    public void ListChangedFilesWhenNothingIsUnpushed()
    {
        WorktreeDetail detail = new(
            WorktreeRowOf(unpushed: 0, dirty: 2),
            new WorktreeOrigin.NotCreatedHere(),
            new DetailFact<MergeState>.Unavailable(),
            new DetailFact<IReadOnlyList<UnpushedCommit>>.NotApplicable(),
            new DetailFact<IReadOnlyList<string>>.Known(["Invoice.cs", "Totals.cs"]));

        string[] lines = Text(Wording.Detail(detail, Now, TimeZoneInfo.Utc));

        lines.ShouldContain("Created not by Cader");
        lines.ShouldContain("Branch fix-123, merge state unavailable");
        lines[^2..].ShouldBe(["Changed Invoice.cs", " Totals.cs"]);
    }

    [Fact]
    public void GiveABrokenLeftoversReasonAndUnavailableGitLines()
    {
        WorktreeRow row = WorktreeRowOf(unpushed: 0, dirty: 0) with { Health = new WorktreeHealth(WorktreeHealthKind.Broken, new HealthReason.FolderGone()), Head = new Head.Unknown(), FolderExists = false };
        WorktreeDetail detail = new(row, new WorktreeOrigin.NotCreatedHere(), new DetailFact<MergeState>.NotApplicable(), new DetailFact<IReadOnlyList<UnpushedCommit>>.Unavailable(), new DetailFact<IReadOnlyList<string>>.Unavailable());

        DetailContent content = Wording.Detail(detail, Now, TimeZoneInfo.Utc);
        string[] lines = Text(content);

        lines[0].ShouldBe($"Health broken: {Wording.Describe(new HealthReason.FolderGone())}");
        content.Facts[0][0].Tone.ShouldBe(TextTone.Red);
        lines.ShouldContain("Branch none");
        lines[^1].ShouldBe("Git unavailable");
    }

    [Fact]
    public void SayNoBranchAndNoTabForASessionOnNoBranch()
    {
        SessionRow detached = Row(DisplayState.Idle, process: new JobProcess.Running(4242)) with { Head = new Head.Detached() };
        SessionRow unknown = Row(DisplayState.Idle, process: new JobProcess.Running(4242)) with { Head = new Head.Unknown() };

        Rows(Wording.Detail(Detail(detached), Now, TimeZoneInfo.Utc))[3].ShouldBe(["Branch none", "Tab none"]);
        Rows(Wording.Detail(Detail(unknown), Now, TimeZoneInfo.Utc))[3].ShouldBe(["Branch none", "Tab none"]);
    }

    [Fact]
    public void SayNoBranchForAWorktreeOnNoBranch()
    {
        foreach (Head head in new Head[] { new Head.Detached(), new Head.Unknown() })
        {
            WorktreeRow row = WorktreeRowOf(unpushed: 0, dirty: 0) with { Head = head };
            WorktreeDetail detail = new(row, new WorktreeOrigin.NotCreatedHere(), new DetailFact<MergeState>.NotApplicable(), new DetailFact<IReadOnlyList<UnpushedCommit>>.NotApplicable(), new DetailFact<IReadOnlyList<string>>.NotApplicable());

            Rows(Wording.Detail(detail, Now, TimeZoneInfo.Utc))[1].ShouldBe(["Branch none", "PR none"]);
        }
    }

    [Fact]
    public void DescribeAnOriginRowByItsBranchAndFlagWithNoFolderLines()
    {
        PullRequestLookup merged = new PullRequestLookup.Found(new PullRequest(PullRequestHost.GitHub, 298, new Uri("https://github.com/northwind/Northwind.Orders/pull/298"), PullRequestState.Merged, Now, new HeadCommit.NotRecorded(), new RecordedTime.NotRecorded()));
        WorktreeRow row = NoFolderRowOf(WorktreeHealth.OnlyOnOrigin, "c-new-bug") with { Flag = BranchFlagKind.LeftBehind, CommitsAfterMerge = 1, PullRequest = merged };

        DetailContent content = Wording.Detail(NothingRead(row), Now, TimeZoneInfo.Utc);

        content.Title.ShouldBe("c-new-bug");
        Rows(content).ShouldBe(
        [
            [$"Health origin: {Wording.Describe(new HealthReason.OnlyOnOrigin())}"],
            ["Branch c-new-bug · 1 commit after #298 merged", "PR #298 merged (p opens it)"],
            [@"Repository C:\Users\me\source\repos\Northwind.Orders"],
            ["Changes no local branch"],
        ]);
        content.Below.ShouldBeEmpty();
    }

    [Fact]
    public void CountABranchRowsCommitsAtRisk()
    {
        WorktreeRow row = NoFolderRowOf(WorktreeHealth.CheckedOutNowhere, "spike-refunds") with { UnpushedCommits = 2, Flag = BranchFlagKind.NoPullRequest, PullRequest = new PullRequestLookup.Missing(PullRequestGap.NoPullRequest) };

        DetailContent content = Wording.Detail(NothingRead(row), Now, TimeZoneInfo.Utc);

        content.Title.ShouldBe("spike-refunds");
        Rows(content).ShouldBe(
        [
            [$"Health branch: {Wording.Describe(new HealthReason.CheckedOutNowhere())}"],
            ["Branch spike-refunds · no pull request on its host", "PR none"],
            [@"Repository C:\Users\me\source\repos\Northwind.Orders"],
            ["Changes 2 unpushed commits"],
        ]);
        content.Facts[3][0].Tone.ShouldBe(TextTone.Amber);
        content.Below.ShouldBeEmpty();
    }

    [Fact]
    public void ListNothingBeneathABranchRowWhateverWasRead()
    {
        WorktreeRow row = NoFolderRowOf(WorktreeHealth.CheckedOutNowhere, "spike-refunds") with { UnpushedCommits = 1 };
        WorktreeDetail detail = new(row, new WorktreeOrigin.NotCreatedHere(), new DetailFact<MergeState>.NotApplicable(), new DetailFact<IReadOnlyList<UnpushedCommit>>.Known([new UnpushedCommit("abc1234", Now, "Refund spike")]), new DetailFact<IReadOnlyList<string>>.Known(["src\\Refunds.cs"]));

        Wording.Detail(detail, Now, TimeZoneInfo.Utc).Below.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(0, TextTone.Plain, "0 unpushed commits")]
    [InlineData(1, TextTone.Amber, "1 unpushed commit")]
    public void ToneABranchRowsChangesOnlyWhenCommitsAreAtRisk(int unpushed, TextTone tone, string text)
    {
        WorktreeRow row = NoFolderRowOf(WorktreeHealth.CheckedOutNowhere, "spike-refunds") with { UnpushedCommits = unpushed };

        DetailLine changes = Wording.Detail(NothingRead(row), Now, TimeZoneInfo.Utc).Facts[3][0];

        changes.Label.ShouldBe("Changes");
        changes.Text.ShouldBe(text);
        changes.Tone.ShouldBe(tone);
    }

    [Fact]
    public void FollowAWorktreesBranchWithItsFlagsReason()
    {
        WorktreeRow row = WorktreeRowOf(unpushed: 0, dirty: 0) with { Flag = BranchFlagKind.Gone };
        WorktreeDetail detail = new(row, new WorktreeOrigin.NotCreatedHere(), new DetailFact<MergeState>.Known(new MergeState("origin/main", Merged: true)), new DetailFact<IReadOnlyList<UnpushedCommit>>.NotApplicable(), new DetailFact<IReadOnlyList<string>>.NotApplicable());

        Rows(Wording.Detail(detail, Now, TimeZoneInfo.Utc))[1].ShouldBe(["Branch fix-123 · origin no longer has it, as of the last fetch", "PR none"]);
    }

    [Fact]
    public void FitAFlagsReasonInFullBesideAPullRequestAt120Columns()
    {
        PullRequestLookup merged = new PullRequestLookup.Found(new PullRequest(PullRequestHost.GitHub, 298, new Uri("https://github.com/northwind/Northwind.Orders/pull/298"), PullRequestState.Merged, Now, new HeadCommit.NotRecorded(), new RecordedTime.NotRecorded()));
        WorktreeRow row = WorktreeRowOf(unpushed: 0, dirty: 0) with { Head = new Head.OnBranch(BranchName.From("fix-invoice-rounding")), Flag = BranchFlagKind.Gone, PullRequest = merged };
        WorktreeDetail detail = new(row, new WorktreeOrigin.NotCreatedHere(), new DetailFact<MergeState>.Known(new MergeState("origin/main", Merged: true)), new DetailFact<IReadOnlyList<UnpushedCommit>>.NotApplicable(), new DetailFact<IReadOnlyList<string>>.NotApplicable());

        IReadOnlyList<IReadOnlyList<TextPart>> laid = DetailLayout.Rows(Wording.Detail(detail, Now, TimeZoneInfo.Utc), width: 118, height: Wording.WorktreeFactRows);

        string.Concat(laid[1].Select(part => part.Text)).ShouldContain("fix-invoice-rounding · origin no longer has it, as of the last fetch");
    }

    [Fact]
    public void KeepEveryDetailToItsFactRows()
    {
        WorktreeDetail worktree = new(WorktreeRowOf(unpushed: 0, dirty: 0), new WorktreeOrigin.NotCreatedHere(), new DetailFact<MergeState>.NotApplicable(), new DetailFact<IReadOnlyList<UnpushedCommit>>.NotApplicable(), new DetailFact<IReadOnlyList<string>>.NotApplicable());

        Wording.Detail(Detail(Row(DisplayState.Idle, process: new JobProcess.None())), Now, TimeZoneInfo.Utc).Facts.Count.ShouldBe(Wording.SessionFactRows);
        Wording.Detail(worktree, Now, TimeZoneInfo.Utc).Facts.Count.ShouldBe(Wording.WorktreeFactRows);
    }

    [Fact]
    public void ShowASummerStartInUnitedKingdomTime()
    {
        SessionRow row = Row(DisplayState.Working, process: new JobProcess.Running(4242));
        row = row with { Session = row.Session with { StartedAt = new DateTimeOffset(2026, 7, 15, 13, 32, 0, TimeSpan.Zero) } };

        DetailContent content = Wording.Detail(Detail(row), new DateTimeOffset(2026, 7, 15, 13, 37, 0, TimeSpan.Zero), UnitedKingdom);

        Text(content).ShouldContain("Started 14:32 (5m ago)");
    }

    [Fact]
    public void ShowATimeFromBeforeTheClocksWentBackInItsOwnOffset()
    {
        WorktreeDetail detail = new(
            WorktreeRowOf(unpushed: 0, dirty: 0),
            new WorktreeOrigin.CreatedHere(new CreatedWorktree(Worktree, BranchName.From("fix-123"), Repository, new DateTimeOffset(2026, 10, 23, 8, 14, 0, TimeSpan.Zero))),
            new DetailFact<MergeState>.NotApplicable(),
            new DetailFact<IReadOnlyList<UnpushedCommit>>.NotApplicable(),
            new DetailFact<IReadOnlyList<string>>.NotApplicable());

        DetailContent content = Wording.Detail(detail, new DateTimeOffset(2026, 11, 1, 12, 0, 0, TimeSpan.Zero), UnitedKingdom);

        Text(content).ShouldContain("Created by Cader, 23 Oct 09:14");
    }

    [Fact]
    public void CountTodayByTheLocalDate()
    {
        SessionRow row = Row(DisplayState.Working, process: new JobProcess.Running(4242));
        row = row with { Session = row.Session with { StartedAt = new DateTimeOffset(2026, 11, 1, 21, 30, 0, TimeSpan.Zero) } };

        DetailContent content = Wording.Detail(Detail(row), new DateTimeOffset(2026, 11, 2, 0, 30, 0, TimeSpan.Zero), Nairobi);

        Text(content).ShouldContain("Started 00:30 (3h00m ago)");
    }

    private static SessionDetail Detail(SessionRow row) => new(row, new LastPrompt.NotSeen(), new DetailFact<WorktreeCounts>.NotApplicable());

    private static string[] Text(DetailContent content) => [.. content.Facts.SelectMany(line => line).Concat(content.Below).Select(line => $"{line.Label} {line.Text}")];

    private static readonly KnownAccount Work = new(OrganisationId.From("6f1c2a8e-4b7d-4c1e-9a3f-2d5e8b0c7a91"), "me@northwind.example", "Northwind Traders", AccountLabel.From("work"), Renamed: true);

    [Fact]
    public void ShowTheDescriptionAcrossThePaneAsTheLastFact()
    {
        SessionRow row = Row(DisplayState.Idle, process: new JobProcess.None());

        DetailLine none = Wording.Detail(Detail(row), Now, TimeZoneInfo.Utc).Facts[6].Single();
        DetailLine given = Wording.Detail(Detail(row with { Description = new OptionalDescription.Given(SessionDescription.From("Chase the stock import")) }), Now, TimeZoneInfo.Utc).Facts[6].Single();

        (none.Label, none.Text, none.Span).ShouldBe(("Description", "none (i adds one)", 3));
        given.Text.ShouldBe("Chase the stock import");
    }

    [Fact]
    public void SayTheAccountIsLoggedInNow()
    {
        SessionRow row = Row(DisplayState.Idle, process: new JobProcess.None()) with { Account = new RowAccount.Known(Work, LoggedInNow: true) };

        DetailLine account = Wording.Detail(Detail(row), Now, TimeZoneInfo.Utc).Facts[5].Single();

        (account.Label, account.Text, account.Tone).ShouldBe(("Account", "work · me@northwind.example · Northwind Traders · logged in now", TextTone.Plain));
    }

    [Fact]
    public void SayWhichAccountToLogInAsForAnother()
    {
        KnownAccount personal = Work with { Email = "me@home.example", OrganisationName = string.Empty, Label = AccountLabel.From("personal") };
        SessionRow row = Row(DisplayState.Idle, process: new JobProcess.None()) with { Account = new RowAccount.Known(personal, LoggedInNow: false) };

        DetailLine account = Wording.Detail(Detail(row), Now, TimeZoneInfo.Utc).Facts[5].Single();

        (account.Label, account.Text, account.Tone).ShouldBe(("Account", "personal · me@home.example · log in as me@home.example to resume it", TextTone.Amber));
    }

    [Fact]
    public void SayAnOwnerHasNotBeenSeenLoggedIn()
    {
        SessionRow row = Row(DisplayState.Idle, process: new JobProcess.None()) with { Account = new RowAccount.Unseen() };

        DetailLine account = Wording.Detail(Detail(row), Now, TimeZoneInfo.Utc).Facts[5].Single();

        (account.Label, account.Text).ShouldBe(("Account", "not yet seen logged in; log in as its account once and Cader names it"));
    }

    [Fact]
    public void SayClaudeCodeRecordedNoOwner()
    {
        Wording.Detail(Detail(Row(DisplayState.Idle, process: new JobProcess.None())), Now, TimeZoneInfo.Utc).Facts[5].Single().Text.ShouldBe("not recorded by Claude Code for this session");
    }

    private static string[][] Rows(DetailContent content) => [.. content.Facts.Select(row => row.Select(line => $"{line.Label} {line.Text}").ToArray())];

    private static SessionRow Row(DisplayState state, JobProcess process, FolderPath? folder = null)
    {
        Session.Background session = new(SessionId.From("81cdb0f9-0000-4000-8000-000000000001"), JobId.From("81cdb0f9"), Listed.As("fix-123"), folder ?? Worktree, Now.AddMinutes(-5), state, process);

        return new SessionRow(session, new SessionLocation.InRepository("Northwind.Orders", Repository), new Head.OnBranch(BranchName.From("fix-123")), new LiveTab.None(), HasTranscript: true);
    }

    private static WorktreeDetail NothingRead(WorktreeRow row) =>
        new(row, new WorktreeOrigin.NotCreatedHere(), new DetailFact<MergeState>.NotApplicable(), new DetailFact<IReadOnlyList<UnpushedCommit>>.NotApplicable(), new DetailFact<IReadOnlyList<string>>.NotApplicable());

    private static WorktreeRow NoFolderRowOf(WorktreeHealth health, string branch) =>
        new(Repository, Repository, new Head.OnBranch(BranchName.From(branch)), health, 0, 0, new LastCommit.Made(Now), new WorktreeSession.None(), LeftoverFileCount: 0, OwnerExists: true, FolderExists: true);

    private static WorktreeRow WorktreeRowOf(int unpushed, int dirty) =>
        new WorktreeRow(Repository, Worktree, new Head.OnBranch(BranchName.From("fix-123")), new WorktreeHealth(WorktreeHealthKind.Ok, new HealthReason.None()), dirty, unpushed, new LastCommit.Made(Now), new WorktreeSession.None(), LeftoverFileCount: 0, OwnerExists: true, FolderExists: true) with { PullRequest = new PullRequestLookup.Missing(PullRequestGap.NoPullRequest) };
}