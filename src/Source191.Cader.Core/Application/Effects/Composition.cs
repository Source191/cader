using Source191.Cader.Application.Actions;
using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Application.Launch;

namespace Source191.Cader.Application.Effects;

/// <summary>
/// Every background effect's handler, registered in one place: the tool's <c>ConsoleComposition</c> builds the real dispatcher here and
/// <c>EffectDispatcherShould</c> checks that no effect a reducer can produce is missing.
/// </summary>
public static class Composition
{
    public static EffectDispatcher Handlers(EffectPorts ports, LaunchService launches, LaunchProgress progress, LaunchHold hold, TabScripts scripts, CurrentSettings settings, AccountCatalogue accounts, OwnProcess own, DiagnosticLog log, string diagnosticLogFile, WorktreeRemover remover)
    {
        OpenTabHandler tabs = new(ports.Tabs, ports.Processes, ports.Terminal, ports.Clock, scripts);
        SessionTabs sessionTabs = new(ports.Tabs, ports.Processes);
        EditorLauncher editor = new(ports.Editors, ports.Desktop, ports.Folders, settings);

        return new EffectDispatcher(log, ports.Clock)
            .Register(tabs)
            .Register(new StopSessionHandler(ports.Claude, sessionTabs))
            .Register(new AdoptSessionHandler(ports.Claude, ports.Processes, ports.Transcripts))
            .Register(new RenameSessionHandler(ports.Claude, ports.Transcripts, ports.Tabs, sessionTabs, tabs))
            .Register(new DescribeSessionHandler(ports.Descriptions, ports.Clock))
            .Register(new CloseEmptyTerminalsHandler(ports.Processes, ports.Transcripts))
            .Register(new ResumeSessionsHandler(ports.Claude, ports.Transcripts, tabs))
            .Register(new DeleteBranchHandler(ports.Git))
            .Register(new TidyUpHandler(ports.Claude, ports.Git, ports.CreatedWorktrees, ports.Descriptions, sessionTabs, new RemoveWorktreeHandler(ports.CreatedWorktrees, ports.Folders, remover), remover, log))
            .Register(new PruneRepositoryHandler(ports.Git))
            .Register(new OpenShellHandler(ports.Terminal))
            .Register(new OpenTrustTabHandler(ports.Terminal, scripts))
            .Register(new StartSessionHandler(launches, tabs, progress, hold))
            .Register(new CopyFolderPathHandler(ports.Clipboard))
            .Register(new OpenProblemReportHandler(ports.Desktop, ports.CrashFile))
            .Register(new CopyProblemReportHandler(ports.Clipboard))
            .Register(new OpenSolutionHandler(ports.Desktop))
            .Register(new OpenPullRequestHandler(ports.Desktop))
            .Register(new OpenInEditorHandler(editor, ports.Folders))
            .Register(new OpenFileInEditorHandler(editor, ports.Folders))
            .Register(new SaveSettingsHandler(settings, own.Home))
            .Register(new ResetSettingsHandler(settings, new SettingsReset(own.Home)))
            .Register(new ToggleUpdateCheckHandler(settings))
            .Register(new RenameAccountHandler(accounts))
            .Register(new ToggleDiagnosticLogHandler(settings, diagnosticLogFile))
            .Register(new ToggleTabProfileHandler(settings))
            .Register(new ClearDiagnosticLogHandler(ports.LogFiles, log))
            .Register(new StartUpdateHandler(ports.Terminal, ports.Desktop, ports.Folders, ports.LastRun, scripts, own));
    }
}