using Source191.Cader.Application;
using Source191.Cader.Application.Views;

namespace Source191.Cader.Core.Tests.Application.Views;

/// <summary>How a status line message is set out in rows under the settings row: broken at spaces, at most three rows.</summary>
public sealed class StatusLayoutShould
{
    [Fact]
    public void TakeNoRowsForNoWords()
    {
        StatusLayout.Lines(string.Empty, 20).ShouldBeEmpty();
    }

    [Fact]
    public void TakeOneRowForWordsThatFit()
    {
        StatusLayout.Lines("Settings saved.", 20).ShouldBe(["Settings saved."]);
        StatusLayout.Lines("abc def", 7).ShouldBe(["abc def"]);
    }

    [Fact]
    public void BreakAtALineBreakInTheWords()
    {
        StatusLayout.Lines("Could not start:\nfatal: not a git repository", 40).ShouldBe(["Could not start:", "fatal: not a git repository"]);
    }

    [Fact]
    public void BreakLongerWordsAtSpaces()
    {
        StatusLayout.Lines("one two three four", 9).ShouldBe(["one two", "three", "four"]);
    }

    [Fact]
    public void BreakAWordWiderThanARowAtItsEnd()
    {
        StatusLayout.Lines(@"Copied C:\Users\me\source", 10).ShouldBe(["Copied", @"C:\Users\m", @"e\source"]);
    }

    [Fact]
    public void EndTheThirdRowWithAnEllipsisWhenMoreWasLeft()
    {
        StatusLayout.Lines("aa bb cc dd", 3).ShouldBe(["aa", "bb", "cc…"]);
        StatusLayout.Lines("aa bb cc dd", 2).ShouldBe(["aa", "bb", "c…"]);
    }

    [Fact]
    public void KeepThreeRowsWhenNothingWasLeft()
    {
        StatusLayout.Lines("aa bb cc", 2).ShouldBe(["aa", "bb", "cc"]);
    }

    [Fact]
    public void ClearASuccessAfterTenSeconds()
    {
        StatusLayout.ClearsBySelf(StatusTone.Success).ShouldBeTrue();
        StatusLayout.SuccessShownFor.ShouldBe(TimeSpan.FromSeconds(10));
    }

    [Theory]
    [InlineData(StatusTone.Notice)]
    [InlineData(StatusTone.Failure)]
    [InlineData(StatusTone.Working)]
    [InlineData(StatusTone.Hint)]
    public void KeepEveryOtherToneUntilItIsCleared(StatusTone tone)
    {
        StatusLayout.ClearsBySelf(tone).ShouldBeFalse();
    }

    [Fact]
    public void OfferTheCloseMarkForAMessage()
    {
        StatusLayout.Closes(new StatusMessage.NoSessionSelected(), running: false).ShouldBeTrue();
        StatusLayout.Closes(new StatusMessage.Failed("no claude"), running: false).ShouldBeTrue();
    }

    [Fact]
    public void OfferNoCloseMarkWhileRunningOrForNoMessage()
    {
        StatusLayout.Closes(new StatusMessage.Working(new Quit()), running: true).ShouldBeFalse();
        StatusLayout.Closes(new StatusMessage.NoSessionSelected(), running: true).ShouldBeFalse();
        StatusLayout.Closes(StatusMessage.None, running: false).ShouldBeFalse();
    }

    [Fact]
    public void OfferACloseMarkForSetupAdvice() => StatusLayout.Closes(new StatusMessage.SetupAdvice(SetupItem.ClaudeBell), running: false).ShouldBeTrue();

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void RefuseARowWithNoRoomInIt(int width)
    {
        ArgumentOutOfRangeException refusal = Should.Throw<ArgumentOutOfRangeException>(() => StatusLayout.Lines(string.Empty, width));

        refusal.ParamName.ShouldBe("width");
    }

    [Fact]
    public void BreakAFirstWordWiderThanARowWithoutAnEmptyRowBeforeIt()
    {
        StatusLayout.Lines("abcdefgh", 3).ShouldBe(["abc", "def", "gh"]);
    }

    [Fact]
    public void LeaveAShortLastRowItsWholeTextBeforeTheEllipsis()
    {
        StatusLayout.Lines("aaaaaa bbbbbb cc dddddd", 6).ShouldBe(["aaaaaa", "bbbbbb", "cc…"]);
    }
}