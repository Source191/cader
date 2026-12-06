using Source191.Cader.Application;
using Source191.Cader.Tui;
using Terminal.Gui.Views;
using GuiKey = Terminal.Gui.Input.Key;

namespace Source191.Cader.Core.Tests.Tui;

/// <summary>The real dialog's views and buttons without a running application: which button is the default and starts with the focus, and that scrolling leaves it there.</summary>
public sealed class WhatsNewDialogShould : IDisposable
{
    private readonly Dialog dialog = new() { Width = 100, Height = 20 };
    private readonly NotesBox notes = new();
    private readonly IReadOnlyList<Button> buttons;
    private int updates;
    private int closes;

    public WhatsNewDialogShould()
    {
        notes.View.Width = 90;
        notes.View.Height = 8;
        notes.Show([.. Enumerable.Range(1, 40).Select(line => $"line {line}")]);
        dialog.Add(notes.View);
        buttons = WhatsNewDialog.BeforeUpdateButtons(() => updates++, () => closes++);
        foreach (Button button in buttons)
        {
            dialog.AddButton(button);
        }

        WhatsNewDialog.Bind(dialog, notes, buttons[^1]);
        dialog.BeginInit();
        dialog.EndInit();
        dialog.Layout();
    }

    [Fact]
    public void OfferLaterThenUpdateNow()
    {
        buttons.Select(button => button.Text.Replace("_", string.Empty, StringComparison.Ordinal)).ShouldBe([Wording.LaterButton, Wording.UpdateNowButton]);
    }

    [Fact]
    public void StartOnUpdateNowAsTheDefault()
    {
        buttons[1].HasFocus.ShouldBeTrue();
        buttons[1].IsDefault.ShouldBeTrue();
        buttons[0].IsDefault.ShouldBeFalse();
    }

    [Fact]
    public void ScrollWithoutMovingTheFocus()
    {
        dialog.NewKeyDownEvent(GuiKey.PageDown).ShouldBeTrue();
        dialog.NewKeyDownEvent(GuiKey.CursorDown).ShouldBeTrue();

        notes.View.Viewport.Y.ShouldBe(8);
        buttons[1].HasFocus.ShouldBeTrue();
    }

    [Fact]
    public void UpdateOnEnterAfterScrolling()
    {
        dialog.NewKeyDownEvent(GuiKey.PageDown);
        dialog.NewKeyDownEvent(GuiKey.Enter);

        updates.ShouldBe(1);
        closes.ShouldBe(0);
    }

    [Fact]
    public void CloseWithoutUpdatingOnLater()
    {
        buttons[0].InvokeCommand(Terminal.Gui.Input.Command.Accept);

        updates.ShouldBe(0);
        closes.ShouldBe(1);
    }

    [Fact]
    public void GiveUpdateNowNoHotKeySoASecondUNeverUpdates()
    {
        dialog.NewKeyDownEvent(GuiKey.U);
        dialog.NewKeyDownEvent(GuiKey.U.WithShift);
        dialog.NewKeyDownEvent(GuiKey.L);

        updates.ShouldBe(0);
        closes.ShouldBe(1, "the Later hotkey reaches its button here, so U had the chance to");
        buttons[1].HotKey.ShouldBe(GuiKey.Empty);
    }

    public void Dispose()
    {
        foreach (Button button in buttons)
        {
            button.Dispose();
        }

        notes.View.Dispose();
        dialog.Dispose();
    }
}