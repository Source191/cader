using Source191.Cader.Application;
using Source191.Cader.Application.Detail;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Domain;
using System.Diagnostics;
using Terminal.Gui.App;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;

namespace Source191.Cader.Tui;

/// <summary>
/// A tab's detail pane under its table and the lifecycle of what it shows: the selected row's detail is asked for while the tab
/// is shown (a hidden tab draws nothing of its own, or it lands on top of the shown one), once the selection has rested on a row
/// (a timeout on the UI thread, removed when the selection moves again, the tab is hidden or disposed) or at once for every
/// refresh, one read at a time as <see cref="DetailRequests"/> answers, read off the UI thread and shown there unless another
/// row is selected by then. A tab with no pane has the <see cref="None"/> reader, which does nothing; the pane's has
/// its source, the order of its requests and the token that drops a read still running when the tab is disposed, the only
/// thing that stops one.
/// </summary>
internal abstract class DetailReader<TRow>
{
    private DetailReader()
    {
    }

    /// <summary>What the key of the row last asked for equals when no row is: no row's key equals it.</summary>
    public abstract object Current { get; }

    /// <summary>The views the tab adds to its own: the pane, or none.</summary>
    public abstract IReadOnlyList<View> Views { get; }

    /// <summary>
    /// Asks for the selected row's detail while the tab is shown: when the selection moved, or for every refresh; an empty table
    /// empties the pane.
    /// </summary>
    public abstract void AskFor(TRow? selected, bool shown, bool refreshed);

    /// <summary>A tab shown again reads its selected row's detail afresh.</summary>
    public abstract void AskAgain();

    /// <summary>Drops a read still running; the tab calls it before it disposes its view.</summary>
    public abstract void Release();

    /// <summary>The reader for a tab's detail: the pane under the table (which then stops short of it), or none.</summary>
    public static DetailReader<TRow> For(TableDetail<TRow> detail, TableView table, IApplication app, DiagnosticLog log, Heartbeat heartbeat, ITabHost host) => detail switch
    {
        TableDetail<TRow>.Pane pane => new Reading(pane.Source, table, app, log, heartbeat, host),
        TableDetail<TRow>.None => new None(),
    };

    /// <summary>No pane: nothing is added under the table, which fills the tab.</summary>
    private sealed class None : DetailReader<TRow>
    {
        private readonly object nothing = new();

        public override object Current => nothing;

        public override IReadOnlyList<View> Views => [];

        public override void AskFor(TRow? selected, bool shown, bool refreshed)
        {
        }

        public override void AskAgain()
        {
        }

        public override void Release()
        {
        }
    }

    private sealed class Reading : DetailReader<TRow>, IDisposable
    {
        private readonly IDetailSource<TRow> source;
        private readonly IApplication app;
        private readonly DiagnosticLog log;
        private readonly Heartbeat heartbeat;
        private readonly ITabHost host;
        private readonly DetailPane pane;
        private readonly DetailRequests requests = new();
        private readonly CancellationTokenSource lifetime = new();

        /// <summary>What <see cref="key"/> holds when the next redraw must ask for the selected row's detail again; no row's key equals it.</summary>
        private readonly object askAgain = new();

        /// <summary>The key of the row whose detail was last asked for, or <see cref="askAgain"/>.</summary>
        private object key;

        /// <summary>The selected row as last handed in, or none.</summary>
        private TRow? selectedRow;

        /// <summary>The timeout that ends the selection's rest, or none.</summary>
        private object? resting;

        public Reading(IDetailSource<TRow> source, TableView table, IApplication app, DiagnosticLog log, Heartbeat heartbeat, ITabHost host)
        {
            this.source = source;
            this.app = app;
            this.log = log;
            this.heartbeat = heartbeat;
            this.host = host;
            key = askAgain;
            pane = new DetailPane(source.Rows);
            pane.Y = Pos.AnchorEnd(pane.Rows);
            table.Height = Dim.Fill(pane.Rows);
        }

        public override object Current => key;

        public override IReadOnlyList<View> Views => [pane];

        public override void AskAgain() => key = askAgain;

        public override void AskFor(TRow? selected, bool shown, bool refreshed)
        {
            if (!shown)
            {
                StopResting();
                requests.Hidden();
                return;
            }

            if (selected is not TRow row)
            {
                StopResting();
                selectedRow = default;
                requests.Cleared();
                key = askAgain;
                pane.Show(DetailContent.Empty);
                return;
            }

            // The newest copy of the selected row, which a held request or a rest reads when it starts.
            selectedRow = row;
            object asked = source.KeyOf(row);
            if (!refreshed && Equals(asked, key))
            {
                return;
            }

            // A refresh, the tab shown again or the first row after none reads at once; the selection moving on waits for it to rest.
            bool atOnce = refreshed || ReferenceEquals(key, askAgain);
            key = asked;
            Follow(atOnce ? requests.Ask(asked) : requests.Moved(asked));
        }

        public override void Release() => Dispose();

        public void Dispose()
        {
            StopResting();
            lifetime.Cancel();
            lifetime.Dispose();
        }

        /// <summary>Starts what the requests answer: a read of the selected row now, or nothing yet.</summary>
        private void Follow(DetailStep step)
        {
            switch (step)
            {
                case DetailStep.Start start when selectedRow is TRow row:
                    Read(row, start.Request);
                    break;
                case DetailStep.Rest rest:
                    RestThen(rest.Ticket);
                    break;
                case DetailStep.Start:
                case DetailStep.Wait:
                    break;
                default:
                    throw new UnreachableException();
            }
        }

        /// <summary>Hands the rest back to the requests once the selection has rested, on the UI thread, in place of a rest still waiting.</summary>
        private void RestThen(object ticket)
        {
            StopResting();
            resting = app.AddTimeout(RefreshTimes.DetailRest, () =>
            {
                resting = null;
                if (!lifetime.IsCancellationRequested)
                {
                    Follow(requests.Rested(ticket));
                }

                return false;
            });
        }

        private void StopResting()
        {
            if (resting is { } timer)
            {
                app.RemoveTimeout(timer);
                resting = null;
            }
        }

        /// <summary>
        /// Reads one request's detail off the UI thread and shows it there, unless another row is selected by then;
        /// its end, answered or not, starts the request held meanwhile.
        /// </summary>
        private void Read(TRow row, DetailRequest request)
        {
            CancellationToken token = lifetime.Token;
            Task.Run(async () =>
            {
                DetailAnswer read = await Attempt.RunAsync<DetailAnswer>(log, FailureSite.Load, CodeName.For(typeof(DetailContent)), () => ReadAsync(row, token), _ => new DetailAnswer.Dropped());
                if (token.IsCancellationRequested)
                {
                    return;
                }

                app.Invoke(() => heartbeat.Mark(CodeName.For(typeof(DetailContent)), () => Ended(request, read)));
            }, token);
        }

        private void Ended(DetailRequest request, DetailAnswer read)
        {
            if (lifetime.IsCancellationRequested)
            {
                return;
            }

            if (read is DetailAnswer.Show { Content: DetailContent content })
            {
                Show(request, content);
            }

            Follow(requests.Ended());
        }

        /// <summary>The row's detail as read, or dropped when the tab was disposed while it was being read.</summary>
        private async Task<DetailAnswer> ReadAsync(TRow row, CancellationToken token)
        {
            try
            {
                return new DetailAnswer.Show(await source.ReadAsync(row, token));
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                return new DetailAnswer.Dropped();
            }
        }

        private void Show(DetailRequest request, DetailContent content)
        {
            if (requests.Accept(request, content) is not DetailAnswer.Show shown)
            {
                return;
            }

            pane.Show(shown.Content);
            pane.SuperView?.SetNeedsDraw();
            host.FrameChanged();
        }
    }
}