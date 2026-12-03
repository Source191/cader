using Source191.Cader.Application;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Application.Launch;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using System.Collections.ObjectModel;
using Terminal.Gui.App;
using Terminal.Gui.Views;
using GuiKey = Terminal.Gui.Input.Key;

namespace Source191.Cader.Tui;

/// <summary>
/// The new-session dialog: <see cref="WizardControls"/> bound to <see cref="WizardView"/>, which holds every rule. Each
/// control event becomes a <see cref="WizardInput"/>; after each reduce the state is pushed back to the controls, and the
/// events that pushing raises are ignored. Nothing is started here but the early fetch the wizard asks for, which runs on a pool
/// thread and is never awaited; the screen runs the plan so the dialog closes at once.
/// </summary>
internal static class LaunchWizardDialog
{
    /// <summary>The effect the wizard ended on: <see cref="WizardEffect.Launch"/> with the plan, or <see cref="WizardEffect.Close"/>.</summary>
    public static WizardEffect Show(IApplication app, DiagnosticLog log, TimeProvider clock, RepositoryCatalogue catalogue, IRecentRepositories recentRepositories, TrustRecords trustRecords, TrustTab trustTab, IFolders folders, Settings settings, WizardOrigin origin, BaseFetches fetches, WizardFit.Fits fit)
    {
        // Read once, on a pool thread: Terminal.Gui installs a synchronisation context while it runs, so awaiting
        // on the UI thread and then blocking for the result would deadlock (it did, after every attach-and-return).
#pragma warning disable RS0030 // Blocks on a pool thread because Terminal.Gui's synchronisation context would deadlock an await here.
        // Trust is read beside them and only for the list: a fixed folder's wizard marks nothing.
        Task<IReadOnlyList<FolderPath>> recentRead = Task.Run(recentRepositories.ReadRecentRepositoriesAsync);
        Task<WorkspaceTrust> trustRead = origin is WizardOrigin.Anywhere ? Task.Run(trustRecords.ReadAsync) : Task.FromResult<WorkspaceTrust>(new WorkspaceTrust.Unknown());
        IReadOnlyList<FolderPath> recent = recentRead.GetAwaiter().GetResult();
        WorkspaceTrust trust = trustRead.GetAwaiter().GetResult();
#pragma warning restore RS0030
        WizardState state = WizardState.Open(catalogue, recent, folders, settings, origin) with { Trust = trust };
        WizardFilterWatch watch = WizardFilterWatch.Open(state, log, clock);
        WizardEffect result = new WizardEffect.Close();
        bool binding = false;
        IReadOnlyList<string> listed = [];
        WizardControls controls = new(state);
        // One 76-cell column, as tall as WizardFit allows so the repository list gets the rows; a fixed folder's form is
        // the directory, the name and description and a two-line preview, so its dialog is sized to them.
        using Dialog dialog = new() { Title = Wording.WizardTitle(state), Width = fit.Width, Height = fit.Height };
        dialog.SetScheme(Palette.Focusable(Palette.White));
        DialogTabTitle.Apply(app, log, dialog, DialogName.NewSession);
        dialog.Add(controls.All);
        object? trustAgain = null;
        bool readingTrust = false;
        bool open = true;
        // Shown only while the chosen folder is marked (Push); its action is bound below, once Apply can be called.
        Button trustButton = new() { Text = Wording.TrustButton };

        void Apply(WizardInput input)
        {
            if (binding)
            {
                return;
            }

            WizardUpdate update = WizardView.Reduce(state, input);
            state = update.State;
            if (update.Effect is WizardEffect.Prefetch prefetch)
            {
                _ = fetches.Begin(prefetch.Repository);
            }

            if (update.Effect is WizardEffect.OpenTrustTab trusting)
            {
                _ = Task.Run(() => trustTab.OpenAsync(trusting.Folder));
                ReadTrustAgain();
            }

            if (update.Effect is not (WizardEffect.None or WizardEffect.Prefetch or WizardEffect.OpenTrustTab))
            {
                result = update.Effect;
                app.RequestStop(dialog);
                return;
            }

            Push();
        }

        void Push()
        {
            binding = true;
            IReadOnlyList<string> names = Wording.WizardListRows(state);
            if (!names.SequenceEqual(listed))
            {
                listed = names;
                controls.Repositories.SetSource(new ObservableCollection<string>(names));
            }

            watch.ListFilled();
            controls.Repositories.SelectedItem = state.SelectedIndex;
            controls.Chosen.Text = Wording.WizardChosen(state);
            controls.Preview.Text = state.Preview;
            controls.Problem.Text = Wording.Describe(state.Problem);
            controls.Hint.Text = Wording.WizardHint(state);
            trustButton.Visible = state.Untrusted is RepositoryPick.Picked;
            controls.Fields[state.Focus].SetFocus();
            binding = false;
        }

        // After F7, the records are read again on a pool thread every few seconds while the dialog is open, one read at a time,
        // so the mark goes soon after the trust prompt is accepted; the answer is applied on the UI thread only while it is open.
        void ReadTrustAgain()
        {
            trustAgain ??= app.AddTimeout(RefreshTimes.TrustAgain, () =>
            {
                if (!readingTrust)
                {
                    readingTrust = true;
                    _ = ReadTrustAsync();
                }

                return open;
            });
        }

        async Task ReadTrustAsync()
        {
            WorkspaceTrust read = await Task.Run(trustRecords.ReadAsync).ConfigureAwait(false);
            app.Invoke(() =>
            {
                readingTrust = false;
                if (open)
                {
                    Apply(new WizardInput.TrustRead(read));
                }
            });
        }

        // The texts follow their change events; reading them again at Start, as the dialog always did, means no missed event can launch a stale name.
        void Start()
        {
            Apply(new WizardInput.NameChanged(controls.Name.Text));
            Apply(new WizardInput.DescriptionChanged(controls.Description.Text));
            Apply(new WizardInput.Start());
        }

        controls.WhenFocused(field => Apply(new WizardInput.FieldFocused(field)));
        // The watch hears the change before Apply, so it records whether the list was filled before this input's own Push.
        controls.Filter.TextChanging += (_, changing) =>
        {
            watch.FilterChanged(changing.Result ?? string.Empty);
            Apply(new WizardInput.FilterChanged(changing.Result ?? string.Empty));
        };
        controls.Repositories.ValueChanged += (_, _) => Apply(new WizardInput.ChoiceSelected(controls.Repositories.SelectedItem ?? -1));
        controls.Name.TextChanging += (_, changing) => Apply(new WizardInput.NameChanged(changing.Result ?? string.Empty));
        controls.Description.TextChanging += (_, changing) => Apply(new WizardInput.DescriptionChanged(changing.Result ?? string.Empty));
        controls.Mode.ValueChanged += (_, _) => Apply(new WizardInput.ModeChanged(OptionSelectors.At<LaunchMode>(controls.Mode.Value)));
        controls.Before.ValueChanged += (_, _) => Apply(new WizardInput.BeforeBranchingChanged(OptionSelectors.At<BeforeBranching>(controls.Before.Value)));
        controls.BaseRef.ValueChanged += (_, _) => Apply(new WizardInput.BaseChanged(OptionSelectors.At<WorktreeBase>(controls.BaseRef.Value)));
        // Arrow and page keys typed in the filter drive the list; a letter or Backspace typed in the list is typing in the filter.
        controls.Filter.KeyDown += (_, key) => key.Handled = controls.ListDelta(key) is int delta && DialogButtons.Handled(() => Apply(new WizardInput.ListMoved(delta)));
        controls.Repositories.KeyDown += (_, key) => key.Handled = (key == GuiKey.Backspace || (!key.IsAlt && !key.IsCtrl && key.AsRune.Value >= ' ')) && controls.Filter.SetFocus() && controls.Filter.NewKeyDownEvent(key);
        controls.Filter.Accepting += (_, accepting) => accepting.Handled = DialogButtons.Handled(() => Apply(new WizardInput.ConfirmRepository()));
        controls.Repositories.Accepting += (_, accepting) => accepting.Handled = DialogButtons.Handled(() => Apply(new WizardInput.ConfirmRepository()));
        // Enter in the name moves on, or for a fixed folder starts the session in a tab, so the texts are read again first as Start does.
        controls.Name.Accepting += (_, accepting) => accepting.Handled = DialogButtons.Handled(() =>
        {
            Apply(new WizardInput.NameChanged(controls.Name.Text));
            Apply(new WizardInput.DescriptionChanged(controls.Description.Text));
            Apply(new WizardInput.NextField());
        });
        controls.Description.Accepting += (_, accepting) => accepting.Handled = DialogButtons.Handled(() => Apply(new WizardInput.NextField()));
        // Enter on a selector's option would also choose that option; it only moves on, and the arrows change the choice.
        // The focused option sees the key before the selector does, so the options are where it is caught.
        controls.WhenEnterInSelectors(() => Apply(new WizardInput.NextField()));
        // An Enter no control took would otherwise close the dialog with nothing started.
        dialog.Accepting += (_, accepting) => accepting.Handled = true;
        dialog.KeyDown += (_, key) => key.Handled = Pressed(key) is Action pressed && DialogButtons.Handled(pressed);
        // No default button: Enter never starts anything by itself. F5 and the Start button do, and both open the session's tab.
        dialog.AddButton(DialogButtons.Button(Wording.StartButton, Start));
        trustButton.Accepting += (_, accepting) => accepting.Handled = DialogButtons.Handled(() => Apply(new WizardInput.Trust()));
        dialog.AddButton(trustButton);
        dialog.AddButton(DialogButtons.Button(Wording.CancelWithEscButton, () => Apply(new WizardInput.Cancel())));
        dialog.Initialized += (_, _) => Push();

        app.Run(dialog);
        open = false;
        if (trustAgain is not null)
        {
            app.RemoveTimeout(trustAgain);
        }

        // The dialog's own keys: F5 starts, F7 opens a tab to trust the chosen folder.
        Action? Pressed(GuiKey key) => key switch
        {
            _ when key == GuiKey.F5 => Start,
            _ when key == GuiKey.F7 => () => Apply(new WizardInput.Trust()),
            _ => null,
        };

        return result;
    }
}