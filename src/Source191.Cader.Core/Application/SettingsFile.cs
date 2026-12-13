using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Application;

/// <summary>
/// Between config.json's record and <see cref="Settings"/>: whatever the file leaves out, or holds in a form the console
/// cannot use, reads as its default. A saved file leaves out each setting with a constant default while it has it, so a later
/// version's default reaches everyone who never chose another; the roots, the worktree root, the editor and the PowerShell profile
/// are always named, the last because its absence means only that no version with it has decided it yet.
/// </summary>
public static class SettingsFile
{
    public static Settings From(UserConfig config, FolderPath home)
    {
        IReadOnlyList<FolderPath> roots = [.. (config.RepositoryRoots ?? []).Parsed<FolderPath>()];
        WorktreeRootChoice worktreeRoot = FolderPath.TryParse(config.WorktreeRoot, out FolderPath? parsed) ? new WorktreeRootChoice.At(parsed) : new WorktreeRootChoice.BesideFirstRoot();

        return Settings.Resolve(
            roots,
            worktreeRoot,
            Editor(config.Editor),
            DefinedOr(config.DefaultBase, Settings.BaseWhenUnset),
            home,
            config.CheckForUpdates ?? Settings.ChecksForUpdatesWhenUnset,
            DefinedOr(config.DefaultPlace, Settings.PlaceWhenUnset),
            config.DiagnosticLog ?? Settings.DiagnosticLogWhenUnset,
            DefinedOr(config.BeforeBranching, Settings.BeforeBranchingWhenUnset),
            IntervalOr(config.SessionsRefreshSeconds, RefreshTimes.Sessions),
            IntervalOr(config.WorktreesRefreshSeconds, RefreshTimes.Worktrees))
            .WithPowerShellProfile(config.RunPowerShellProfile ?? Settings.RunsPowerShellProfileWhenUnset);
    }

    public static UserConfig ToConfig(Settings settings)
    {
        EditorChoice editor = settings.Editor;
        EditorSetting setting = editor.Preset == EditorPreset.Custom
            ? new EditorSetting(editor.Preset.ToString(), editor.Executable, editor.Arguments)
            : new EditorSetting(editor.Preset.ToString(), Executable: null, Arguments: null);

        return new UserConfig(
            [.. settings.RepositoryRoots.Select(root => root.Value)],
            Chosen(settings.DefaultBase, Settings.BaseWhenUnset),
            settings.WorktreeRoot.Value,
            setting,
            Chosen(settings.CheckForUpdates, Settings.ChecksForUpdatesWhenUnset),
            Chosen(settings.DefaultPlace, Settings.PlaceWhenUnset),
            Chosen(settings.DiagnosticLog, Settings.DiagnosticLogWhenUnset),
            Chosen(settings.BeforeBranching, Settings.BeforeBranchingWhenUnset),
            Chosen(settings.SessionsRefresh.Seconds, RefreshTimes.Sessions.Seconds),
            Chosen(settings.WorktreesRefresh.Seconds, RefreshTimes.Worktrees.Seconds),
            settings.RunPowerShellProfile);
    }

    /// <summary>The value to write: none while it is the default.</summary>
    private static T? Chosen<T>(T value, T whenUnset)
        where T : struct => EqualityComparer<T>.Default.Equals(value, whenUnset) ? null : value;

    private static TEnum DefinedOr<TEnum>(TEnum? value, TEnum fallback)
        where TEnum : struct, Enum => value is TEnum named && Enum.IsDefined(named) ? named : fallback;

    private static RefreshInterval IntervalOr(int? seconds, RefreshInterval fallback) => RefreshInterval.TryFrom(seconds, out RefreshInterval? interval) ? interval : fallback;

    private static EditorChoice Editor(EditorSetting? setting)
    {
        EditorPreset? preset = Enum.TryParse(setting?.Preset, ignoreCase: true, out EditorPreset parsed) && Enum.IsDefined(parsed) ? parsed : null;

        return EditorChoice.FromFile(preset, setting?.Executable, setting?.Arguments);
    }
}