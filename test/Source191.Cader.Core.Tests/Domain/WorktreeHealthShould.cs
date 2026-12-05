using Source191.Cader.Domain;

namespace Source191.Cader.Core.Tests.Domain;

public sealed class WorktreeHealthShould
{
    private static readonly WorktreeObservation.Registered ListedByGit = new(
        FolderExists: true,
        Lock: new WorktreeLock.Unlocked(),
        Prunable: false);

    private static readonly WorktreeObservation.Unregistered NotListed = new(
        GitFile: new GitPointer.NoGitFile(),
        Folder: UnregisteredFolder.Other);

    [Fact]
    public void BeOkForARegisteredWorktreeWhoseFolderExistsWithNothingToExplain()
    {
        WorktreeHealth health = WorktreeHealth.From(ListedByGit);

        health.Kind.ShouldBe(WorktreeHealthKind.Ok);
        health.Reason.ShouldBe(new HealthReason.None());
    }

    [Fact]
    public void BeLockedWithTheReasonGitGives()
    {
        WorktreeHealth health = WorktreeHealth.From(ListedByGit with { Lock = new WorktreeLock.Locked("maintenance") });

        health.Kind.ShouldBe(WorktreeHealthKind.Locked);
        health.Reason.ShouldBe(new HealthReason.Locked("maintenance"));
    }

    [Fact]
    public void BeLockedEvenWhenGitGivesNoReason()
    {
        WorktreeHealth health = WorktreeHealth.From(ListedByGit with { Lock = new WorktreeLock.Locked(string.Empty) });

        health.Kind.ShouldBe(WorktreeHealthKind.Locked);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(false, true)]
    public void StayLockedWhenALockedWorktreesFolderOrGitFileIsGone(bool folderExists, bool prunable)
    {
        WorktreeHealth health = WorktreeHealth.From(new WorktreeObservation.Registered(folderExists, new WorktreeLock.Locked("on the travel drive"), prunable));

        health.ShouldBe(new WorktreeHealth(WorktreeHealthKind.Locked, new HealthReason.Locked("on the travel drive")));
    }

    [Fact]
    public void BeBrokenWhenARegisteredWorktreeFolderIsGone()
    {
        WorktreeHealth health = WorktreeHealth.From(ListedByGit with { FolderExists = false });

        health.Kind.ShouldBe(WorktreeHealthKind.Broken);
        health.Reason.ShouldBe(new HealthReason.FolderGone());
    }

    [Fact]
    public void BeBrokenWithItsGitFileGoneWhenAPrunableFolderExists()
    {
        WorktreeHealth health = WorktreeHealth.From(ListedByGit with { Prunable = true });

        health.Kind.ShouldBe(WorktreeHealthKind.Broken);
        health.Reason.ShouldBe(new HealthReason.GitFileGone());
    }

    [Fact]
    public void BeBrokenWithTheFolderGoneWhenAPrunableFolderIsGone()
    {
        WorktreeHealth health = WorktreeHealth.From(ListedByGit with { Prunable = true, FolderExists = false });

        health.Reason.ShouldBe(new HealthReason.FolderGone());
    }

    [Fact]
    public void BeBrokenWhenAFolderPointsAtARegistrationThatNoLongerExists()
    {
        WorktreeHealth health = WorktreeHealth.From(NotListed with { GitFile = new GitPointer.TargetGone() });

        health.Kind.ShouldBe(WorktreeHealthKind.Broken);
        health.Reason.ShouldBe(new HealthReason.RegistrationGone());
    }

    [Fact]
    public void BeOrphanForAFolderUnderClaudeWorktreesThatGitNoLongerLists()
    {
        WorktreeHealth health = WorktreeHealth.From(NotListed with { Folder = UnregisteredFolder.UnderClaudeWorktrees });

        health.Kind.ShouldBe(WorktreeHealthKind.Orphan);
        health.Reason.ShouldBe(new HealthReason.UnderClaudeWorktrees());
    }

    [Fact]
    public void BeEmptyForALeftoverFolderWithNothingInIt()
    {
        WorktreeHealth health = WorktreeHealth.From(NotListed with { Folder = UnregisteredFolder.EmptyLeftover });

        health.Kind.ShouldBe(WorktreeHealthKind.Empty);
        health.Reason.ShouldBe(new HealthReason.EmptyLeftover());
    }

    [Fact]
    public void BeElsewhereForAWorktreeOfARepositoryOutsideTheRoots()
    {
        FolderPath ledger = FolderPath.From(@"D:\other\Northwind.Ledger");

        WorktreeHealth health = WorktreeHealth.From(NotListed with { GitFile = new GitPointer.RegisteredElsewhere(ledger) });

        health.Kind.ShouldBe(WorktreeHealthKind.Elsewhere);
        health.Reason.ShouldBe(new HealthReason.RepositoryOutsideRoots(ledger));
    }

    [Fact]
    public void KeepAnOrphanWhosePointerTargetExistsAnOrphan()
    {
        WorktreeHealth health = WorktreeHealth.From(NotListed with { GitFile = new GitPointer.TargetExists(), Folder = UnregisteredFolder.UnderClaudeWorktrees });

        health.Kind.ShouldBe(WorktreeHealthKind.Orphan);
        health.Reason.ShouldBe(new HealthReason.UnderClaudeWorktrees());
    }

    [Fact]
    public void BeOrphanForAnyOtherFolderGitDoesNotRegister()
    {
        WorktreeHealth health = WorktreeHealth.From(NotListed);

        health.Kind.ShouldBe(WorktreeHealthKind.Orphan);
        health.Reason.ShouldBe(new HealthReason.NotRegistered());
    }

    [Fact]
    public void BeBranchForABranchCheckedOutInNoWorktree()
    {
        WorktreeHealth.CheckedOutNowhere.ShouldBe(new WorktreeHealth(WorktreeHealthKind.Branch, new HealthReason.CheckedOutNowhere()));
    }

    [Fact]
    public void BeOriginForABranchOnlyOnOrigin()
    {
        WorktreeHealth.OnlyOnOrigin.ShouldBe(new WorktreeHealth(WorktreeHealthKind.Origin, new HealthReason.OnlyOnOrigin()));
    }
}