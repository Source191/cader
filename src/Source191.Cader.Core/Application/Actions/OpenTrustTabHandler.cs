using Source191.Cader.Application.Effects;
using Source191.Cader.Application.Views;
using Source191.Cader.Ports;

namespace Source191.Cader.Application.Actions;

/// <summary>Opens a Claude Code tab in a folder for its trust prompt; <see cref="TabScripts.Trust"/> says what it runs. It starts no session.</summary>
public sealed class OpenTrustTabHandler(IWindowsTerminal terminal, TabScripts scripts) : IEffectHandler<OpenTrustTab>
{
    public async Task<Outcome> HandleAsync(OpenTrustTab effect, CancellationToken cancellationToken)
    {
        await terminal.OpenTabAsync(scripts.Trust(effect.Folder, effect.Return), cancellationToken);

        return new OpenTrustTabOutcome(effect.Folder.Name, effect.Return);
    }
}