using Source191.Cader.Application;
using Source191.Cader.Application.Diagnostics;
using System.Text;
using Terminal.Gui.App;
using Terminal.Gui.Drawing;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;
using Attribute = Terminal.Gui.Drawing.Attribute;

namespace Source191.Cader.Tui;

/// <summary>Asks for one line of text, pre-filled. Enter in the box answers what was typed; Esc or Cancel answers <see cref="TypedAnswer.Cancelled"/>.</summary>
internal static class NameDialog
{
    public static TypedAnswer Show(IApplication app, DiagnosticLog log, DialogName name, string title, string message, string caption, string hintText, string current)
    {
        TypedAnswer answer = new TypedAnswer.Cancelled();
        using Dialog dialog = Compose(title, message, caption, hintText, current, (asked, given) =>
        {
            answer = given;
            app.RequestStop(asked);
        });
        DialogTabTitle.Apply(app, log, dialog, name);

        app.Run(dialog);

        return answer;
    }

    /// <summary>The dialog with its question, box and hint; Enter in the box reports what was typed, Cancel reports <see cref="TypedAnswer.Cancelled"/>.</summary>
    internal static Dialog Compose(string title, string message, string caption, string hintText, string current, Action<Dialog, TypedAnswer> answered)
    {
        // Six rows are chrome with a button (terminal-gui-dialogs.md), so 12 leaves the six rows the hint ends on.
        Dialog dialog = new() { Title = title, Width = 72, Height = 12 };
        dialog.SetScheme(Palette.Focusable(Palette.White));

        Label text = new() { HotKeySpecifier = new Rune(0xFFFF), X = 1, Y = 1, Width = Dim.Fill(1), Height = 2, Text = message };
        text.SetScheme(Palette.Plain(Palette.Amber));
        Label boxCaption = new() { X = 1, Y = 3, Text = caption };
        TextField input = new() { X = 1, Y = 4, Width = Dim.Fill(1), Text = current };
        Attribute box = new(Palette.White, Palette.FieldBackground);
        input.SetScheme(new Scheme { Normal = box, Focus = Palette.Highlight().Normal, HotNormal = box, HotFocus = Palette.Highlight().Normal, Editable = box, Disabled = box });
        Label hint = new() { X = 1, Y = 5, Width = Dim.Fill(1), Height = 1, Text = hintText };
        hint.SetScheme(Palette.Plain(Palette.Grey));
        dialog.Add(text, boxCaption, input, hint);

        input.Accepting += (_, accepting) =>
        {
            accepting.Handled = true;
            answered(dialog, new TypedAnswer.Typed(input.Text));
        };
        Button cancel = new() { Text = Wording.CancelWithEscButton };
        cancel.Accepting += (_, accepting) =>
        {
            accepting.Handled = true;
            answered(dialog, new TypedAnswer.Cancelled());
        };
        dialog.AddButton(cancel);
        dialog.Initialized += (_, _) => input.SetFocus();

        return dialog;
    }
}