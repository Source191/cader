using Source191.Cader.Application.Effects;
using Source191.Cader.Application.Views;

namespace Source191.Cader.Application.Actions;

/// <summary>Stub.</summary>
public sealed class ToggleTabProfileHandler(CurrentSettings settings) : IEffectHandler<ToggleTabProfile>
{
    public Task<Outcome> HandleAsync(ToggleTabProfile effect, CancellationToken cancellationToken) => Task.FromResult<Outcome>(new ToggleTabProfileOutcome(settings.Value.RunPowerShellProfile));
}
