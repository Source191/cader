using Source191.Cader.Application.Effects;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Application.Actions;

/// <summary>
/// Opens a session in its own Windows Terminal tab and records the tab so its colour and liveness are known; when a
/// live tab already shows the session, switches to it instead.
/// </summary>
public sealed class OpenTabHandler(ITabRegistry tabs, IProcessRegistry processes, IWindowsTerminal terminal, TimeProvider clock, TabScripts scripts) : IEffectHandler<OpenTabForSession>
{
    private readonly TabColourSelection colours = new(TabPalette.Default);

    /// <summary>Whatever the row says of its tab (as of the last listing), the registry decides, so a tab opened since, or still being opened, is switched to.</summary>
    public async Task<Outcome> HandleAsync(OpenTabForSession effect, CancellationToken cancellationToken) => await SwitchToTabAsync(effect.Session, cancellationToken);

    /// <summary>Opens a tab for a listed session after forgetting any earlier tab registered for it, so that tab's colour is free again.</summary>
    public Task<OpenTabOutcome> OpenAsync(Session.Background session, CancellationToken cancellationToken) => OpenAsync(session, colours.Choose, cancellationToken);

    /// <summary>Opens a tab as above, in the preferred colour when no live tab uses it, such as a renamed session's old colour.</summary>
    public Task<OpenTabOutcome> OpenAsync(Session.Background session, TabColour preferred, CancellationToken cancellationToken) => OpenAsync(session, inUse => colours.Choose(inUse, preferred), cancellationToken);

    /// <summary>
    /// Opens the tab of a session the wizard has just started, from its job id alone, before any listing names its session:
    /// the registration is owned by the job until a listing hands it to the session. A new job has no earlier tab to forget.
    /// </summary>
    public async Task<OpenTabOutcome> OpenStartedAsync(JobId job, SessionName name, FolderPath directory, CancellationToken cancellationToken)
    {
        Attachable started = new(new TabOwner.ForJob(job), job, new ListedName.Named(name), directory);

        return await OpenAsync(started, await tabs.ReadTabsAsync(), earlier: [], colours.Choose, cancellationToken);
    }

    /// <summary>
    /// The colour a new session tab would get now, for a tab opened before its session has a job (the trust tab that will
    /// start one); no registration is written, so the colour is not held for it.
    /// </summary>
    public async Task<TabColour> ColourForNewTabAsync() => colours.Choose(ColoursInUse(await tabs.ReadTabsAsync(), clock.GetUtcNow())).Colour;

    private TabColour[] ColoursInUse(IReadOnlyList<TabRegistration> stored, DateTimeOffset now) =>
        [.. new TabRegistrations(stored).Live(now, processes).Select(registration => registration.Colour)];

    private async Task<OpenTabOutcome> OpenAsync(Session.Background session, Func<IReadOnlyList<TabColour>, ColourChoice> choose, CancellationToken cancellationToken)
    {
        IReadOnlyList<TabRegistration> stored = await tabs.ReadTabsAsync();
        Attachable listed = new(new TabOwner.ForSession(session.SessionId), session.JobId, session.Name, session.WorkingDirectory);

        return await OpenAsync(listed, stored, new TabRegistrations(stored).For(session), choose, cancellationToken);
    }

    private async Task<OpenTabOutcome> OpenAsync(Attachable target, IReadOnlyList<TabRegistration> stored, IReadOnlyList<TabRegistration> earlier, Func<IReadOnlyList<TabColour>, ColourChoice> choose, CancellationToken cancellationToken)
    {
        DateTimeOffset now = clock.GetUtcNow();
        foreach (TabRegistration registration in earlier)
        {
            await tabs.RemoveTabAsync(registration.Id);
        }

        ColourChoice colour = choose(ColoursInUse([.. stored.Except(earlier)], now));
        TabRegistration pending = TabRegistration.Pending(target.Owner, colour.Colour, now);
        await tabs.WriteTabAsync(pending);

        await terminal.OpenTabAsync(scripts.Attach(target.Job, target.Name, target.Directory, pending), cancellationToken);

        return new OpenTabOutcome.Opened(target.Name, colour.Colour.Name, colour.Reused);
    }

    /// <summary>
    /// When a registration for the session is live now (a pending one for its grace), select its tab in the Windows Terminal
    /// window that owns its shell (every window while it is still being claimed); otherwise forget it and open a new tab.
    /// </summary>
    private async Task<OpenTabOutcome> SwitchToTabAsync(Session.Background session, CancellationToken cancellationToken)
    {
        TabRegistration? registration = new TabRegistrations(await tabs.ReadTabsAsync()).For(session) is [TabRegistration first, ..] ? first : null;
        if (registration is null || !registration.IsLive(clock.GetUtcNow(), processes))
        {
            return await OpenAsync(session, cancellationToken);
        }

        bool found = await terminal.FocusTabAsync(registration.OwningTerminal(processes), Wording.Name(session.Name), cancellationToken);

        return found
            ? new OpenTabOutcome.SwitchedTo(session.Name)
            : new OpenTabOutcome.NotFound(session.Name);
    }

    /// <summary>What a tab needs to attach: who owns its registration, the job to attach to, and the tab's name and folder.</summary>
    private sealed record Attachable(TabOwner Owner, JobId Job, ListedName Name, FolderPath Directory);
}