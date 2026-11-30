using Source191.Cader.Domain;

namespace Source191.Cader.Core.Tests.Domain;

public sealed class RefreshTimesShould
{
    [Fact]
    public void HoldEveryTime()
    {
        RefreshTimes.Sessions.Seconds.ShouldBe(30);
        RefreshTimes.Worktrees.Seconds.ShouldBe(15);
        RefreshTimes.ChangeGathering.ShouldBe(TimeSpan.FromMilliseconds(500));
        RefreshTimes.ChangeSpacing.ShouldBe(TimeSpan.FromSeconds(1));
        RefreshTimes.DetailRest.ShouldBe(TimeSpan.FromMilliseconds(150));
        RefreshTimes.SessionFolder.ShouldBe(TimeSpan.FromSeconds(30));
        RefreshTimes.WorktreeLayout.ShouldBe(TimeSpan.FromMinutes(5));
        RefreshTimes.PullRequests.ShouldBe(TimeSpan.FromMinutes(1));
        RefreshTimes.PullRequestsUnavailable.ShouldBe(TimeSpan.FromMinutes(3));
        RefreshTimes.PullRequestBranch.ShouldBe(TimeSpan.FromMinutes(15));
        RefreshTimes.Login.ShouldBe(TimeSpan.FromMinutes(15));
        RefreshTimes.LoginWhileUnseen.ShouldBe(TimeSpan.FromMinutes(1));
        RefreshTimes.GitEmail.ShouldBe(TimeSpan.FromMinutes(10));
        RefreshTimes.OriginPrune.ShouldBe(TimeSpan.FromHours(1));
        RefreshTimes.FetchedBase.ShouldBe(TimeSpan.FromMinutes(1));
        RefreshTimes.UpdateCheck.ShouldBe(TimeSpan.FromDays(1));
    }
}