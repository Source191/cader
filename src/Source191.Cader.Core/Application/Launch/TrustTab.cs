using Source191.Cader.Application.Diagnostics;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Application.Launch;

/// <summary>
/// Opens the wizard's trust tab: a plain Claude Code tab in the folder, for its trust prompt. The wizard never waits on it;
/// a tab Windows Terminal refuses answers false and is recorded as its exception's type alone, and the wizard stays as it was.
/// </summary>
public sealed class TrustTab(IWindowsTerminal terminal, TabScripts scripts, DiagnosticLog log)
{
    public Task<bool> OpenAsync(FolderPath folder) => Attempt.RunAsync(
        log,
        FailureSite.BackgroundTask,
        CodeName.For(typeof(WizardEffect.OpenTrustTab)),
        async () =>
        {
            await terminal.OpenTabAsync(scripts.Trust(folder), CancellationToken.None);
            return true;
        },
        failure => failure is TerminalException or IOException or System.ComponentModel.Win32Exception,
        _ => false);
}