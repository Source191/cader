using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using static Source191.Cader.Core.Tests.Application.Actions.WorktreeTestData;

namespace Source191.Cader.Core.Tests.Application.Views;

public sealed class TidyUpViewShould
{
    private static readonly TidyLine.Item Ready = Item("Northwind.Orders-fix-123", new TidyVerdict.Ready());
    private static readonly TidyLine.Item Minor = Item("Northwind.Orders-fix-124", new TidyVerdict.Minor([new MinorLoss.FinishedRecently()]));
    private static readonly TidyLine.Item Blocked = Item("Northwind.Orders-fix-125", new TidyVerdict.Blocked(new TidyBlock.Locked()));
    private static readonly TidyLine.Item Branch = Item("spike", new TidyVerdict.Ready(), TidyGroup.Branches);

    // Index: 0 heading, 1 Ready, 2 Minor, 3 Blocked, 4 heading, 5 Branch.
    private static readonly IReadOnlyList<TidyLine> Lines = [new TidyLine.Heading(TidyGroup.Worktrees), Ready, Minor, Blocked, new TidyLine.Heading(TidyGroup.Branches), Branch];

    [Fact]
    public void OpenOnTheFirstItemWithOnlyTheReadyLinesTicked()
    {
        TidyUpState state = TidyUpState.Open(Lines);

        state.Selected.ShouldBe(1);
        state.Ticked.OrderBy(key => key, StringComparer.Ordinal).ShouldBe([Ready.Key, Branch.Key]);
    }

    [Theory]
    [InlineData(1, 2)]
    [InlineData(3, 5)]
    [InlineData(5, 5)]
    public void StepDownOverHeadingsAndStopAtTheLastItem(int from, int to)
    {
        TidyUpView.Reduce(At(from), new TidyUpInput.Down()).State.Selected.ShouldBe(to);
    }

    [Theory]
    [InlineData(2, 1)]
    [InlineData(5, 3)]
    [InlineData(1, 1)]
    public void StepUpOverHeadingsAndStopAtTheFirstItem(int from, int to)
    {
        TidyUpView.Reduce(At(from), new TidyUpInput.Up()).State.Selected.ShouldBe(to);
    }

    [Theory]
    [InlineData(1, 3, 5)]
    [InlineData(1, 2, 3)]
    [InlineData(1, 99, 5)]
    [InlineData(2, 2, 5)]
    public void PageDownByTheRowsGivenLandingOnAnItem(int from, int rows, int to)
    {
        TidyUpView.Reduce(At(from), new TidyUpInput.PageDown(rows)).State.Selected.ShouldBe(to);
    }

    [Theory]
    [InlineData(5, 3, 2)]
    [InlineData(5, 4, 1)]
    [InlineData(5, 99, 1)]
    [InlineData(3, 1, 2)]
    [InlineData(5, 1, 3)]
    public void PageUpByTheRowsGivenLandingOnAnItem(int from, int rows, int to)
    {
        TidyUpView.Reduce(At(from), new TidyUpInput.PageUp(rows)).State.Selected.ShouldBe(to);
    }

    [Theory]
    [InlineData(5, 5)]
    [InlineData(4, 1)]
    [InlineData(0, 1)]
    [InlineData(-1, 1)]
    [InlineData(6, 1)]
    public void SelectAClickedItemButNeverAHeadingOrNothing(int clicked, int selected)
    {
        TidyUpView.Reduce(At(1), new TidyUpInput.Selected(clicked)).State.Selected.ShouldBe(selected);
    }

    [Fact]
    public void UntickAndTickAgainAReadyLine()
    {
        TidyUpState unticked = TidyUpView.Reduce(At(1), new TidyUpInput.Toggle()).State;
        TidyUpState ticked = TidyUpView.Reduce(unticked, new TidyUpInput.Toggle()).State;

        unticked.Ticked.ShouldNotContain(Ready.Key);
        ticked.Ticked.ShouldContain(Ready.Key);
    }

    [Fact]
    public void TickAMinorLineOnlyWhenAsked()
    {
        TidyUpState state = TidyUpView.Reduce(At(2), new TidyUpInput.Toggle()).State;

        state.Ticked.ShouldContain(Minor.Key);
    }

    [Fact]
    public void NeverTickABlockedLine()
    {
        TidyUpUpdate update = TidyUpView.Reduce(At(3), new TidyUpInput.Toggle());

        update.State.Ticked.ShouldNotContain(Blocked.Key);
        update.Effect.ShouldBe(new TidyUpEffect.None());
    }

    [Fact]
    public void RemoveTheTickedItemsInTheOrderShown()
    {
        TidyUpState minorTicked = TidyUpView.Reduce(At(2), new TidyUpInput.Toggle()).State;

        TidyUpEffect effect = TidyUpView.Reduce(minorTicked, new TidyUpInput.Confirm()).Effect;

        effect.ShouldBeOfType<TidyUpEffect.Remove>().Lines.ShouldBe([Ready, Minor, Branch]);
    }

    [Fact]
    public void SayNothingWasTickedWhenEveryTickIsTakenOff()
    {
        TidyUpState readyOff = TidyUpView.Reduce(At(1), new TidyUpInput.Toggle()).State;
        TidyUpState bothOff = TidyUpView.Reduce(readyOff with { Selected = 5 }, new TidyUpInput.Toggle()).State;

        TidyUpView.Reduce(bothOff, new TidyUpInput.Confirm()).Effect.ShouldBe(new TidyUpEffect.NothingTicked());
    }

    [Fact]
    public void CloseWithoutRemovingAnythingOnCancel()
    {
        TidyUpView.Reduce(At(1), new TidyUpInput.Cancel()).Effect.ShouldBe(new TidyUpEffect.Close());
    }

    private static TidyUpState At(int selected) => TidyUpState.Open(Lines) with { Selected = selected };

    private static TidyLine.Item Item(string name, TidyVerdict verdict, TidyGroup group = TidyGroup.Worktrees) =>
        new(name, group, name, verdict, new TidyTarget.Leftover(Row(WorktreeHealthKind.Empty)));
}
