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
}