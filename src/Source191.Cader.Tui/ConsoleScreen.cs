using Source191.Cader.Application;
using Source191.Cader.Application.Detail;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Application.Effects;
using Source191.Cader.Application.Launch;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using System.Diagnostics;
using Terminal.Gui.App;
using Terminal.Gui.Drawing;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;

namespace Source191.Cader.Tui;

/// <summary>
/// The console: one Terminal.Gui application holding every tab. Row 0 is the settings line beside the icon; the Sessions,
/// Worktrees and Config tabs follow, the counts beside their titles; the key bar takes the last two rows. Keys go to the
/// active tab; a tab switch is applied by <see cref="ConsoleView"/> without leaving the application, and only the exit
/// ends the run (a session opens in a tab of its own, so nothing hands the terminal over), with every tab's state handed back.
/// </summary>
public sealed class ConsoleScreen(
    Func<CancellationToken, Task<ViewInput>> loadSessions,
    RunningLoads listings,
    Func<LoadScope, IProgress<ViewInput>, CancellationToken, Task<ViewInput>> scanWorktrees,
    RunningLoads scans,
    Func<CancellationToken, Task<ViewInput>> readConfig,
    Func<IReadOnlyList<ConfigRow>> settingRows,
    StateTransitionNotifier notifier,
    SessionActivity activity,
    DetailLoader details,
    DialogEffects dialogs,
    EffectDispatcher dispatcher,
    TimeProvider clock,
    ScreenContext context,
    string claudeExecutable,
    FolderLabels folders,
    RefreshSchedule sessionsRefresh,
    RefreshSchedule worktreesRefresh,
    LaunchProgress launchProgress)
    : IConsoleScreen
{
    private readonly Func<CancellationToken, Task<ViewInput>> loadSessions = loadSessions;
    private readonly Func<LoadScope, IProgress<ViewInput>, CancellationToken, Task<ViewInput>> scanWorktrees = scanWorktrees;
    private readonly RunningLoads listings = listings;
    private readonly RunningLoads scans = scans;
    private readonly Func<CancellationToken, Task<ViewInput>> readConfig = readConfig;
    private readonly Func<IReadOnlyList<ConfigRow>> settingRows = settingRows;
    private readonly StateTransitionNotifier notifier = notifier;
    private readonly SessionActivity activity = activity;
    private readonly DetailLoader details = details;
    private readonly DialogEffects dialogs = dialogs;
    private readonly EffectDispatcher dispatcher = dispatcher;
    private readonly TimeProvider clock = clock;
    private readonly ScreenContext context = context;
    private readonly string claudeExecutable = claudeExecutable;
    private readonly FolderLabels folders = folders;
    private readonly RefreshSchedule sessionsRefresh = sessionsRefresh;
    private readonly RefreshSchedule worktreesRefresh = worktreesRefresh;
    private readonly LaunchProgress launchProgress = launchProgress;

    public ConsoleExit Run(ConsoleState initial, WhatsNewAtStart opening)
    {
        using IApplication app = Terminal.Gui.App.Application.Create().Init();
        // Windows Terminal renders 24-bit colour; without this the driver falls back to 16 colours and the palette shifts
        // (https://learn.microsoft.com/windows/console/console-virtual-terminal-sequences).
        if (app.Driver is not null)
        {
            app.Driver.Force16Colors = false;
        }

        // Before the frame and its timers exist, so no key reaches a tab while it is open and nothing waits on the UI thread behind it.
        if (opening is WhatsNewAtStart.Show show)
        {
            WhatsNewDialog.ShowAfterUpdate(app, context.Diagnostics, Wording.WhatsNewAfterUpdateTitle(show.Running), Wording.WhatsNewAfterUpdate(show.Sections));
        }

        using Frame frame = new(this, app, initial);
        context.Clipboard.Attach(app);
        try
        {
            app.Run(frame.Window);
        }
        finally
        {
            context.Clipboard.Detach();
            frame.StopTimers();
        }

        return frame.Exit;
    }

    /// <summary>One run's views and state: the window, the icon and settings row, the three tabs, the counts and title beside them, the key bar and the timers.</summary>
    private sealed class Frame : ITabHost, IDisposable
    {
        private const int SettingsRows = 1;
        private const int StripTop = SettingsRows;
        private const int TitleRow = StripTop + 1;

        /// <summary>Where a status message's words start, after its mark or spinner and a space.</summary>
        private const int StatusWordsAt = 2;

        /// <summary>The cells kept after a message's last word for a space and its close mark.</summary>
        private const int StatusCloseRoom = 2;

        private readonly ConsoleScreen screen;
        private readonly IApplication app;
        private readonly ImageView icon;
        private readonly View[] settings;
        private readonly Tabs tabs;
        private readonly View counts;
        private readonly Label frameTitle;
        private readonly View bar;
        private readonly View statusRows;
        private readonly SpinnerView statusSpinner;
        private readonly Label statusMark;
        private readonly Label[] statusWords;
        private readonly Label statusClose;
        private readonly TableBody<SessionsViewState, SessionRow> sessions;
        private readonly TableBody<WorktreesViewState, WorktreeRow> worktrees;
        private readonly TableBody<ConfigViewState, ConfigRow> config;
        private readonly List<object> timers = [];
        private readonly LayoutAndDrawMarks marks;
        private ConsoleTab active;
        private ConsoleTab? shownTab;
        private ViewEffect leaving = new Quit();
        private bool binding;
        private KeyBar shownBar = new([], []);
        private IReadOnlyList<TextPart> shownCounts = [];
        private IReadOnlyList<IReadOnlyList<TextPart>> shownSettings = [];
        private StatusShown shownStatus = new StatusShown.Nothing();
        private int shownStatusRows;
        private int settingsIndent;
        private LaunchStep drawnStep = LaunchStep.None;
        private ClaudeCodeVersion drawnClaude = new ClaudeCodeVersion.BeingRead();

        public Frame(ConsoleScreen screen, IApplication app, ConsoleState initial)
        {
            this.screen = screen;
            this.app = app;
            active = initial.Active;
            ScreenContext context = screen.context;

            // Terminal.Gui writes the top-level's Title to the terminal (OSC 0) on every run, so this is what the tab shows
            // (https://learn.microsoft.com/windows/console/console-virtual-terminal-sequences).
            Window = new Window { BorderStyle = LineStyle.None, Title = context.Title };
            Window.SetScheme(Palette.Plain(Palette.White));

            icon = LogoIcon.Create();
            settings = [.. Enumerable.Range(0, SettingsRows).Select(row => new View { X = 0, Y = row, Width = Dim.Fill(), Height = 1 })];
            tabs = new Tabs { X = 0, Y = StripTop, Width = Dim.Fill(), Height = Dim.Fill(2) };
            tabs.SetScheme(Palette.Plain(Palette.Grey));
            sessions = new TableBody<SessionsViewState, SessionRow>(new SessionsScreenDefinition(screen.notifier, screen.activity, screen.claudeExecutable, screen.folders, new SessionDetails(screen.details, screen.clock), screen.sessionsRefresh), screen.dialogs, screen.dispatcher, (_, _, token) => screen.loadSessions(token), screen.clock, context, app, this, initial.Sessions);
            worktrees = new TableBody<WorktreesViewState, WorktreeRow>(new WorktreesScreenDefinition(screen.folders, new WorktreeDetails(screen.details, screen.clock), screen.worktreesRefresh), screen.dialogs, screen.dispatcher, screen.scanWorktrees, screen.clock, context, app, this, initial.Worktrees);
            config = new TableBody<ConfigViewState, ConfigRow>(new ConfigScreenDefinition(screen.clock), screen.dialogs, screen.dispatcher, (_, _, token) => screen.readConfig(token), screen.clock, context, app, this, initial.Config);
            tabs.Add(sessions.View, worktrees.View, config.View);
            Array.ForEach([sessions.View, worktrees.View, config.View], view => view.SetScheme(Palette.TabFrame()));
            ReleaseNavigationKeys(tabs, sessions.View, worktrees.View, config.View);
            counts = new View { X = HeaderSpan() + 2, Y = TitleRow, Width = Dim.Fill(), Height = 1 };
            frameTitle = new Label { X = 0, Y = TitleRow, Width = 0, Height = 1, HotKeySpecifier = new System.Text.Rune(0xFFFF), Text = string.Empty };
            bar = new View { X = 0, Y = Pos.AnchorEnd(2), Width = Dim.Fill(), Height = 2 };
            // The status line: under the settings row and over the tabs, outside every tab, with rows only while the shown tab has something to say.
            statusRows = new View { X = 0, Y = SettingsRows, Width = Dim.Fill(), Height = 0, Visible = false };
            statusSpinner = Spinners.Create(0, 0);
            statusMark = Text(0, 0, string.Empty, Palette.White);
            statusMark.Width = 1;
            statusWords = [.. Enumerable.Range(0, StatusLayout.MostRows).Select(row => Text(StatusWordsAt, row, string.Empty, Palette.White))];
            Array.ForEach(statusWords, label => label.Width = Dim.Fill(StatusCloseRoom));
            statusClose = Text(0, 0, Wording.StatusClose, Palette.Blue);
            statusClose.Visible = false;
            statusClose.MouseEvent += (_, mouse) => CloseStatus(mouse);
            app.ToolTips?.SetToolTip(statusClose, () => ToolTips.View(Wording.StatusCloseTip));
            View[] statusParts = [statusSpinner, statusMark, .. statusWords, statusClose];
            statusRows.Add(statusParts);
            View[] views = [icon, .. settings, statusRows, tabs, counts, frameTitle, bar];
            Window.Add(views);

            Window.KeyDown += (_, key) => Active.OnKey(key);
            tabs.ValueChanged += (_, _) => OnTabClicked();
            Window.Initialized += (_, _) => Show(active);

            marks = new LayoutAndDrawMarks(context.Heartbeat, context.Draws);
            Window.SubViewLayout += (_, _) => marks.LayoutBegun();
            Window.SubViewsLaidOut += (_, _) => marks.LayoutEnded();
            Window.ClearingViewport += (_, _) => marks.DrawBegun();
            Window.DrawingSubViews += (_, _) => marks.DrawBegun();
            app.LayoutAndDrawComplete += PassEnded;

            StartRefreshing();
            sessions.Redraw();
            worktrees.Redraw();
            config.Redraw();
        }

        public Window Window { get; }

        public ConsoleExit Exit => new(new ConsoleState(sessions.State, worktrees.State, config.State, active), leaving);

        private ITabBody Active => BodyOf(active);

        private ITabBody BodyOf(ConsoleTab tab) => tab switch
        {
            ConsoleTab.Sessions => sessions,
            ConsoleTab.Worktrees => worktrees,
            ConsoleTab.Config => config,
        };

        /// <summary>Leaves at once, or, while any tab's action runs, only once the user chooses Quit; quitting ends every pool thread, so it would cut that action off part-way.</summary>
        public void Leave(ViewEffect effect)
        {
            if ((sessions.Running || worktrees.Running || config.Running) && !Confirm.Ask(app, screen.context.Diagnostics, DialogName.Quit, Wording.QuitWhileRunningTitle, Wording.QuitWhileRunningQuestion, [.. Wording.QuitWhileRunningButtons]))
            {
                return;
            }

            leaving = effect;
            app.RequestStop();
        }

        public void Switch(ISwitchesTab effect)
        {
            ConsoleState state = ConsoleView.Apply(new ConsoleState(sessions.State, worktrees.State, config.State, active), effect);

            Show(state.Active);
        }

        public RowDecision Consult(IConsultsSessions effect)
        {
            ConsoleState state = new(sessions.State, worktrees.State, config.State, active);

            return effect switch
            {
                OpenWorktreeSession open => ConsoleView.OpenSession(state, open),
                _ => throw new UnreachableException($"{effect.GetType().Name} consults the sessions but ConsoleScreen has no case for it; EffectRoutingShould guards this."),
            };
        }

        /// <summary>F5: the shown tab's refresh starts now, as its timer or a show would start it, unless one is already running; the worktrees scan reads every repository again.</summary>
        public void RefreshShown()
        {
            switch (active)
            {
                case ConsoleTab.Sessions:
                    ListSessions();
                    break;
                case ConsoleTab.Worktrees:
                    ScanWorktrees(LoadScope.Everything);
                    break;
                case ConsoleTab.Config:
                    ReadConfig();
                    break;
                default:
                    throw new UnreachableException();
            }
        }

        public void FrameChanged()
        {
            ShowSettings();
            ShowCounts(Wording.CountsLine(Active.Counts, Active.Loading));
            ShowFrameTitle(Active.FrameTitle);
            ShowBar(Active.Bar(screen.context.UpdateKnown()).FittedTo(ScreenWidth));
            Announce(screen.context.TakeAnnouncement());
            ShowStatus(Active.Status, Active.Running);
            Window.SetNeedsDraw();
        }

        public void StopTimers()
        {
            foreach (object timer in timers)
            {
                app.RemoveTimeout(timer);
            }

            timers.Clear();
        }

        /// <summary>Stops marking the application's passes, takes the tabs out of the strip and disposes them, then the window and the rest of its views.</summary>
        public void Dispose()
        {
            // Removing a tab selects the next in the strip; under the guard that is not taken as a click, which would show it and read its detail.
            binding = true;
            app.LayoutAndDrawComplete -= PassEnded;
            tabs.Remove(sessions.View);
            tabs.Remove(worktrees.View);
            tabs.Remove(config.View);
            sessions.Dispose();
            worktrees.Dispose();
            config.Dispose();
            Window.Dispose();
        }

        private int ScreenWidth => Window.Viewport.Width > 0 ? Window.Viewport.Width : app.Screen.Width;

        private void PassEnded(object? sender, EventArgs args) => marks.PassEnded();

        /// <summary>
        /// Shows a tab: selects it in the strip (ignoring the change event that raises), records it, rescans the worktrees
        /// each time their tab is shown unless a scan is already running (the start-up scan, when the tab is shown first),
        /// reads the setup each time the Config tab is shown (<see cref="ReadConfig"/>), and tells every tab which is shown
        /// so the hidden ones keep their spinners still.
        /// </summary>
        private void Show(ConsoleTab tab)
        {
            active = tab;
            binding = true;
            tabs.Value = BodyOf(tab).View;
            binding = false;
            if (tab != shownTab)
            {
                shownTab = tab;
                screen.context.Diagnostics.Record(new ViewShown(tab switch
                {
                    ConsoleTab.Sessions => ViewKind.Sessions,
                    ConsoleTab.Worktrees => ViewKind.Worktrees,
                    ConsoleTab.Config => ViewKind.Config,
                }));
            }

            if (tab == ConsoleTab.Worktrees)
            {
                ScanWorktrees(LoadScope.WhatChanged);
            }

            if (tab == ConsoleTab.Config)
            {
                ReadConfig();
            }

            sessions.Shown(tab == ConsoleTab.Sessions);
            worktrees.Shown(tab == ConsoleTab.Worktrees);
            config.Shown(tab == ConsoleTab.Config);
        }

        /// <summary>The setting rows at once the first time, so they never wait for the setup, which is read off the UI thread each time the tab is shown.</summary>
        private void ReadConfig()
        {
            if (!config.State.List.Loaded)
            {
                config.Reduce(new ConfigRowsLoaded(screen.settingRows()));
            }

            config.TriggerLoad(LoadScope.WhatChanged);
        }

        /// <summary>
        /// <c>Tabs</c> binds the arrow and paging keys to moving between tabs, so Up and Down switched tabs instead of moving
        /// the selection; without those bindings the keys reach the window and go to the active tab's reducer.
        /// </summary>
        private static void ReleaseNavigationKeys(params View[] views)
        {
            Terminal.Gui.Input.Key[] keys =
            [
                Terminal.Gui.Input.Key.CursorUp, Terminal.Gui.Input.Key.CursorDown, Terminal.Gui.Input.Key.CursorLeft, Terminal.Gui.Input.Key.CursorRight,
                Terminal.Gui.Input.Key.PageUp, Terminal.Gui.Input.Key.PageDown, Terminal.Gui.Input.Key.Home, Terminal.Gui.Input.Key.End,
            ];
            foreach (View view in views)
            {
                foreach (Terminal.Gui.Input.Key key in keys)
                {
                    view.KeyBindings.Remove(key);
                }
            }
        }

        /// <summary>A click on a tab's title selects it in the strip; the console follows as if the tab's key had been pressed.</summary>
        private void OnTabClicked()
        {
            if (binding)
            {
                return;
            }

            ConsoleTab clicked = Enum.GetValues<ConsoleTab>().First(tab => BodyOf(tab).View == tabs.Value);
            if (clicked != active)
            {
                Show(clicked);
            }
        }

        /// <summary>The icon shows where the terminal draws images, and the settings row starts after it; elsewhere it starts at the left edge.</summary>
        private void ShowSettings()
        {
            int indent = app.Driver?.SixelSupport is { IsSupported: true, Resolution: System.Drawing.Size cell } ? LogoIcon.Fit(icon, cell) : LogoIcon.Hide(icon);
            // The status line's mark lines up with the first letter of the settings row.
            settingsIndent = indent;
            statusRows.X = indent;
            // Read before the rows, so a version that arrives between the two is drawn on the next tick.
            drawnClaude = screen.context.ClaudeVersion();
            IReadOnlyList<IReadOnlyList<TextPart>> rows = screen.context.SettingsRows(ScreenWidth - indent);
            if (settings[0].X.Equals(Pos.Absolute(indent)) && rows.Count == shownSettings.Count && rows.Zip(shownSettings).All(pair => pair.First.SequenceEqual(pair.Second)))
            {
                return;
            }

            shownSettings = rows;
            for (int row = 0; row < settings.Length; row++)
            {
                settings[row].X = indent;
                Fill(settings[row], row < rows.Count ? rows[row] : []);
            }
        }

        /// <summary>The table's title at the right end of the tab titles' row, a cell from the edge; cut at its end with an ellipsis when it would reach the counts, and left out when not even that fits.</summary>
        private void ShowFrameTitle(TextPart title)
        {
            int countsEnd = HeaderSpan() + 2 + shownCounts.Sum(part => part.Text.Length);
            int room = Math.Max(ScreenWidth - 1 - (countsEnd + 2), 0);
            // Under two cells (an ellipsis and one character) the title is left out, so nothing is drawn over the counts.
            string text = room switch
            {
                < 2 => string.Empty,
                _ when title.Text.Length <= room => title.Text,
                _ => title.Text[..(room - 1)] + "…",
            };
            frameTitle.X = Math.Max(ScreenWidth - 1 - text.Length, 0);
            frameTitle.Width = text.Length;
            frameTitle.Text = text;
            frameTitle.SetScheme(Palette.Plain(Palette.ForTone(title.Tone)));
        }

        /// <summary>The counts line after the tab strip's titles (<see cref="Wording.CountsLine"/>), each part in its tone; rebuilt only when it changes.</summary>
        private void ShowCounts(IReadOnlyList<TextPart> parts)
        {
            if (parts.SequenceEqual(shownCounts))
            {
                return;
            }

            shownCounts = parts;
            Fill(counts, parts);
        }

        /// <summary>Replaces a row's labels with one per part, in its tone, each after the last.</summary>
        private static void Fill(View row, IReadOnlyList<TextPart> parts)
        {
            foreach (View removed in row.RemoveAll())
            {
                removed.Dispose();
            }

            int x = 0;
            foreach (TextPart part in parts)
            {
                row.Add(Text(x, 0, part.Text, Palette.ForTone(part.Tone)));
                x += part.Text.Length;
            }
        }

        /// <summary>The strip's width: each title with a border cell either side, adjacent tabs sharing one (measured with the spike of 30 October 2026); the titles never change, so neither does this.</summary>
        private int HeaderSpan() => sessions.View.Title.Length + worktrees.View.Title.Length + config.View.Title.Length + 4;

        /// <summary>
        /// The sessions are listed at once, and the worktrees scanned once at once, whichever tab is shown (the scan waits
        /// for the first sessions listing). After that one ticker, at the heartbeat's interval, asks each tab's schedule
        /// whether a refresh is due, on its timer or for a change a folder watch heard: the sessions' whether shown or not,
        /// the worktrees' timer only while their tab is shown but a change whether shown or not, so a hidden tab is current
        /// when shown. The schedules read the interval from the current settings at each ask, so a saved interval applies on
        /// the next tick. The heartbeat beats on its own timeout; Terminal.Gui keeps both running under a dialog too.
        /// </summary>
        private void StartRefreshing()
        {
            Every(Heartbeat.Interval, RefreshWhatIsDue);
            Every(Heartbeat.Interval, screen.context.Heartbeat.Beat);
            ListSessions();
            ScanWorktrees(LoadScope.WhatChanged);
        }

        private void RefreshWhatIsDue()
        {
            // A launch reports its steps on its own thread and asks nothing of this one, so the ticker draws a new step, at most a tick late, even under a dialog.
            LaunchStep step = screen.launchProgress.Latest;
            if (!step.Equals(drawnStep))
            {
                drawnStep = step;
                FrameChanged();
            }

            // Claude Code's version arrives on its own thread, however late, and the settings row is drawn only as the frame changes.
            if (!screen.context.ClaudeVersion().Equals(drawnClaude))
            {
                FrameChanged();
            }

            if (IsDue(sessions))
            {
                ListSessions();
            }

            if (Active == worktrees ? IsDue(worktrees) : IsDueForChange(worktrees.Refresh))
            {
                ScanWorktrees(LoadScope.WhatChanged);
            }
        }

        private static bool IsDue(ITabBody body) => body.Refresh is TabRefresh.Every every && every.Schedule.IsDue();

        private static bool IsDueForChange(TabRefresh refresh) => refresh is TabRefresh.Every every && every.Schedule.IsDueForChange();

        /// <summary>Tells the tab's schedule its refresh has started, from whatever cause, so the next timed one is a whole interval away.</summary>
        private static void Started(ITabBody body)
        {
            if (body.Refresh is TabRefresh.Every every)
            {
                every.Schedule.Started();
            }
        }

        private void Every(TimeSpan interval, Action tick)
        {
            object? timer = app.AddTimeout(interval, () =>
            {
                tick();
                return true;
            });
            if (timer is not null)
            {
                timers.Add(timer);
            }
        }

        /// <summary>
        /// Starts a sessions listing unless one is already running, reserved here on the UI thread as the scan is, so a slow
        /// or stuck listing is never joined by another child every tick. The reload after an action never reserves.
        /// </summary>
        private void ListSessions()
        {
            if (screen.listings.TryReserve())
            {
                Started(sessions);
                sessions.TriggerLoad(LoadScope.WhatChanged);
            }
        }

        /// <summary>
        /// Starts a worktrees scan unless one is already running: reserved here on the UI thread, so a show or a timer tick
        /// before the scan has started on its pool thread starts no second one. The start-up scan waits inside for the
        /// first sessions listing.
        /// </summary>
        private void ScanWorktrees(LoadScope scope)
        {
            if (screen.scans.TryReserve())
            {
                Started(worktrees);
                worktrees.TriggerLoad(scope);
            }
        }

        /// <summary>
        /// The shown tab's status line under the settings row: the spinner while its action runs, otherwise its tone's glyph,
        /// then the words in the tone's colour, wrapped onto at most three rows. While it shows, the tab strip, its counts and
        /// the table's title move down by its rows; the tabs keep their place above the key bar.
        /// </summary>
        private void ShowStatus(StatusMessage message, bool running)
        {
            int width = Math.Max(ScreenWidth - settingsIndent - StatusWordsAt - StatusCloseRoom, 1);
            // A launch's step replaces its plain working words; the message itself still owns the line.
            StatusMessage shownMessage = screen.launchProgress.Shown(message);
            string text = Wording.Describe(shownMessage);
            // By reference: a new message with the same words as the last is still a new message, with its own timer.
            bool newMessage = shownStatus is not StatusShown.Message shown || !ReferenceEquals(shown.Status, message);
            if (!newMessage && shownStatus is StatusShown.Message same && same.Running == running && same.Width == width && same.Words == text)
            {
                return;
            }

            shownStatus = new StatusShown.Message(message, running, width, Active, text);
            IReadOnlyList<string> lines = StatusLayout.Lines(text, width);
            StatusTone tone = running ? StatusTone.Working : Wording.ToneOf(shownMessage);
            TextPart mark = Wording.StatusMark(tone);
            // The glyph and the spinner share a cell; the glyph, drawn after it, would blank the spinner.
            statusSpinner.Show(running);
            statusMark.Visible = !running;
            statusMark.Text = mark.Text;
            statusMark.SetScheme(Palette.Plain(Palette.ForTone(mark.Tone)));
            Color words = Palette.ForTone(Wording.StatusWordsTone(tone));
            for (int row = 0; row < statusWords.Length; row++)
            {
                statusWords[row].Text = row < lines.Count ? lines[row] : string.Empty;
                statusWords[row].SetScheme(Palette.Plain(words));
            }

            ShowClose(message, running, lines);
            if (newMessage && !running && StatusLayout.ClearsBySelf(tone))
            {
                ClearLater(Active, message, StatusLayout.SuccessShownFor);
            }

            LayOutStatus(running ? Math.Max(lines.Count, 1) : lines.Count);
        }

        /// <summary>A newly found release, said once in the shown tab's status line the first time the frame is drawn after the update check found it.</summary>
        private void Announce(StatusMessage announcement)
        {
            if (announcement is not StatusMessage.Blank)
            {
                Active.ShowMessage(announcement);
            }
        }
        /// <summary>The close mark after the message's last word, on its last row; none while an action runs or when there is no message.</summary>
        private void ShowClose(StatusMessage message, bool running, IReadOnlyList<string> lines)
        {
            statusClose.Visible = lines.Count > 0 && StatusLayout.Closes(message, running);
            if (!statusClose.Visible)
            {
                return;
            }

            statusClose.X = StatusWordsAt + lines[^1].Length + 1;
            statusClose.Y = lines.Count - 1;
        }

        /// <summary>A click on the close mark clears the message it was drawn for, in the tab that showed it.</summary>
        private void CloseStatus(Terminal.Gui.Input.Mouse mouse)
        {
            if (!mouse.Flags.HasFlag(Terminal.Gui.Input.MouseFlags.LeftButtonClicked) || shownStatus is not StatusShown.Message shown)
            {
                return;
            }

            mouse.Handled = true;
            // The pointer has not moved, so the tooltip would stay, drawn over the tabs as they move up into the line's place.
            app.ToolTips?.Hide();
            shown.Owner.Reduce(new MessageDismissed(shown.Status));
        }

        /// <summary>Clears a success once its time is up, in the tab that showed it; a newer message there is left alone.</summary>
        private void ClearLater(ITabBody owner, StatusMessage message, TimeSpan after)
        {
            object? timer = null;
            timer = app.AddTimeout(after, () =>
            {
                if (timer is { } added)
                {
                    timers.Remove(added);
                }

                owner.Reduce(new MessageDismissed(message));
                return false;
            });
            if (timer is not null)
            {
                timers.Add(timer);
            }
        }

        /// <summary>Gives the status line its rows and moves the tab strip, its counts and the table's title down by them; nothing moves when the count is the same.</summary>
        private void LayOutStatus(int rows)
        {
            if (rows == shownStatusRows)
            {
                return;
            }

            shownStatusRows = rows;
            statusRows.Visible = rows > 0;
            statusRows.Height = rows;
            tabs.Y = StripTop + rows;
            counts.Y = TitleRow + rows;
            frameTitle.Y = TitleRow + rows;
            Window.SetNeedsLayout();
        }
        /// <summary>The two rows of the key bar: each item a blue key and a white word, both answering a click with the key and a hover with its tip; rebuilt only when the items change.</summary>
        private void ShowBar(KeyBar keys)
        {
            if (keys.First.SequenceEqual(shownBar.First) && keys.Second.SequenceEqual(shownBar.Second))
            {
                return;
            }

            shownBar = keys;
            foreach (View removed in bar.RemoveAll())
            {
                app.ToolTips?.RemoveToolTip(removed);
                removed.Dispose();
            }

            AddBarRow(keys.First, 0);
            AddBarRow(keys.Second, 1);
        }

        private void AddBarRow(IReadOnlyList<KeyBarItem> items, int row)
        {
            foreach (KeyBarItem item in items)
            {
                Label key = Text(item.X, row, item.Key, Palette.Blue);
                Label word = Text(item.X + item.Key.Length + 1, row, item.Word, Palette.White);
                Label[] pair = [key, word];
                foreach (Label label in pair)
                {
                    label.MouseEvent += (_, mouse) => Click(mouse, item);
                    app.ToolTips?.SetToolTip(label, () => ToolTips.View(item.Tip));
                }

                bar.Add(key, word);
            }
        }

        private void Click(Terminal.Gui.Input.Mouse mouse, KeyBarItem item)
        {
            if (!mouse.Flags.HasFlag(Terminal.Gui.Input.MouseFlags.LeftButtonClicked))
            {
                return;
            }

            mouse.Handled = true;
            Active.Press(item.Press);
        }

        /// <summary>A label that shows its text as written: no character is taken as a hotkey mark.</summary>
        private static Label Text(int x, int y, string text, Color colour)
        {
            Label label = new() { X = x, Y = y, Width = text.Length, Height = 1, HotKeySpecifier = new System.Text.Rune(0xFFFF), Text = text };
            label.SetScheme(Palette.Plain(colour));

            return label;
        }

        /// <summary>What the status line shows: nothing yet, or a message with whether its action runs, the width it was laid out at, the tab that showed it and the words shown for it, which a launch's steps change.</summary>
        private closed record StatusShown
        {
            public sealed record Nothing : StatusShown;

            /// <summary>A message shown, compared by reference: the same words again are still a new message.</summary>
            public sealed record Message(StatusMessage Status, bool Running, int Width, ITabBody Owner, string Words) : StatusShown;
        }
    }
}