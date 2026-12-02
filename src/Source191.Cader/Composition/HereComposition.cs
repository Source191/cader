using Source191.Cader.Adapters.Claude;
using Source191.Cader.Adapters.Terminal;
using Source191.Cader.Application;
using Source191.Cader.Application.Actions;
using Source191.Cader.Application.Launch;
using Source191.Cader.Domain;

namespace Source191.Cader.Composition;

/// <summary><c>cader here</c> and <c>start-draft</c>: start a session in a folder and attach this terminal to it.</summary>
internal static class HereComposition
{
    public static async Task<int> RunAsync(SharedParts parts, LaunchParts launch, HereName name, string prompt, string description, CancellationToken cancellationToken)
    {
        HereCommandRunner runner = await RunnerAsync(parts, launch);

        return await runner.RunAsync(Directory.GetCurrentDirectory(), name, prompt, description, cancellationToken);
    }

    /// <summary>Run by the trust tab once Claude Code exits there, with the id of the draft the console saved.</summary>
    public static async Task<int> RunDraftAsync(SharedParts parts, LaunchParts launch, string draft, CancellationToken cancellationToken)
    {
        HereCommandRunner runner = await RunnerAsync(parts, launch);

        return await runner.RunDraftAsync(draft, cancellationToken);
    }

    private static async Task<HereCommandRunner> RunnerAsync(SharedParts parts, LaunchParts launch)
    {
        ClaudeCli claude = launch.Claude;
        // The settings are read once, so the Diagnostic log setting decides whether this run is written to the log file; a change made in a console
        // meanwhile applies to the next run, as the two processes share no memory.
        CurrentSettings settings = await CurrentSettings.LoadAsync(parts.Store, FolderPath.From(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)));
        parts.LogSwitch.PointAt(() => settings.Value.DiagnosticLog);
        // here does not ask Claude Code for its version, so as not to slow the attach down.
        parts.StartFacts().Record(new ClaudeVersionReport.NotRead());
        TerminalConsole hereConsole = new(Console.Out, Wording.TabTitle);

        return new HereCommandRunner(launch.Launches, launch.Drafts, new TerminalEffects(claude, hereConsole), hereConsole, Console.Out, Console.Error);
    }
}
