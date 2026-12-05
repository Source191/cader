using Source191.Cader.Application;
using Source191.Cader.Application.Diagnostics;
using System.Text;
using Terminal.Gui.App;
using Terminal.Gui.Drawing;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;
using Attribute = Terminal.Gui.Drawing.Attribute;
using GuiKey = Terminal.Gui.Input.Key;

namespace Source191.Cader.Tui;

/// <summary>
/// A question answered by typing a specific word, for actions that destroy work. The word is shown highlighted on
/// its own line and F2 copies it to the clipboard, so it can be pasted rather than typed. Enter in the box is the
/// only way to confirm, and the dialog stays open, saying what was typed, until the text matches or Esc cancels.
/// Answers the matching text, or <see cref="TypedAnswer.Cancelled"/>.
/// </summary>
internal static class TypedConfirmationDialog
{
    public static TypedAnswer Show(IApplication app, DiagnosticLog log, DialogName name, string title, string message, string hintText, string expected)
    {
        TypedAnswer confirmed = new TypedAnswer.Cancelled();
        using Dialog dialog = Compose(title, message, hintText, expected, text => app.Clipboard?.TrySetClipboardData(text) == true, (asked, answer) =>
        {
            confirmed = answer;
            app.RequestStop(asked);
        });
        DialogTabTitle.Apply(app, log, dialog, name);

        app.Run(dialog);

        return confirmed;
    }

    /// <summary>The dialog with its warning, the name, the box and the hint; a match or Cancel reports its answer, and F2 copies the name through <paramref name="copy"/>.</summary>
    internal static Dialog Compose(string title, string message, string hintText, string expected, Func<string, bool> copy, Action<Dialog, TypedAnswer> answered)
    {
        // The warning wraps to the text's width and takes at least three rows; six rows are chrome with buttons
        // (terminal-gui-dialogs.md), so the dialog is thirteen rows taller than the warning.
        IReadOnlyList<string> lines = HangingWrap.Lines(message.Split('\n'), 88);
        int rows = Math.Max(lines.Count, 3);
        Dialog dialog = new() { Title = title, Width = 94, Height = rows + 13 };
        dialog.SetScheme(Palette.Focusable(Palette.White));

        Label text = new() { HotKeySpecifier = new Rune(0xFFFF), X = 1, Y = 1, Width = Dim.Fill(1), Height = rows, Text = string.Join('\n', lines) };
        text.SetScheme(Palette.Plain(Palette.Amber));
        // The name sits in a read-only box, opened focused with the whole name selected, so Ctrl+C copies it
        // (or a mouse drag inside the box selects part of it); F2 copies it from anywhere in the dialog.
        TextField target = new() { X = 1, Y = rows + 1, Width = Dim.Fill(1), Text = expected, ReadOnly = true };
        // A read-only field is drawn with the ReadOnly role once it loses focus, so every role gets the same colours.
        Attribute highlight = Palette.Highlight().Normal;
        target.SetScheme(new Scheme { Normal = highlight, Focus = highlight, HotNormal = highlight, HotFocus = highlight, Editable = highlight, ReadOnly = highlight, Disabled = highlight });
        Label caption = new() { X = 1, Y = rows + 2, Text = "Ctrl+C copies it (or F2). Below: paste or type it, then Enter:" };
        TextField input = new() { X = 1, Y = rows + 3, Width = Dim.Fill(1) };
        // The box must be visible before anything is typed, so it gets its own grey background (cyan once focused).
        Attribute box = new(Palette.White, Palette.FieldBackground);
        input.SetScheme(new Scheme { Normal = box, Focus = Palette.Highlight().Normal, HotNormal = box, HotFocus = Palette.Highlight().Normal, Editable = box, Disabled = box });
        Label problem = new() { X = 1, Y = rows + 4, Width = Dim.Fill(1), Height = 1, Text = " " };
        problem.SetScheme(Palette.Plain(Palette.Red));
        Label hint = new() { X = 1, Y = rows + 5, Width = Dim.Fill(1), Height = 1, Text = hintText };
        hint.SetScheme(Palette.Plain(Palette.Grey));
        dialog.Add(text, target, caption, input, problem, hint);
        target.Accepting += (_, accepting) =>
        {
            accepting.Handled = true;
            input.SetFocus();
        };

        // No Remove button and no default button: a button would invite pressing it before anything was typed.
        // Enter in the box raises the field's Accepting event (verified with the harness), which is the only way in.
        input.Accepting += (_, accepting) =>
        {
            accepting.Handled = true;
            string typed = input.Text;
            if (string.Equals(typed, expected, StringComparison.Ordinal))
            {
                answered(dialog, new TypedAnswer.Typed(typed));
                return;
            }

            problem.Text = typed.Length == 0
                ? Wording.NothingTypedYet(expected)
                : Wording.NotTheSame(typed);
        };
        dialog.KeyDown += (_, key) =>
        {
            if (key == GuiKey.F2)
            {
                key.Handled = true;
                hint.Text = copy(expected)
                    ? Wording.CopiedToClipboard(expected)
                    : Wording.ClipboardUnavailable;
            }
        };
        Button copyName = new() { Text = Wording.CopyNameButton };
        copyName.Accepting += (_, accepting) =>
        {
            accepting.Handled = true;
            dialog.NewKeyDownEvent(GuiKey.F2);
            input.SetFocus();
        };
        Button cancel = new() { Text = Wording.CancelWithEscButton };
        cancel.Accepting += (_, accepting) =>
        {
            accepting.Handled = true;
            answered(dialog, new TypedAnswer.Cancelled());
        };
        dialog.AddButton(copyName);
        dialog.AddButton(cancel);
        dialog.Initialized += (_, _) =>
        {
            target.SetFocus();
            target.SelectAll();
        };

        return dialog;
    }
}