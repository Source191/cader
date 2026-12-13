using Source191.Cader.Application;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Application.Views;
using System.Collections.ObjectModel;
using Terminal.Gui.App;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;
using GuiKey = Terminal.Gui.Input.Key;

namespace Source191.Cader.Tui;

/// <summary>
/// The tidy-up dialog: a list of what looks finished under group headings, each item with its box and what removing it
/// would cost, bound to <see cref="TidyUpView"/>, which holds every rule. The list's keys become inputs before its own
/// bindings; the state is pushed back under a binding guard. Nothing is removed here; the flow dispatches the effect it returns.
/// </summary>
internal static class TidyUpDialog
{
    /// <summary>Remove with the ticked items, NothingTicked, or Close when the dialog was left.</summary>
    public static TidyUpEffect Show(IApplication app, DiagnosticLog log, IReadOnlyList<TidyLine> lines)
    {
        TidyUpState state = TidyUpState.Open(lines);
        TidyUpEffect result = new TidyUpEffect.Close();
        bool binding = false;
        // Two cells clear of each side and a row above and below, so the console shows round it at 120 x 36.
        using Dialog dialog = new() { Title = Wording.TidyUpTitle, Width = Math.Max(app.Screen.Width - 4, 40), Height = Math.Max(app.Screen.Height - 2, 12) };
        dialog.SetScheme(Palette.Focusable(Palette.White));
        DialogTabTitle.Apply(app, log, dialog, DialogName.TidyUp);
        ListView list = new() { X = 1, Y = 0, Width = Dim.Fill(1), Height = Dim.Fill(3) };
        // TextView is marked obsolete in favour of the separate tui-cs Editor package; it is still the wrapping box.
#pragma warning disable CS0618
        TextView hint = new() { X = 1, Y = Pos.AnchorEnd(2), Width = Dim.Fill(1), Height = 2, ReadOnly = true, WordWrap = true, CanFocus = false, Text = Wording.TidyUpHint };
#pragma warning restore CS0618
        hint.SetScheme(Palette.Plain(Palette.Grey));
        dialog.Add(list, hint);

        void Push()
        {
            binding = true;
            list.SetSource(new ObservableCollection<string>(state.Lines.Select(line => Wording.TidyUpLineText(line, line is TidyLine.Item item && state.Ticked.Contains(item.Key)))));
            list.SelectedItem = state.Selected;
            binding = false;
        }

        void Apply(TidyUpInput input)
        {
            if (binding)
            {
                return;
            }

            TidyUpUpdate update = TidyUpView.Reduce(state, input);
            state = update.State;
            if (update.Effect is not TidyUpEffect.None)
            {
                result = update.Effect;
                app.RequestStop(dialog);
                return;
            }

            Push();
        }

        TidyUpInput? Pressed(GuiKey key)
        {
            int page = Math.Max(list.Viewport.Height - 1, 1);

            return key switch
            {
                _ when key == GuiKey.CursorUp => new TidyUpInput.Up(),
                _ when key == GuiKey.CursorDown => new TidyUpInput.Down(),
                _ when key == GuiKey.PageUp => new TidyUpInput.PageUp(page),
                _ when key == GuiKey.PageDown => new TidyUpInput.PageDown(page),
                _ when key == GuiKey.Space => new TidyUpInput.Toggle(),
                _ when key == GuiKey.Enter => new TidyUpInput.Confirm(),
                _ when key == GuiKey.Esc => new TidyUpInput.Cancel(),
                _ => null,
            };
        }

        list.KeyDown += (_, key) => key.Handled = Pressed(key) is TidyUpInput input && DialogButtons.Handled(() => Apply(input));
        list.ValueChanged += (_, _) => Apply(new TidyUpInput.Selected(list.SelectedItem ?? -1));
        // Enter reaches the list as Accepting when KeyDown did not take it; either way it removes what is ticked.
        list.Accepting += (_, accepting) => accepting.Handled = DialogButtons.Handled(() => Apply(new TidyUpInput.Confirm()));
        dialog.AddButton(DialogButtons.Button(Wording.CancelWithEscButton, () => Apply(new TidyUpInput.Cancel())));
        dialog.AddButton(DialogButtons.Button(Wording.TidyUpRemoveButton, () => Apply(new TidyUpInput.Confirm())));
        dialog.Initialized += (_, _) =>
        {
            Push();
            list.SetFocus();
        };

        app.Run(dialog);

        return result;
    }
}
