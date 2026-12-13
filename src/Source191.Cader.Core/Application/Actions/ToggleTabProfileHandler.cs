using Source191.Cader.Application.Effects;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;

namespace Source191.Cader.Application.Actions;

/// <summary>Runs the PowerShell profile in session and trust tabs, or skips it, and saves the settings; the next tab follows.</summary>
public sealed class ToggleTabProfileHandler(CurrentSettings settings) : IEffectHandler<ToggleTabProfile>
{
    public async Task<Outcome> HandleAsync(ToggleTabProfile effect, CancellationToken cancellationToken)
    {
        Settings toggled = await settings.UpdateAsync(current => current.WithPowerShellProfile(!current.RunPowerShellProfile));

        return new ToggleTabProfileOutcome(toggled.RunPowerShellProfile);
    }
}
