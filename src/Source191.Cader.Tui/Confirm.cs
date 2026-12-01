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
        string[] lines = message.Split('\n');
        int width = Math.Clamp(Math.Max(lines.Max(line => line.Length), title.Length) + 6, 40, 110);
        // Six rows are chrome with buttons (terminal-gui-dialogs.md), and the question starts a row down: one fewer hid a
        // one-line question entirely and cut the last line of every other.
        Dialog dialog = new() { Title = title, Width = width, Height = lines.Length + 7 };
        dialog.SetScheme(Palette.Focusable(Palette.White));

        // No hotkey mark, so a branch such as fix_123 keeps its underscore.
        Label text = new() { HotKeySpecifier = new Rune(0xFFFF), X = 1, Y = 1, Width = Dim.Fill(1), Height = lines.Length, Text = message };
        text.SetScheme(Palette.Plain(Palette.Amber));
        dialog.Add(text);

        for (int index = 0; index < buttons.Count; index++)
        {
            bool first = index == 0;
            Button button = new() { Text = $"_{buttons[index]}", IsDefault = first };
            button.Accepting += (_, accepting) =>
            {
                accepting.Handled = true;
                pressed(dialog, first);
            };
            dialog.AddButton(button);
        }

        return dialog;
    }
}