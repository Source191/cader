using Source191.Cader.Application.Effects;
using Source191.Cader.Application.Views;

namespace Source191.Cader.Application.Actions;

/// <summary>Puts a setting, or every one, back to its default and saves, after any change already being saved, which it keeps but for what it resets.</summary>
public sealed class ResetSettingsHandler(CurrentSettings settings, SettingsReset reset) : IEffectHandler<ResetSettings>
{
    public async Task<Outcome> HandleAsync(ResetSettings effect, CancellationToken cancellationToken)
    {
        await settings.UpdateAsync(current => reset.Apply(current, effect.Target));

        return new ResetSettingsOutcome(effect.Target);
    }
}