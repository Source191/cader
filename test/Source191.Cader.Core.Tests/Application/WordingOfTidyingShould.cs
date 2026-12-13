using Source191.Cader.Application;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.TestDoubles;
using static Source191.Cader.Core.Tests.Application.Actions.WorktreeTestData;

namespace Source191.Cader.Core.Tests.Application;

public sealed class WordingOfTidyingShould
{
    public static TheoryData<TidyGroup, string> Headings => new()
    {
        { TidyGroup.Worktrees, "WORKTREES" },
        { TidyGroup.Branches, "BRANCHES" },
        { TidyGroup.LeftoverFolders, "LEFTOVER FOLDERS" },
        { TidyGroup.Sessions, "SESSIONS WHOSE FOLDER HAS GONE" },
    };

    public static TheoryData<TidyBlock, string> Blocks => new()
    {
        { new TidyBlock.RunningSession(Listed.As("fix-123")), "kept: session fix-123 is running there" },
        { new TidyBlock.Locked(), "kept: the worktree is locked" },
        { new TidyBlock.LeftoverFiles(3, AtLeast: false), "needs D: 3 files git no longer tracks" },
        { new TidyBlock.LeftoverFiles(1000, AtLeast: true), "needs D: at least 1000 files git no longer tracks" },
        { new TidyBlock.Changes(1), "needs D: 1 changed or untracked file" },
        { new TidyBlock.Changes(4), "needs D: 4 changed or untracked files" },
        { new TidyBlock.CommitsAtRisk(1), "needs D: 1 commit on no remote branch" },
        { new TidyBlock.CommitsAtRisk(2), "needs D: 2 commits on no remote branch" },
        { new TidyBlock.IgnoredFilesNotRead(), "needs D: git could not list its ignored files" },
    };

    [Theory]
    [MemberData(nameof(Headings))]
    public void HeadEachGroupInCapitals(TidyGroup group, string expected)
    {
        Wording.TidyUpLineText(new TidyLine.Heading(group), ticked: false).ShouldBe(expected);
    }

    [Fact]
    public void MarkALineThatLosesNothingTickedOrNot()
    {
        TidyLine.Item ready = Item(new TidyVerdict.Ready());

        Wording.TidyUpLineText(ready, ticked: true).ShouldBe("  [x] Northwind.Orders-fix-123");
        Wording.TidyUpLineText(ready, ticked: false).ShouldBe("  [ ] Northwind.Orders-fix-123");
    }

    [Fact]
    public void NameEveryMinorLossTogether()
    {
        TidyLine.Item minor = Item(new TidyVerdict.Minor([new MinorLoss.StoppedSessions(new SessionNames([Listed.As("fix-123"), Listed.As("fix-123-review")])), new MinorLoss.IgnoredFiles(1), new MinorLoss.FinishedRecently()]));

        Wording.TidyUpLineText(minor, ticked: false).ShouldBe("  [ ] Northwind.Orders-fix-123 · deletes stopped sessions fix-123, fix-123-review; loses 1 ignored file; finished within the last day");
    }

    [Fact]
    public void CountIgnoredFilesInThePlural()
    {
        Wording.TidyUpLineText(Item(new TidyVerdict.Minor([new MinorLoss.IgnoredFiles(3)])), ticked: false).ShouldBe("  [ ] Northwind.Orders-fix-123 · loses 3 ignored files");
    }

    [Theory]
    [MemberData(nameof(Blocks))]
    public void SayWhyABlockedLineHasNoBox(TidyBlock block, string reason)
    {
        Wording.TidyUpLineText(Item(new TidyVerdict.Blocked(block)), ticked: false).ShouldBe($"      Northwind.Orders-fix-123 · {reason}");
    }

    [Fact]
    public void NameABranchsRepositoryAndASessionsGoneFolder()
    {
        WorktreeRow branchRow = Row(WorktreeHealthKind.Branch, Repository);
        Session.Background session = new(SessionId.From("sess-1"), JobId.From("81cdb0f9"), Listed.As("old-spike"), FolderPath.From(@"C:\Users\me\source\repos\Northwind.Orders-old-spike"), Fixtures.Noon, DisplayState.Stopped, new JobProcess.None());

        Wording.TidyUpLineText(new TidyLine.Item("branch", TidyGroup.Branches, "fix-123", new TidyVerdict.Ready(), new TidyTarget.Branch(branchRow)), ticked: true).ShouldBe("  [x] fix-123 in Northwind.Orders");
        Wording.TidyUpLineText(new TidyLine.Item("session", TidyGroup.Sessions, "old-spike", new TidyVerdict.Ready(), new TidyTarget.StaleSession(session)), ticked: true).ShouldBe("  [x] old-spike in Northwind.Orders-old-spike");
    }

    [Fact]
    public void SayWhatTheKeysDoUnderTheList()
    {
        Wording.TidyUpTitle.ShouldBe("Tidy up");
        Wording.TidyUpRemoveButton.ShouldBe("_Remove ticked");
        Wording.TidyUpHint.ShouldBe("Space ticks or unticks · Enter removes what is ticked · Esc closes. A line with no box needs D on the Worktrees tab, or cannot go.");
    }

    [Fact]
    public void SayWhyTheDialogDidNotOpenOrRemovedNothing()
    {
        Wording.Describe(new StatusMessage.NotScannedYet()).ShouldBe("The worktrees are still being scanned; press T again once they are listed.");
        Wording.Describe(new StatusMessage.NothingToTidy()).ShouldBe("Nothing looks finished, so there is nothing to tidy up.");
        Wording.Describe(new StatusMessage.NothingTicked()).ShouldBe("Nothing was ticked, so nothing was removed.");
    }

    [Fact]
    public void SayWhatIsRunning()
    {
        Wording.Working(new OpenTidyUp()).ShouldBe("Looking for what is finished...");
        Wording.Working(new TidyUp([Item(new TidyVerdict.Ready()), Item(new TidyVerdict.Ready())])).ShouldBe("Tidying up 2...");
    }

    private static TidyLine.Item Item(TidyVerdict verdict) =>
        new(Worktree, TidyGroup.Worktrees, "Northwind.Orders-fix-123", verdict, new TidyTarget.Worktree(Row(WorktreeHealthKind.Ok), []));
}
