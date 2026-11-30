using Source191.Cader.Tui;
using System.Globalization;
using GuiKey = Terminal.Gui.Input.Key;

namespace Source191.Cader.Core.Tests.Tui;

/// <summary>A real box, ten rows high, over forty lines, so the last row it can start at is thirty.</summary>
public sealed class NotesBoxShould : IDisposable
{
    private readonly NotesBox box = new();

    public NotesBoxShould()
    {
        box.View.Width = 40;
        box.View.Height = 10;
        box.Show(Lines(40));
        box.View.BeginInit();
        box.View.EndInit();
        box.View.Layout();
    }

    [Fact]
    public void ScrollDownALineAndBackUp()
    {
        Press(GuiKey.CursorDown, GuiKey.CursorDown, GuiKey.CursorDown);
        Top.ShouldBe(3);

        Press(GuiKey.CursorUp);
        Top.ShouldBe(2);
    }

    [Fact]
    public void ScrollAPageLessALineSoNothingIsMissed()
    {
        Press(GuiKey.PageDown, GuiKey.PageDown);
        Top.ShouldBe(18);

        Press(GuiKey.PageUp);
        Top.ShouldBe(9);
    }

    [Fact]
    public void ScrollToTheEndAndBackToTheStart()
    {
        Press(GuiKey.End);
        Top.ShouldBe(30);

        Press(GuiKey.Home);
        Top.ShouldBe(0);
    }

    [Fact]
    public void StayAtTheStart()
    {
        Press(GuiKey.CursorUp, GuiKey.PageUp);

        Top.ShouldBe(0);
    }

    [Fact]
    public void StayAtTheEnd()
    {
        Press(GuiKey.End, GuiKey.CursorDown, GuiKey.PageDown);

        Top.ShouldBe(30);
    }

    [Fact]
    public void StayPutWhenEveryLineShows()
    {
        box.Show(Lines(4));

        Press(GuiKey.CursorDown, GuiKey.PageDown, GuiKey.End);

        Top.ShouldBe(0);
    }

    [Fact]
    public void LeaveTheOtherKeysToTheButtons()
    {
        foreach (GuiKey key in new[] { GuiKey.Enter, GuiKey.Esc, GuiKey.Tab, GuiKey.CursorLeft, GuiKey.CursorRight, GuiKey.L })
        {
            box.Scroll(key).ShouldBeFalse(key.ToString());
        }
    }

    [Fact]
    public void KeepItsPlaceWhenTheLinesAreWrappedAgain()
    {
        Press(GuiKey.PageDown, GuiKey.CursorDown);

        box.Show(Lines(60));

        Top.ShouldBe(10);
    }

    [Fact]
    public void ComeBackInRangeWhenThereAreFewerLines()
    {
        Press(GuiKey.End);

        box.Show(Lines(15));

        Top.ShouldBe(5);
    }

    [Fact]
    public void NeverTakeTheFocusFromTheButtons()
    {
        box.View.CanFocus.ShouldBeFalse();
        box.View.ReadOnly.ShouldBeTrue();
    }

    public void Dispose()
    {
        box.View.Dispose();
    }

    private int Top => box.View.Viewport.Y;

    private void Press(params GuiKey[] keys)
    {
        foreach (GuiKey key in keys)
        {
            box.Scroll(key).ShouldBeTrue(key.ToString());
        }
    }

    private static string[] Lines(int count) => [.. Enumerable.Range(1, count).Select(line => line.ToString(CultureInfo.InvariantCulture))];
}