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
/// Home, End and the mouse wheel scroll while the focus stays on the buttons. Before an update they are Update now, Release
/// page and Later, with Later the default so an Enter pressed as it opens does nothing; Release page leaves it open.
/// After an update it has Close alone. Esc closes it either way. Update now has no hotkey, so a second U never updates.
/// The lines are notes read from outside the program, already stripped of control characters, and the box shows them as
/// text: nothing in them is ever opened.
/// </summary>
internal static class WhatsNewDialog
{
    private static readonly Rune NoHotKey = new('￿');

    /// <summary>Before an update: true when Update now was chosen; Release page calls <paramref name="openReleasePage"/> and stays open.</summary>
    public static bool AskBeforeUpdate(IApplication app, DiagnosticLog log, string title, IReadOnlyList<string> lines, Action openReleasePage)
    {
        bool update = false;
        Run(
            app,
            log,
            title,
            lines,
            dialog =>
            {
                Button updateNow = Plain(Wording.UpdateNowButton);
                updateNow.Accepting += (_, accepting) =>
                {
                    accepting.Handled = true;
                    update = true;
                    app.RequestStop(dialog);
                };
                Button releasePage = new() { Text = $"_{Wording.ReleasePageButton}" };
                releasePage.Accepting += (_, accepting) =>
                {
                    accepting.Handled = true;
                    openReleasePage();
                };
                dialog.AddButton(updateNow);
                dialog.AddButton(releasePage);
                dialog.AddButton(Closing(app, dialog, $"_{Wording.LaterButton}"));
            });

        return update;
    }

    /// <summary>The first start of a new version: the lines and Close.</summary>
    public static void ShowAfterUpdate(IApplication app, DiagnosticLog log, string title, IReadOnlyList<string> lines) =>
        Run(app, log, title, lines, dialog => dialog.AddButton(Closing(app, dialog, $"_{Wording.CloseButton}")));

    /// <summary>Runs the dialog over the lines, its buttons added by <paramref name="addButtons"/>, fitting it again whenever the screen changes.</summary>
    private static void Run(IApplication app, DiagnosticLog log, string title, IReadOnlyList<string> lines, Action<Dialog> addButtons)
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
        dialog.KeyDown += (_, key) => key.Handled = notes.Scroll(key);
        addButtons(dialog);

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
    /// <summary>The default button, which takes the first focus and closes the dialog.</summary>
    private static Button Closing(IApplication app, Dialog dialog, string text)
    {
        Button button = new() { Text = text, IsDefault = true };
        button.Accepting += (_, accepting) =>
        {
            accepting.Handled = true;
            app.RequestStop(dialog);
        };

        return button;
    }

    private static Button Plain(string text) => new() { HotKeySpecifier = NoHotKey, Text = text };
}