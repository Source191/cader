using Source191.Cader.Application;
using Source191.Cader.Application.Diagnostics;
using System.Drawing;
using System.Text;
using Terminal.Gui.App;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;

namespace Source191.Cader.Tui;

/// <summary>
/// What changed, wrapped to a box up to 100 columns wide (<see cref="NotesFit"/>) that the arrow keys, PageUp, PageDown,
/// Home, End and the mouse wheel scroll while the focus stays on the buttons. Before an update they are Update now and
/// Later, with Update now the default and focused, so Enter updates, even after scrolling; the dialog opens only on U, so
/// no stray Enter reaches it. With nothing to update it has Close alone. Esc closes it either way. Update now has no
/// hotkey, so a second U never updates. The lines are notes read from outside the program, already stripped of control
/// characters, and the box shows them as text: nothing in them is ever opened.
/// </summary>
internal static class WhatsNewDialog
{
    private static readonly Rune NoHotKey = new('￿');

    /// <summary>Before an update: true when Update now was chosen.</summary>
    public static bool AskBeforeUpdate(IApplication app, DiagnosticLog log, string title, IReadOnlyList<string> lines)
    {
        bool update = false;
        Run(
            app,
            log,
            title,
            lines,
            dialog =>
            {
                IReadOnlyList<Button> buttons = BeforeUpdateButtons(
                    () =>
                    {
                        update = true;
                        app.RequestStop(dialog);
                    },
                    () => app.RequestStop(dialog));
                foreach (Button button in buttons)
                {
                    dialog.AddButton(button);
                }

                return buttons[^1];
            });

        return update;
    }

    /// <summary>With nothing to update: the running version's notes and Close.</summary>
    public static void ShowNotes(IApplication app, DiagnosticLog log, string title, IReadOnlyList<string> lines) =>
        Run(
            app,
            log,
            title,
            lines,
            dialog =>
            {
                Button close = Accepts(new() { Text = $"_{Wording.CloseButton}" }, () => app.RequestStop(dialog));
                dialog.AddButton(close);

                return close;
            });

    /// <summary>
    /// Later, calling <paramref name="close"/>, then Update now, with no hotkey, calling <paramref name="update"/>: in the
    /// order to add them, as <c>Dialog.AddButton</c> makes the last button added the default.
    /// </summary>
    internal static IReadOnlyList<Button> BeforeUpdateButtons(Action update, Action close)
    {
        Button later = Accepts(new() { Text = $"_{Wording.LaterButton}" }, close);

        return [later, Accepts(new() { HotKeySpecifier = NoHotKey, Text = Wording.UpdateNowButton }, update)];
    }

    /// <summary>Runs the dialog over the lines, its buttons added by <paramref name="addButtons"/>, which answers the one that starts with the focus, fitting it again whenever the screen changes.</summary>
    private static void Run(IApplication app, DiagnosticLog log, string title, IReadOnlyList<string> lines, Func<Dialog, Button> addButtons)
    {
        using Dialog dialog = new() { Title = title };
        dialog.SetScheme(Palette.Focusable(Palette.White));
        DialogTabTitle.Apply(app, log, dialog, DialogName.WhatsNew);

        NotesBox notes = new();
        notes.View.X = 1;
        notes.View.Width = Dim.Fill(1);
        notes.View.Height = Dim.Fill();
        notes.View.SetScheme(Palette.Plain(Palette.Amber));
        dialog.Add(notes.View);
        Bind(dialog, notes, addButtons(dialog));

        Fit();
        app.ScreenChanged += OnScreenChanged;
        try
        {
            app.Run(dialog);
        }
        finally
        {
            app.ScreenChanged -= OnScreenChanged;
        }

        void OnScreenChanged(object? sender, EventArgs<Rectangle> changed) => Fit();

        void Fit()
        {
            NotesFit fit = NotesFit.For(lines, title, app.Screen.Width, app.Screen.Height);
            dialog.Width = fit.Width;
            dialog.Height = fit.Height;
            notes.Show(fit.Lines);
        }
    }
    /// <summary>
    /// Scrolls the notes by the dialog's keys and starts the focus on this button: with the notes unable to take it, Terminal.Gui
    /// would start it on the first button, Update now, whichever is the default.
    /// </summary>
    internal static void Bind(Dialog dialog, NotesBox notes, Button first)
    {
        dialog.KeyDown += (_, key) => key.Handled = notes.Scroll(key);
        dialog.Initialized += (_, _) => first.SetFocus();
    }

    /// <summary>The button, calling <paramref name="accepted"/> when chosen.</summary>
    private static Button Accepts(Button button, Action accepted)
    {
        button.Accepting += (_, accepting) =>
        {
            accepting.Handled = true;
            accepted();
        };

        return button;
    }
}