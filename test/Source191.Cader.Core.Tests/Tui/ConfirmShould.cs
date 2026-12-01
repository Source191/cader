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

    [Fact]
    public void ShowTheWholeTypedConfirmationAboveItsButtons()
    {
        string warning = "A local branch of Northwind.Inventory.\nThis deletes the local branch below and every commit on it that is on no remote branch.\nTo confirm, give its name:";
        using Dialog dialog = TypedConfirmationDialog.Compose("Force delete branch", warning, "Enter deletes once the text matches exactly. Esc keeps the branch.", "spike_refunds", _ => true, (_, _) => { });
        LayOut(dialog);

        View[] views = [.. dialog.SubViews.Where(view => view is Label or TextField)];
        views.ShouldAllBe(view => view.Frame.Bottom <= dialog.Viewport.Height);
        Label text = views.OfType<Label>().First();
        text.Frame.Height.ShouldBe(3);
        text.Frame.Width.ShouldBeGreaterThanOrEqualTo(warning.Split('\n').Max(line => line.Length));
        text.HotKey.ShouldBe(GuiKey.Empty);
    }

    [Fact]
    public void AnswerTheTypedNameOnlyWhenItMatches()
    {
        TypedAnswer answer = new TypedAnswer.Cancelled();
        int answers = 0;
        using Dialog dialog = TypedConfirmationDialog.Compose("Force remove", "A worktree of Northwind.Inventory.\nThis deletes the folder below.\nTo confirm, give its name:", "Esc keeps the worktree.", "Northwind.Inventory-fix-123", _ => true, (_, given) =>
        {
            answer = given;
            answers++;
        });
        LayOut(dialog);
        TextField input = dialog.SubViews.OfType<TextField>().Last();

        input.Text = "Northwind.Inventory";
        input.NewKeyDownEvent(GuiKey.Enter);
        answers.ShouldBe(0);

        input.Text = "Northwind.Inventory-fix-123";
        input.NewKeyDownEvent(GuiKey.Enter);
        answers.ShouldBe(1);
        answer.ShouldBe(new TypedAnswer.Typed("Northwind.Inventory-fix-123"));
    }

    private static void LayOut(View dialog)
    {
        dialog.BeginInit();
        dialog.EndInit();
        dialog.Layout();
    }
}