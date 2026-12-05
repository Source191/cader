using Source191.Cader.Application.Effects;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Application.Actions;

/// <summary>
/// The CLI cannot rename a background session, and resuming one with flags starts a copy, so the job is removed
/// (its transcript stays on disc) and resumed by session id under the new name: same session, new label. If the
/// resume fails the job is resumed under the old name so the session is not left unsupervised. A session tab showing
/// the session is closed once the job is removed, and reopened under the new name in its old colour after the resume.
/// </summary>
public sealed class RenameSessionHandler(IClaudeCli claude, ITranscripts transcripts, ITabRegistry registrations, SessionTabs tabs, OpenTabHandler openTab) : IEffectHandler<RenameSession>
{
    public async Task<Outcome> HandleAsync(RenameSession effect, CancellationToken cancellationToken)
    {
        Session.Background session = effect.Session;
        SessionName newName = effect.NewName;
        if (!transcripts.HasMessages(session.SessionId))
        {
            return new RenameSessionOutcome.NoMessages(session.Name);
        }

        TabRegistration? earlier = new TabRegistrations(await registrations.ReadTabsAsync()).For(session) is [TabRegistration first, ..] ? first : null;
        try
        {
            await claude.RemoveAsync(session.JobId, cancellationToken);
        }
        catch (ClaudeCliException refusal)
        {
            return new RenameSessionOutcome.NotRemoved(session.Name, refusal.Message);
        }

        bool tabClosed = await tabs.CloseAsync(session) == TabClosure.Closed;
        ResumeResult renamed = await claude.ResumeBackgroundAsync(session.SessionId, session.WorkingDirectory, new ListedName.Named(newName), cancellationToken);
        if (renamed is ResumeResult.Continued)
        {
            return tabClosed ? await ReopenTabAsync(session, newName, earlier, cancellationToken) : new RenameSessionOutcome.Renamed(session.Name, newName, TabMoved: false);
        }

        ResumeResult restored = await claude.ResumeBackgroundAsync(session.SessionId, session.WorkingDirectory, session.Name, cancellationToken);

        return restored is ResumeResult.Continued
            ? new RenameSessionOutcome.Restored(session.Name, renamed.Message, tabClosed)
            : new RenameSessionOutcome.Unsupervised(session.Name, renamed.Message, session.SessionId, restored.Message);
    }

    /// <summary>The rename is done before the tab reopens, so a refused tab is reported with it rather than as a failed rename.</summary>
    private async Task<RenameSessionOutcome> ReopenTabAsync(Session.Background session, SessionName newName, TabRegistration? earlier, CancellationToken cancellationToken)
    {
        Session.Background renamedSession = session with { Name = new ListedName.Named(newName) };
        try
        {
            await (earlier is null ? openTab.OpenAsync(renamedSession, cancellationToken) : openTab.OpenAsync(renamedSession, earlier.Colour, cancellationToken));

            return new RenameSessionOutcome.Renamed(session.Name, newName, TabMoved: true);
        }
        catch (TerminalException)
        {
            return new RenameSessionOutcome.RenamedWithoutItsTab(session.Name, newName);
        }
    }
}