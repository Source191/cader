using Source191.Cader.Tui;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;
using GuiKey = Terminal.Gui.Input.Key;

namespace Source191.Cader.Core.Tests.Tui;

/// <summary>The real question dialogs' views without a running application: every line of the question lies inside the dialog, above its buttons, as written.</summary>
public sealed class ConfirmShould
{
    [Theory]
    [InlineData("Branch fix-123 in Northwind.Inventory is not merged. Delete it anyway?")]
    [InlineData("Delete the local branch spike-refunds in Northwind.Inventory?\nEvery commit on it is on a remote branch or inside its merged pull request.")]
    [InlineData("Put back to the default, and save?\n  Refresh: 5 s -> 2 s\n\nThe accounts stay as they are.")]
    public void ShowEveryLineOfTheQuestion(string message)
    {
        using Dialog dialog = Confirm.Compose("Delete branch", message, ["Delete branch", "Keep"], (_, _) => { });
        LayOut(dialog);

        Label text = dialog.SubViews.OfType<Label>().Single();
        text.Frame.Height.ShouldBe(message.Split('\n').Length);
        text.Frame.Bottom.ShouldBeLessThanOrEqualTo(dialog.Viewport.Height);
    }

    [Fact]
    public void KeepAnUnderscoreInTheQuestion()
    {
        using Dialog dialog = Confirm.Compose("Delete branch", "Branch fix_123 in Northwind.Inventory is not merged. Delete it anyway?", ["Delete branch", "Keep"], (_, _) => { });
        LayOut(dialog);

        dialog.SubViews.OfType<Label>().Single().HotKey.ShouldBe(GuiKey.Empty);
    }

    [Fact]
    public void ShowTheWholeNameDialogAboveItsButton()
    {
        using Dialog dialog = NameDialog.Compose("Rename session", "Rename fix_123.\nThe session restarts under the new name and keeps its conversation.", "New name, then Enter:", "Esc keeps the name.", "fix_123", (_, _) => { });
        LayOut(dialog);

        Label[] labels = [.. dialog.SubViews.OfType<Label>()];
        labels.ShouldAllBe(label => label.Frame.Bottom <= dialog.Viewport.Height);
        labels[0].HotKey.ShouldBe(GuiKey.Empty);
    }

    private static void LayOut(View dialog)
    {
        dialog.BeginInit();
        dialog.EndInit();
        dialog.Layout();
    }
}