using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;

namespace Source191.Cader.Tui;

/// <summary>A spinner and a few words, centred over the empty table until the first rows arrive; the words may change meanwhile, such as a scan's count.</summary>
internal sealed class WaitingIndicator : View
{
    private readonly SpinnerView spinner;
    private readonly Label label;

    public WaitingIndicator(string text)
    {
        X = Pos.Center();
        Y = Pos.Center();
        Width = text.Length + 2;
        Height = 1;
        Visible = false;
        spinner = Spinners.Create(0, 0);
        label = new Label { X = 2, Y = 0, Width = Dim.Fill(), Height = 1, Text = text };
        label.SetScheme(Palette.Plain(Palette.Cyan));
        Add(spinner, label);
    }

    /// <summary>Shows or hides the indicator; new words widen it, still centred.</summary>
    public void Show(bool on, string text)
    {
        Visible = on;
        spinner.Show(on);
        if (label.Text != text)
        {
            label.Text = text;
            Width = text.Length + 2;
        }
    }
}
