namespace Source191.Cader.Application.Views;

/// <summary>Everything the setup rows show, read together; see <see cref="SetupFactsReader"/>.</summary>
public sealed record SetupFacts(SetupState ThisCopy, SetupState SettingsFile, SetupState ClaudeFolder, SetupState DiagnosticLogFile, SetupState TerminalProfiles, SetupState ClaudeBell, SetupState GitHubCli, SetupState AzureCli, SetupState LastUpdateCheck)
{
    /// <summary>The setup before it has been read: every piece still <see cref="SetupState.Reading"/>.</summary>
    public static readonly SetupFacts Reading = new(new SetupState.Reading(), new SetupState.Reading(), new SetupState.Reading(), new SetupState.Reading(), new SetupState.Reading(), new SetupState.Reading(), new SetupState.Reading(), new SetupState.Reading(), new SetupState.Reading());
}