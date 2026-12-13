using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using System.Diagnostics;

namespace Source191.Cader.Application;

/// <summary>Settings put back to the defaults a missing config.json gives in this home folder.</summary>
public sealed class SettingsReset(FolderPath home)
{
    private static readonly ResetTarget[] Each = [.. Enum.GetValues<ResetTarget>().Where(target => target is not ResetTarget.Everything)];

    /// <summary>The settings with the target at its default; the rest, and any other target's value, as they are.</summary>
    public Settings Apply(Settings settings, ResetTarget target)
    {
        UserConfig config = SettingsFile.ToConfig(settings);

        return SettingsFile.From(Without(config, target), home);
    }

    /// <summary>What to ask before resetting, or that there is nothing to reset.</summary>
    public ResetDecision Decide(Settings settings, ResetTarget target)
    {
        Settings after = Apply(settings, target);
        ResetTarget[] changed = [.. Each.Where(each => Differs(each, settings, after))];

        return changed.Length == 0 ? new ResetDecision.AlreadyDefault(target) : new ResetDecision.Ask(target, changed, settings, after);
    }

    /// <summary>Asked only for the settings one by one (<see cref="Each"/>), never for everything at once.</summary>
    private static bool Differs(ResetTarget target, Settings one, Settings other) => target switch
    {
        ResetTarget.RepositoryRoots => !one.RepositoryRoots.SequenceEqual(other.RepositoryRoots),
        ResetTarget.WorktreeRoot => !one.WorktreeRoot.Equals(other.WorktreeRoot),
        ResetTarget.OpenFolderWith => !one.Editor.Equals(other.Editor),
        ResetTarget.DefaultBase => one.DefaultBase != other.DefaultBase,
        ResetTarget.BeforeBranching => one.BeforeBranching != other.BeforeBranching,
        ResetTarget.DefaultPlace => one.DefaultPlace != other.DefaultPlace,
        ResetTarget.PowerShellProfile => one.RunPowerShellProfile != other.RunPowerShellProfile,
        ResetTarget.SessionsRefresh => one.SessionsRefresh != other.SessionsRefresh,
        ResetTarget.WorktreesRefresh => one.WorktreesRefresh != other.WorktreesRefresh,
        ResetTarget.CheckForUpdates => one.CheckForUpdates != other.CheckForUpdates,
        ResetTarget.DiagnosticLog => one.DiagnosticLog != other.DiagnosticLog,
        ResetTarget.Everything => throw new UnreachableException(),
    };

    private static UserConfig Without(UserConfig config, ResetTarget target) => target switch
    {
        ResetTarget.RepositoryRoots => config with { RepositoryRoots = null },
        ResetTarget.WorktreeRoot => config with { WorktreeRoot = null },
        ResetTarget.OpenFolderWith => config with { Editor = null },
        ResetTarget.DefaultBase => config with { DefaultBase = null },
        ResetTarget.BeforeBranching => config with { BeforeBranching = null },
        ResetTarget.DefaultPlace => config with { DefaultPlace = null },
        ResetTarget.PowerShellProfile => config with { RunPowerShellProfile = null },
        ResetTarget.SessionsRefresh => config with { SessionsRefreshSeconds = null },
        ResetTarget.WorktreesRefresh => config with { WorktreesRefreshSeconds = null },
        ResetTarget.CheckForUpdates => config with { CheckForUpdates = null },
        ResetTarget.DiagnosticLog => config with { DiagnosticLog = null },
        ResetTarget.Everything => UserConfig.Missing,
    };
}