using Source191.Cader.Application;
using Source191.Cader.Application.Actions;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Composition;
using System.CommandLine;

// Composition root, with the Composition folder: the process-wide start is here, each command's wiring in its own class.
// Everything is wiring; behaviour lives in the tested classes it assembles.
SharedParts parts = SharedParts.ForCurrentUser();
Terminal.Gui.App.Logging.Logger = new TerminalGuiBridge(parts.Log, typeof(Terminal.Gui.App.Logging));
CrashRecorder crashes = parts.Crashes;
AppDomain.CurrentDomain.UnhandledException += (_, unhandled) =>
{
    if (unhandled.ExceptionObject is Exception exception)
    {
        crashes.Record(exception);
    }
};
TaskScheduler.UnobservedTaskException += (_, unobserved) => crashes.RecordUnobserved(unobserved.Exception);

// Help, version and parse errors are System.CommandLine's and need neither Claude Code nor a terminal tab.
RootCommand root = CommandLine.Build(new CommandActions(
    cancellationToken => crashes.GuardAsync(() => LaunchParts.RunAsync(parts, Console.Error, launch => ConsoleComposition.RunAsync(parts, launch, cancellationToken))),
    (name, prompt, description, cancellationToken) => crashes.GuardAsync(() => LaunchParts.RunAsync(parts, Console.Error, launch => HereComposition.RunAsync(parts, launch, name, prompt, description, cancellationToken))),
    (request, cancellationToken) => TerminalSetupComposition.RunAsync(parts, request, cancellationToken),
    // Run by the shell inside a tab the console opened, before claude attach starts; the shell passes its own $PID.
    async (registrationId, processId, _) =>
    {
        await new TabClaimer(parts.Store, parts.ProcessRegistry).ClaimAsync(registrationId, processId);
        return 0;
    },
    // Run by the trust tab once Claude Code exits there, with the id of the draft the console saved before asking.
    (draft, cancellationToken) => crashes.GuardAsync(() => LaunchParts.RunAsync(parts, Console.Error, launch => HereComposition.RunDraftAsync(parts, launch, draft, cancellationToken)))));

return await CommandLine.InvokeAsync(root, args, Console.Out, Console.Error);