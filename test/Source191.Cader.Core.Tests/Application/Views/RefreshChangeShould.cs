using Source191.Cader.Application;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application.Views;

public sealed class RefreshChangeShould
{
    [Fact]
    public void BeNoneWhenBothIntervalsAreTheSame() => RefreshChange.Between(With(30, 15), With(30, 15)).ShouldBeEmpty();

    [Fact]
    public void BeNoneWhenBothIntervalsStayOff() => RefreshChange.Between(With(0, 0), With(0, 0)).ShouldBeEmpty();

    [Fact]
    public void TellEachWayApart()
    {
        RefreshChange.Between(With(30, 15), With(5, 15)).ShouldBe([new RefreshChange.Faster(RefreshedTab.Sessions, Seconds(30), Seconds(5))]);
        RefreshChange.Between(With(30, 15), With(31, 15)).ShouldBe([new RefreshChange.Slower(RefreshedTab.Sessions, Seconds(30), Seconds(31))]);
        RefreshChange.Between(With(30, 15), With(30, 0)).ShouldBe([new RefreshChange.TurnedOff(RefreshedTab.Worktrees, Seconds(15), Seconds(0))]);
        RefreshChange.Between(With(0, 15), With(60, 15)).ShouldBe([new RefreshChange.TurnedOn(RefreshedTab.Sessions, Seconds(0), Seconds(60))]);
    }

    [Fact]
    public void NameBothWhenBothChange()
    {
        RefreshChange.Between(With(5, 0), With(30, 15)).ShouldBe(
        [
            new RefreshChange.Slower(RefreshedTab.Sessions, Seconds(5), Seconds(30)),
            new RefreshChange.TurnedOn(RefreshedTab.Worktrees, Seconds(0), Seconds(15)),
        ]);
    }

    private static RefreshInterval Seconds(int seconds) => RefreshInterval.From(seconds);

    private static Settings With(int sessions, int worktrees) => SettingsFile.From(new UserConfig(SessionsRefreshSeconds: sessions, WorktreesRefreshSeconds: worktrees), TestSettings.Home);
}