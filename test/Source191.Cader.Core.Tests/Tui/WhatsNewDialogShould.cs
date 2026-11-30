using Source191.Cader.Application;
using Source191.Cader.Tui;
using Terminal.Gui.Views;
using GuiKey = Terminal.Gui.Input.Key;

namespace Source191.Cader.Core.Tests.Tui;

/// <summary>The real dialog's views without a running application: which button starts with the focus, and that scrolling leaves it there.</summary>
public sealed class WhatsNewDialogShould : IDisposable
{
    private readonly Dialog dialog = new() { Width = 100, Height = 20 };
    private readonly NotesBox notes = new();
    private readonly Button updateNow = new() { Text = Wording.UpdateNowButton };
    private readonly Button later = new() { Text = Wording.LaterButton, IsDefault = true };

    public WhatsNewDialogShould()
    {
        notes.View.Width = 90;
        notes.View.Height = 8;
        notes.Show([.. Enumerable.Range(1, 40).Select(line => $"line {line}")]);
        dialog.Add(notes.View);
        dialog.AddButton(updateNow);
        dialog.AddButton(later);
        WhatsNewDialog.Bind(dialog, notes, later);
        dialog.BeginInit();
        dialog.EndInit();
        dialog.Layout();
    }

    [Fact]
    public void StartOnTheButtonThatChangesNothing()
    {
        later.HasFocus.ShouldBeTrue();
        updateNow.HasFocus.ShouldBeFalse();
    }

    [Fact]
    public void ScrollWithoutMovingTheFocus()
    {
        dialog.NewKeyDownEvent(GuiKey.PageDown).ShouldBeTrue();
        dialog.NewKeyDownEvent(GuiKey.CursorDown).ShouldBeTrue();

        notes.View.Viewport.Y.ShouldBe(8);
        later.HasFocus.ShouldBeTrue();
    }

    public void Dispose()
    {
        updateNow.Dispose();
        later.Dispose();
        notes.View.Dispose();
        dialog.Dispose();
    }
}