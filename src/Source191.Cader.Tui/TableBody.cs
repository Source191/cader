using Source191.Cader.Application;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Application.Effects;
using Source191.Cader.Application.Views;
using System.Diagnostics;
using Terminal.Gui.App;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;
using GuiKey = Terminal.Gui.Input.Key;

namespace Source191.Cader.Tui;

/// <summary>
/// One tab of the console: a view's rows in a table with its waiting indicator (its title goes on the frame), the reducer it
/// feeds keys to, and the effects it routes (a dialog to <see cref="DialogEffects"/>, a background effect to its handler
/// through the <see cref="EffectDispatcher"/>, a tab switch or an exit to the console). It keeps the state and the loads. The
/// column styles and widths are <see cref="ColumnSizing{TRow}"/>'s, the header and row tooltips <see cref="TableToolTips{TRow}"/>'s
/// and the detail pane under the table <see cref="DetailReader{TRow}"/>'s. Its message and whether an action
/// is running go to the console's status line, outside the tab. A definition supplies everything specific to the view.
/// </summary>
internal sealed class TableBody<TState, TRow> : ITabBody, IEffectContext, IDisposable
    where TState : IListViewState<TRow>
{
    private readonly IScreenDefinition<TState, TRow> definition;
    private readonly DialogEffects dialogs;
    private readonly EffectDispatcher dispatcher;
    private readonly Func<LoadScope, IProgress<ViewInput>, CancellationToken, Task<ViewInput>> load;
    private readonly TimeProvider clock;
    private readonly ScreenContext context;
    private readonly IApplication app;
    private readonly ITabHost host;
    private readonly TableView table;
    private readonly WaitingIndicator waiting;
    private readonly ColumnSizing<TRow> sizing;
    private readonly TableScroll scroll;
    private readonly DetailReader<TRow> detail;
    private readonly LoadSequence sequence = new();
    private bool isShown;
    private int inFlight;
    private int loading;

    public TableBody(IScreenDefinition<TState, TRow> definition, DialogEffects dialogs, EffectDispatcher dispatcher, Func<LoadScope, IProgress<ViewInput>, CancellationToken, Task<ViewInput>> load, TimeProvider clock, ScreenContext context, IApplication app, ITabHost host, TState initial)
    {
        this.definition = definition;
        this.dialogs = dialogs;
        this.dispatcher = dispatcher;
        this.load = load;
        this.clock = clock;
        this.context = context;
        this.app = app;
        this.host = host;
        State = initial;

        // The tab's title is the view's Title; it can take focus because Tabs shows whichever tab has it.
        View = new View { Title = Wording.TabTitleFor(definition.Tab), Width = Dim.Fill(), Height = Dim.Fill(), CanFocus = true };
        View.SetScheme(Palette.Plain(Palette.White));

        table = new TableView
        {
            X = 0,
            Y = 0,
            Width = Dim.Fill(),
            Height = Dim.Fill(),
            CanFocus = false,
            FullRowSelect = true,
            MultiSelect = false,
        };
        table.Style.ShowVerticalCellLines = false;
        // The header is a closed box in the tab frames' grey, its names white: lines take the table's scheme, the names the header's, and every row its own colour.
        table.Style.ShowHorizontalHeaderOverline = true;
        table.Style.HeaderScheme = Palette.Plain(Palette.White);
        table.Style.ExpandLastColumn = true;
        table.SetScheme(Palette.Plain(Palette.Grey));
        scroll = new TableScroll(table);
        sizing = new ColumnSizing<TRow>(table, definition.Columns, definition.RowColour, definition.Heading, app);
        TableToolTips<TRow> toolTips = new(table, app, [.. definition.Columns.Select(column => column.Help)], definition.RowTip);
        detail = DetailReader<TRow>.For(definition.Detail, table, app, context.Diagnostics, context.Heartbeat, host);

        // In the middle of the table, whatever the pane under it takes, so the spinner never lands in the pane.
        waiting = new WaitingIndicator(definition.WaitingText(initial)) { Y = Pos.Func(_ => table.Frame.Y + (table.Frame.Height / 2), table) };

        View.Add(table, waiting, toolTips.Anchor);
        foreach (View part in detail.Views)
        {
            View.Add(part);
        }
    }

    public View View { get; }

    public TState State { get; private set; }

    public TabRefresh Refresh => definition.Refresh;

    public IReadOnlyList<TextPart> Counts => definition.Counts(State);

    public TextPart FrameTitle => State.Banner is LoadBanner.Failed failed
        ? new TextPart($"{definition.LoadFailurePrefix}: {failed.Message}", TextTone.Red)
        : new TextPart(DescribedTitle, TextTone.Cyan);

    /// <summary>The table's title, with a filter being typed before it, so the typed text stays in view when the title is cut.</summary>
    private string DescribedTitle => State.List.FilterEditing ? Wording.FilterBeingTyped(State.List.Filter.Text, State.Title) : Wording.Describe(State.Title);

    public IApplication App => app;

    public DiagnosticLog Diagnostics => context.Diagnostics;

    public string HelpText => definition.HelpText;

    public KeyBar Bar(bool updateKnown) => definition.Bar(State, updateKnown);

    public StatusMessage Status => State.Message;

    public bool Running => inFlight > 0;

    public bool Loading => loading > 0;

    /// <summary>Drops the detail still being read, then disposes the tab's view and everything in it; the console removes it from the window first, so nothing is disposed twice.</summary>
    public void Dispose()
    {
        detail.Release();
        View.Dispose();
    }

    /// <summary>
    /// Starts the load on a pool thread; what it reports while it runs is applied on the UI thread only while it is the
    /// newest load and its result has not landed (<see cref="LoadSequence.AcceptPartial"/>), and its result only when no
    /// later load's has (<see cref="LoadSequence.Accept"/>).
    /// </summary>
    public void TriggerLoad(LoadScope scope)
    {
        int ticket = sequence.Begin();
        // Counted from here until the result reaches the UI thread, whatever started the load, so the counts' mark comes and goes with it.
        loading++;
        host.FrameChanged();
        Posted soFar = new(input => app.Invoke(() =>
        {
            if (sequence.AcceptPartial(ticket))
            {
                Apply(input);
            }
        }));
        Task.Run(async () =>
        {
            ViewInput input = await Attempt.RunAsync(Diagnostics, FailureSite.Load, CodeName.For(typeof(TState)), () => load(scope, soFar, CancellationToken.None), exception => new LoadFailed(exception.Message));

            app.Invoke(() =>
            {
                loading--;
                if (!sequence.Accept(ticket))
                {
                    host.FrameChanged();
                    return;
                }

                object before = detail.Current;
                Apply(input);
                if (Equals(detail.Current, before))
                {
                    AskForDetail(refreshed: true);
                }
            });
        }, CancellationToken.None);
    }

    public void OnKey(GuiKey key)
    {
        if (!KeyMapping.TryFrom(key, out Key? mapped))
        {
            return;
        }

        key.Handled = true;
        if (!State.List.FilterEditing && ScrollKeys.TryFor(mapped, out int step))
        {
            sizing.Scroll(step);
            return;
        }

        Press(mapped);
    }

    /// <summary>A key from the keyboard or a click on the key bar, for the reducer; Left and Right move between tabs there.</summary>
    public void Press(Key key) => Apply(new KeyPressed(key));

    public void Reduce(ViewInput input) => Apply(input);

    public bool InFront => isShown && ReferenceEquals(app.TopRunnableView, View.GetTopSuperView());

    public void ShowMessage(StatusMessage message) => State = definition.WithMessage(State, message);

    public void Dispatch(ViewEffect effect) => Dispatch(effect, outcome => new StatusMessage.Reported(outcome));

    public void Dispatch(ViewEffect effect, Func<Outcome, StatusMessage> onUiThread) => RunInBackground(new StatusMessage.Working(effect), token => dispatcher.DispatchAsync(effect, token), onUiThread);

    /// <summary>
    /// Starts the work unless it is an effect equal to one still running in any tab (the same action on the same row), which
    /// is refused with <see cref="StatusMessage.StillRunning"/>; the effect is released as its settle begins, on the UI thread.
    /// </summary>
    public void RunInBackground<T>(StatusMessage working, Func<CancellationToken, Task<T>> action, Func<T, StatusMessage> onUiThread)
    {
        if (working is StatusMessage.Working { Effect: ViewEffect refused } && !context.RunningEffects.TryBegin(refused))
        {
            ShowMessage(new StatusMessage.StillRunning(refused));
            Redraw();
            return;
        }

        State = definition.WithMessage(State, working);
        inFlight++;
        Redraw();
        Task.Run(async () =>
        {
            // The continuation is built here but run on the UI thread, where onUiThread must run.
            Func<StatusMessage> settle = await Attempt.RunAsync<Func<StatusMessage>>(
                Diagnostics,
                FailureSite.Effect,
                Attempt.What(working),
                async () =>
                {
                    T result = await action(CancellationToken.None);
                    return () => onUiThread(result);
                },
                exception => () => new StatusMessage.Failed(exception.Message));

            app.Invoke(() => context.Heartbeat.Mark(Attempt.What(working), () =>
            {
                inFlight--;
                if (working is StatusMessage.Working { Effect: ViewEffect ended })
                {
                    context.RunningEffects.End(ended);
                }

                StatusMessage settled = settle();
                State = definition.WithMessage(State, settled);
                Redraw();
                // Everything, since the watches may not yet have reported what the action changed.
                TriggerLoad(LoadScope.Everything);
            }));
        }, CancellationToken.None);
    }

    /// <summary>A tab shown again reads its selected row's detail afresh.</summary>
    public void Shown(bool shown)
    {
        isShown = shown;
        if (shown)
        {
            detail.AskAgain();
        }

        Redraw();
    }

    public void Redraw()
    {
        DateTimeOffset now = clock.GetUtcNow();
        IReadOnlyList<TableLine<TRow>> lines = State.Lines;
        TRow? selected = State.List.Selected;
        sizing.Selected(selected);
        // The cursor sits on the selected row's line, which a heading never is.
        int index = selected is null ? 0 : Math.Max(lines.ToList().FindIndex(line => line is TableLine<TRow>.Row row && Equals(row.Item, selected)), 0);
        scroll.Show(sizing.Source(lines, now), index, State.List.SelectedKey, State.List.Filter);
        sizing.RestoreOffset();

        // Until the first rows arrive, which a load still running may show before it returns.
        waiting.Show(isShown && !State.List.Loaded && State.List.Rows.Count == 0 && State.Banner is LoadBanner.None, definition.WaitingText(State));
        AskForDetail(refreshed: false);
        View.SetNeedsDraw();
        host.FrameChanged();
    }

    private void AskForDetail(bool refreshed) => detail.AskFor(State.List.Selected, isShown, refreshed);

    /// <summary>Every input the reducer takes (a refresh's rows, a key, a dialog's answer) runs as marked UI-thread work, which a freeze can name.</summary>
    private void Apply(ViewInput input) => context.Heartbeat.Mark(CodeName.For(input.GetType()), () => Applying(input));

    private void Applying(ViewInput input)
    {
        definition.OnInput(State, input);
        ViewUpdate<TState> update = definition.Reduce(State, input);
        State = update.State;
        foreach (ViewEffect effect in update.Effects)
        {
            switch (EffectRoutes.Of(effect.GetType()))
            {
                case EffectRoute.Leave:
                    host.Leave(effect);
                    return;
                case EffectRoute.Switch:
                    Redraw();
                    host.Switch((ISwitchesTab)effect);
                    return;
                case EffectRoute.Consult:
                    Follow(host.Consult((IConsultsSessions)effect));
                    break;
                case EffectRoute.Dialog:
                    dialogs.Show(this, effect);
                    break;
                case EffectRoute.Refresh:
                    host.RefreshShown();
                    break;
                case EffectRoute.Dispatch:
                    Dispatch(effect);
                    break;
                default:
                    throw new UnreachableException();
            }
        }

        Redraw();
    }

    /// <summary>A load's reports, handed to the UI thread as they are made; nothing is captured, so a report never waits on the thread it came from.</summary>
    private sealed class Posted(Action<ViewInput> post) : IProgress<ViewInput>
    {
        public void Report(ViewInput value) => post(value);
    }

    /// <summary>The Sessions tab's answer, run from this tab: the effect goes to its handler, so its outcome shows on this tab's status line, or the reason is shown here.</summary>
    private void Follow(RowDecision decision)
    {
        switch (decision)
        {
            case RowDecision.Act act:
                Dispatch(act.Effect);
                break;
            case RowDecision.Explain explain:
                ShowMessage(explain.Message);
                break;
            default:
                throw new UnreachableException();
        }
    }
}