using Source191.Cader.Domain;

namespace Source191.Cader.Core.Tests.Domain;

public sealed class TidyVerdictsShould
{
    private static readonly DateTimeOffset Now = new(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);

    private static readonly TidyFacts NothingAtRisk = new(
        ChangedFiles: 0,
        CommitsAtRisk: 0,
        LeftoverFiles: 0,
        Locked: false,
        Running: new WorktreeSession.None(),
        StoppedSessions: SessionNames.None,
        IgnoredFiles: IgnoredFileCount.None,
        LastCommit: new RecordedTime.At(Now.AddDays(-3)),
        Merged: new RecordedTime.NotRecorded());

    [Fact]
    public void BeReadyWhenNothingCanBeLost()
    {
        TidyVerdict verdict = TidyVerdicts.Of(NothingAtRisk, Now);

        verdict.ShouldBe(new TidyVerdict.Ready());
    }

    [Fact]
    public void BlockChangedFilesUntilForced()
    {
        TidyVerdict verdict = TidyVerdicts.Of(NothingAtRisk with { ChangedFiles = 3 }, Now);

        verdict.ShouldBe(new TidyVerdict.Blocked(new TidyBlock.Changes(3)));
        TidyVerdicts.NeedsForce(((TidyVerdict.Blocked)verdict).Block).ShouldBeTrue();
    }

    [Fact]
    public void BlockCommitsAtRiskUntilForced()
    {
        TidyVerdict verdict = TidyVerdicts.Of(NothingAtRisk with { CommitsAtRisk = 2 }, Now);

        verdict.ShouldBe(new TidyVerdict.Blocked(new TidyBlock.CommitsAtRisk(2)));
        TidyVerdicts.NeedsForce(((TidyVerdict.Blocked)verdict).Block).ShouldBeTrue();
    }

    [Theory]
    [InlineData(12, false)]
    [InlineData(WorktreeRemovalFacts.LeftoverFileLimit, true)]
    public void BlockALeftoverHoldingFilesUntilForced(int files, bool atLeast)
    {
        TidyVerdict verdict = TidyVerdicts.Of(NothingAtRisk with { LeftoverFiles = files }, Now);

        verdict.ShouldBe(new TidyVerdict.Blocked(new TidyBlock.LeftoverFiles(files, atLeast)));
        TidyVerdicts.NeedsForce(((TidyVerdict.Blocked)verdict).Block).ShouldBeTrue();
    }

    [Fact]
    public void BlockAWorktreeWhoseIgnoredFilesCouldNotBeListedUntilForced()
    {
        TidyVerdict verdict = TidyVerdicts.Of(NothingAtRisk with { IgnoredFiles = new IgnoredFileCount.NotRead() }, Now);

        verdict.ShouldBe(new TidyVerdict.Blocked(new TidyBlock.IgnoredFilesNotRead()));
        TidyVerdicts.NeedsForce(((TidyVerdict.Blocked)verdict).Block).ShouldBeTrue();
    }

    [Fact]
    public void BlockALockedWorktreeForGood()
    {
        TidyVerdict verdict = TidyVerdicts.Of(NothingAtRisk with { Locked = true }, Now);

        verdict.ShouldBe(new TidyVerdict.Blocked(new TidyBlock.Locked()));
        TidyVerdicts.NeedsForce(((TidyVerdict.Blocked)verdict).Block).ShouldBeFalse();
    }

    [Fact]
    public void BlockARunningSessionForGoodBeforeNamingWorkAtRisk()
    {
        ListedName running = new ListedName.Named(SessionName.From("fix-123"));

        TidyVerdict verdict = TidyVerdicts.Of(NothingAtRisk with { Running = new WorktreeSession.Running(SessionId.From("sess-1"), running), ChangedFiles = 3 }, Now);

        verdict.ShouldBe(new TidyVerdict.Blocked(new TidyBlock.RunningSession(running)));
        TidyVerdicts.NeedsForce(((TidyVerdict.Blocked)verdict).Block).ShouldBeFalse();
    }

    [Fact]
    public void NameEveryMinorLossTogether()
    {
        ListedName stopped = new ListedName.Named(SessionName.From("fix-123"));

        TidyVerdict verdict = TidyVerdicts.Of(NothingAtRisk with { StoppedSessions = new SessionNames([stopped]), IgnoredFiles = new IgnoredFileCount.Counted(1), LastCommit = new RecordedTime.At(Now.AddHours(-3)) }, Now);

        verdict.ShouldBeOfType<TidyVerdict.Minor>().Losses.ShouldBe([new MinorLoss.StoppedSessions(new SessionNames([stopped])), new MinorLoss.IgnoredFiles(1), new MinorLoss.FinishedRecently()]);
    }

    [Theory]
    [InlineData(-23, true)]
    [InlineData(-25, false)]
    public void CountAMergeWithinADayAsRecent(int mergedHoursAgo, bool recent)
    {
        TidyFacts facts = NothingAtRisk with { Merged = new RecordedTime.At(Now.AddHours(mergedHoursAgo)), LastCommit = new RecordedTime.At(Now.AddDays(-3)) };

        TidyVerdict verdict = TidyVerdicts.Of(facts, Now);

        (verdict is TidyVerdict.Minor).ShouldBe(recent);
    }

    [Fact]
    public void TakeTheLaterOfTheMergeAndTheLastCommit()
    {
        TidyFacts facts = NothingAtRisk with { Merged = new RecordedTime.At(Now.AddDays(-3)), LastCommit = new RecordedTime.At(Now.AddHours(-2)) };

        TidyVerdict verdict = TidyVerdicts.Of(facts, Now);

        verdict.ShouldBeOfType<TidyVerdict.Minor>().Losses.ShouldHaveSingleItem().ShouldBe(new MinorLoss.FinishedRecently());
    }

    [Fact]
    public void CountNoKnownChangeAsNotRecent()
    {
        TidyVerdict verdict = TidyVerdicts.Of(NothingAtRisk with { LastCommit = new RecordedTime.NotRecorded() }, Now);

        verdict.ShouldBe(new TidyVerdict.Ready());
    }
}
