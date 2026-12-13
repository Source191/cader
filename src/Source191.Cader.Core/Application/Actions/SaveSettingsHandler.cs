using Source191.Cader.Application.Effects;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Application.Actions;

/// <summary>Writes the setting the dialog settled on to config.json and makes the result the current settings.</summary>
public sealed class SaveSettingsHandler(CurrentSettings settings, FolderPath home) : IEffectHandler<SaveSettings>
{
    public async Task<Outcome> HandleAsync(SaveSettings effect, CancellationToken cancellationToken)
    {
        // Only the dialog's own setting, over what any toggle or reset being written when it opened has saved since.
        await settings.UpdateAsync(current => SettingsFile.From(Taking(effect.Scope, SettingsFile.ToConfig(effect.Settings), SettingsFile.ToConfig(current)), home));

        return new SaveSettingsOutcome();
    }

    /// <summary>The current config with the members the dialog's scope edits taken from the dialog's.</summary>
    private static UserConfig Taking(SettingsScope scope, UserConfig dialogs, UserConfig current) => scope switch
    {
        SettingsScope.Roots => current with { RepositoryRoots = dialogs.RepositoryRoots },
        SettingsScope.WorktreeRoot => current with { WorktreeRoot = dialogs.WorktreeRoot },
        SettingsScope.Editor => current with { Editor = dialogs.Editor },
        SettingsScope.Base => current with { DefaultBase = dialogs.DefaultBase },
        SettingsScope.Place => current with { DefaultPlace = dialogs.DefaultPlace },
        SettingsScope.BeforeBranching => current with { BeforeBranching = dialogs.BeforeBranching },
        SettingsScope.SessionsRefresh => current with { SessionsRefreshSeconds = dialogs.SessionsRefreshSeconds },
        SettingsScope.WorktreesRefresh => current with { WorktreesRefreshSeconds = dialogs.WorktreesRefreshSeconds },
    };
}