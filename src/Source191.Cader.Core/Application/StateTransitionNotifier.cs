using Source191.Cader.Application.Views;
using Source191.Cader.Domain;

namespace Source191.Cader.Application;

/// <summary>
/// Rings the terminal bell when a background session starts waiting for input between two refreshes, so Windows
/// Terminal flags the console's tab. Claude Code's own terminal-bell channel covers the tab a session is attached in.
/// </summary>
public sealed class StateTransitionNotifier(TextWriter terminal)
{
    public void Observe(IReadOnlyList<SessionRow> previous, IReadOnlyList<SessionRow> current)
    {
        // With no previous rows, the first refresh, nothing is found, so no bell rings. Two rows can share an id; one
        // already waiting before means nothing started waiting, so a pair never rings on every refresh.
        ILookup<SessionId, DisplayStateKind> before = previous.ToLookup(row => row.Session.SessionId, row => row.Session.State.Kind);
        bool someoneStartedWaiting = current
            .Where(row => row.Session is Session.Background { State.Kind: DisplayStateKind.NeedsInput })
            .Any(row => before[row.Session.SessionId].Any() && !before[row.Session.SessionId].Contains(DisplayStateKind.NeedsInput));
        if (someoneStartedWaiting)
        {
            terminal.Write('\a');
        }
    }
}