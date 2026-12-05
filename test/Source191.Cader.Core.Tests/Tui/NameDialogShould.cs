using Source191.Cader.Tui;
using Terminal.Gui.Views;

namespace Source191.Cader.Core.Tests.Tui;

/// <summary>The name dialog's views without a running application.</summary>
public sealed class NameDialogShould
{
    [Fact]
    public void ShowTheWholePromptForALongSessionName()
    {
        string prompt = "Rename refund-retry-policy-for-partially-shipped-orders-in-northwind-inventory.\nThe session restarts under the new name and keeps its conversation.";
        using Dialog dialog = NameDialog.Compose("Rename session", prompt, "New name, then Enter:", "Esc keeps the name.", "refund-retry-policy-for-partially-shipped-orders-in-northwind-inventory", (_, _) => { });
        ConfirmShould.LayOut(dialog);

        Label[] labels = [.. dialog.SubViews.OfType<Label>()];
        ConfirmShould.ShouldShowEveryCharacter(dialog, labels[0], prompt);
        labels.ShouldAllBe(label => label.Frame.Bottom <= dialog.Viewport.Height);
        labels[1].Frame.Y.ShouldBeGreaterThanOrEqualTo(labels[0].Frame.Bottom);
    }

    [Fact]
    public void AnswerWhatWasTypedOnEnter()
    {
        List<TypedAnswer> answers = [];
        using Dialog dialog = NameDialog.Compose("Rename session", "Rename fix-123.", "New name, then Enter:", "Esc keeps the name.", "fix-123", (_, given) => answers.Add(given));
        ConfirmShould.LayOut(dialog);
        TextField input = dialog.SubViews.OfType<TextField>().Single();

        input.Text = "fix-123-orders";
        input.NewKeyDownEvent(Terminal.Gui.Input.Key.Enter);

        answers.ShouldBe([new TypedAnswer.Typed("fix-123-orders")]);
    }

    [Fact]
    public void AnswerCancelledOnCancel()
    {
        List<TypedAnswer> answers = [];
        using Dialog dialog = NameDialog.Compose("Rename session", "Rename fix-123.", "New name, then Enter:", "Esc keeps the name.", "fix-123", (_, given) => answers.Add(given));
        ConfirmShould.LayOut(dialog);

        dialog.Buttons.Single().InvokeCommand(Terminal.Gui.Input.Command.Accept);

        answers.ShouldBe([new TypedAnswer.Cancelled()]);
    }
}