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
        ShouldShowEveryCharacter(dialog, text, message);
    }

    [Fact]
    public void MakeTheFirstButtonTheDefault()
    {
        using Dialog dialog = Confirm.Compose("Delete branch", "Branch fix-123 in Northwind.Inventory is not merged. Delete it anyway?", ["Delete branch", "Keep"], (_, _) => { });
        LayOut(dialog);

        dialog.Buttons.Select(button => button.IsDefault).ShouldBe([true, false]);
    }

    [Fact]
    public void AnswerTrueOnlyForTheFirstButton()
    {
        List<bool> answers = [];
        using Dialog dialog = Confirm.Compose("Delete branch", "Branch fix-123 in Northwind.Inventory is not merged. Delete it anyway?", ["Delete branch", "Keep"], (_, first) => answers.Add(first));
        LayOut(dialog);

        dialog.Buttons[1].InvokeCommand(Terminal.Gui.Input.Command.Accept);
        dialog.Buttons[0].InvokeCommand(Terminal.Gui.Input.Command.Accept);

        answers.ShouldBe([false, true]);
    }

    [Fact]
    public void ShowEveryCharacterOfALongLine()
    {
        string message = "Branch feature/refund-retry-policy-for-partially-shipped-orders in Northwind.Inventory.Reporting.Service is not merged into origin/main. Delete it anyway?";
        using Dialog dialog = Confirm.Compose("Delete branch", message, ["Delete branch", "Keep"], (_, _) => { });
        LayOut(dialog);

        ShouldShowEveryCharacter(dialog, dialog.SubViews.OfType<Label>().Single(), message);
    }

    [Fact]
    public void ShowTheWholeForceWarningForALongRepositoryAndBranch()
    {
        string warning = "A worktree of Northwind.Inventory.Reporting.Service, on branch feature/refund-retry-policy-for-partially-shipped-orders.\nThis deletes the folder below and everything in it that is not committed and pushed.\nTo confirm, give its name:";
        using Dialog dialog = TypedConfirmationDialog.Compose("Force remove", warning, "Enter removes once the text matches exactly. Esc keeps the worktree.", "Northwind.Inventory.Reporting.Service-refund-retry", _ => true, (_, _) => { });
        LayOut(dialog);

        ShouldShowEveryCharacter(dialog, dialog.SubViews.OfType<Label>().First(), warning);
        dialog.SubViews.Where(view => view is Label or TextField).ShouldAllBe(view => view.Frame.Bottom <= dialog.Viewport.Height);
        dialog.SubViews.OfType<TextField>().First().Frame.Y.ShouldBeGreaterThanOrEqualTo(dialog.SubViews.OfType<Label>().First().Frame.Bottom);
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
        const string prompt = "Rename refund-retry-policy-for-partially-shipped-orders.\nThe session restarts under the new name and keeps its conversation.";
        using Dialog dialog = NameDialog.Compose("Rename session", prompt, "New name, then Enter:", "Esc keeps the name.", "refund-retry-policy-for-partially-shipped-orders", (_, _) => { });
        LayOut(dialog);

        Label[] labels = [.. dialog.SubViews.OfType<Label>()];
        labels.ShouldAllBe(label => label.Frame.Bottom <= dialog.Viewport.Height);
        ShouldShowEveryCharacter(dialog, labels[0], prompt);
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

    /// <summary>Every character of the message but its spaces and line breaks is in the label, in order, and every line the label holds fits inside it and the dialog.</summary>
    internal static void ShouldShowEveryCharacter(View dialog, Label label, string message)
    {
        string[] lines = label.Text.Split('\n');
        string.Concat(label.Text.Where(character => !char.IsWhiteSpace(character))).ShouldBe(string.Concat(message.Where(character => !char.IsWhiteSpace(character))));
        lines.ShouldAllBe(line => line.Length <= label.Frame.Width);
        label.Frame.Height.ShouldBeGreaterThanOrEqualTo(lines.Length);
        label.Frame.Bottom.ShouldBeLessThanOrEqualTo(dialog.Viewport.Height);
    }

    internal static void LayOut(View dialog)
    {
        dialog.BeginInit();
        dialog.EndInit();
        dialog.Layout();
    }
}