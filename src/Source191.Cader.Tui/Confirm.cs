using Source191.Cader.Application;
using Source191.Cader.Application.Diagnostics;
using System.Text;
using Terminal.Gui.App;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;
namespace Source191.Cader.Tui;

/// <summary>
/// A question with buttons, in the console's colours rather than Terminal.Gui's default blue. Answers true when the first
/// button, the default, was pressed; any other button or Esc answers false.
/// </summary>
internal static class Confirm
{
    /// <summary>The widest a question's line is shown before it wraps: the dialog is at most six columns wider.</summary>
    private const int MostTextWidth = 104;

    public static bool Ask(IApplication app, DiagnosticLog log, DialogName name, string title, string message, params string[] buttons)
    {
        bool answer = false;
        using Dialog dialog = Compose(title, message, buttons, (asked, first) =>
        {
            answer = first;
            app.RequestStop(asked);
        });
        DialogTabTitle.Apply(app, log, dialog, name);

        app.Run(dialog);

        return answer;
    }

    /// <summary>The dialog with its question and buttons; a press reports the dialog and whether it was the first button.</summary>
    internal static Dialog Compose(string title, string message, IReadOnlyList<string> buttons, Action<Dialog, bool> pressed)
    {
        // Wrapped to the widest dialog's text, so a long branch or repository name is never cut at the edge.
        IReadOnlyList<string> lines = HangingWrap.Lines(message.Split('\n'), MostTextWidth);
        int width = Math.Clamp(Math.Max(lines.Max(line => line.Length), title.Length) + 6, 40, MostTextWidth + 6);
        // Six rows are chrome with buttons (terminal-gui-dialogs.md), and the question starts a row down: one fewer hid a
        // one-line question entirely and cut the last line of every other.
        Dialog dialog = new() { Title = title, Width = width, Height = lines.Count + 7 };
        dialog.SetScheme(Palette.Focusable(Palette.White));

        // No hotkey mark, so a branch such as fix_123 keeps its underscore.
        Label text = new() { HotKeySpecifier = new Rune(0xFFFF), X = 1, Y = 1, Width = Dim.Fill(1), Height = lines.Count, Text = string.Join('\n', lines) };
        text.SetScheme(Palette.Plain(Palette.Amber));
        dialog.Add(text);

        for (int index = 0; index < buttons.Count; index++)
        {
            bool first = index == 0;
            Button button = new() { Text = $"_{buttons[index]}" };
            button.Accepting += (_, accepting) =>
            {
                accepting.Handled = true;
                pressed(dialog, first);
            };
            dialog.AddButton(button);
        }

        // AddButton makes the last button added the default (terminal-gui-dialogs.md), so the first is made it once all are in.
        for (int index = 0; index < dialog.Buttons.Length; index++)
        {
            dialog.Buttons[index].IsDefault = index == 0;
        }

        return dialog;
    }
}