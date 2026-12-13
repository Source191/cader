using Source191.Cader.Domain;
using Source191.Cader.Ports;
using System.Diagnostics.CodeAnalysis;
using static Source191.Cader.Application.Views.ViewUpdate<Source191.Cader.Application.Views.ConfigViewState>;

namespace Source191.Cader.Application.Views;

/// <summary>The Config tab as a pure function of state and input, as <see cref="WorktreesView"/> is for its tab.</summary>
public static class ConfigView
{
    public static ViewUpdate<ConfigViewState> Reduce(ConfigViewState state, ViewInput input)
    {
        return input switch
        {
            ConfigRowsLoaded loaded => Unchanged(state with { List = state.List.Load(loaded.Rows), Banner = new LoadBanner.None() }),
            LoadFailed failed => Unchanged(state with { Banner = new LoadBanner.Failed(failed.Message) }),
            MessageDismissed dismissed when ReferenceEquals(state.Message, dismissed.Message) => Unchanged(state with { Message = StatusMessage.None }),
            MessageDismissed => Unchanged(state),
            UpdateTabOpened => Effect(state, new Quit()),
            AccountLabelConfirmed confirmed => RenameAccountWith(state, confirmed),
            AccountLabelCancelled => Unchanged(state with { Message = new StatusMessage.RenameCancelled() }),
            KeyPressed pressed when RefreshKeys.TryFor(pressed.Key, out ViewEffect? refresh) => Effect(state, refresh),
            KeyPressed pressed when state.List.FilterEditing => Unchanged(state with { List = state.List.EditFilter(pressed.Key), Message = StatusMessage.None }),
            KeyPressed pressed => Act(state, pressed.Key),
            _ => Unchanged(state),
        };
    }

    /// <summary>Whether the row's value is a path (a root, the worktree root, a setup file), and the path when it is.</summary>
    public static bool TryPathOf(ConfigRow row, [MaybeNullWhen(false)] out string path)
    {
        path = row switch
        {
            ConfigRow.RepositoryRoot root => root.Path.Value,
            ConfigRow.WorktreeRoot worktreeRoot => worktreeRoot.Path.Value,
            ConfigRow.Setup { State: SetupState.At at } => at.Path,
            ConfigRow.Setup { State: SetupState.ThisCopy copy } => copy.Program.Value,
            ConfigRow.Setup { State: SetupState.Folder folder } => folder.Claude.Folder.Value,
            ConfigRow.Setup { State: SetupState.HiddenByTerminal hidden } => hidden.Path,
            ConfigRow.Setup { State: SetupState.LogFile file } => file.Files.Current.Path,
            ConfigRow.Setup { State: SetupState.LogOff off } => off.Files.Current.Path,
            ConfigRow.Setup { State: SetupState.OlderLog older } => older.Files.Older.Path,
            _ => null,
        };

        return path is not null;
    }

    /// <summary>A typed label checked by the label rules, then against every other remembered account's label in any case.</summary>
    private static ViewUpdate<ConfigViewState> RenameAccountWith(ConfigViewState state, AccountLabelConfirmed confirmed)
    {
        IEnumerable<AccountLabel> others = state.List.Rows
            .OfType<ConfigRow.Account>()
            .Select(row => row.Known.Account)
            .Where(account => account.Organisation != confirmed.Account.Organisation)
            .Select(account => account.Label);

        return AccountLabel.Validate(confirmed.Label) switch
        {
            AccountLabelValidation.Valid valid when AccountLabels.IsTaken(others, valid.Label) => Unchanged(state with { Message = new StatusMessage.InvalidAccountLabel(AccountLabelProblem.Taken) }),
            AccountLabelValidation.Valid valid => Effect(state with { Message = StatusMessage.None }, new RenameAccount(confirmed.Account, valid.Label)),
            AccountLabelValidation.Refused refused => Unchanged(state with { Message = new StatusMessage.InvalidAccountLabel(refused.Problem) }),
        };
    }

    private static ViewUpdate<ConfigViewState> Act(ConfigViewState state, Key key)
    {
        return key switch
        {
            // Moving on or filtering clears the last message; what the selected row is for is only its tooltip.
            { Name: KeyName.Up } => Unchanged(state with { List = state.List.Move(-1), Message = StatusMessage.None }),
            { Name: KeyName.Down } => Unchanged(state with { List = state.List.Move(+1), Message = StatusMessage.None }),
            { Name: KeyName.Escape } when state.List.Filter.Text.Length > 0 => Unchanged(state with { List = state.List.ClearFilter(), Message = StatusMessage.None }),
            { Name: KeyName.Escape } => Effect(state, new SelectTab(ConsoleTab.Sessions)),
            { Name: KeyName.Enter } => RowAction(state, Enter),
            { Name: KeyName.Character, Character: '/' } => Unchanged(state with { List = state.List.StartFilter(), Message = StatusMessage.None }),
            { Name: KeyName.Character, Character: 'c' } => RowAction(state, row => WithPath(row, path => new CopyFolderPath(FolderPath.From(path)))),
            { Name: KeyName.Character, Character: 'f' } => RowAction(state, row => WithPath(row, path => OpenEffect(row, path))),
            { Name: KeyName.Character, Character: 'd' } => RowAction(state, ClearLog),
            { Name: KeyName.Character, Character: 'r' } => RowAction(state, Reset),
            { Name: KeyName.Character, Character: 'R' } => Effect(state with { Message = StatusMessage.None }, new AskToReset(ResetTarget.Everything)),
            _ when SharedKeys.TryFor(key, out ViewEffect? shared) => Effect(state, shared),
            _ when TabKeys.TryFor(key, out ViewEffect? tab) => Effect(state, tab),
            _ => Unchanged(state),
        };
    }

    /// <summary>Either an effect to run or a status message explaining why nothing happens.</summary>
    private static ViewUpdate<ConfigViewState> RowAction(ConfigViewState state, Func<ConfigRow, RowDecision> decide)
    {
        if (state.Selected is not ConfigRow row)
        {
            return Unchanged(state with { Message = new StatusMessage.NoSettingSelected() });
        }

        return decide(row) switch
        {
            RowDecision.Act act => Effect(state with { Message = StatusMessage.None }, act.Effect),
            RowDecision.Explain explain => Unchanged(state with { Message = explain.Message }),
        };
    }

    private static RowDecision Enter(ConfigRow row)
    {
        return row switch
        {
            ConfigRow.CheckForUpdates => new RowDecision.Act(new ToggleUpdateCheck()),
            ConfigRow.DiagnosticLog => new RowDecision.Act(new ToggleDiagnosticLog()),
            ConfigRow.PowerShellProfile => new RowDecision.Act(new ToggleTabProfile()),
            ConfigRow.Setup setup => new RowDecision.Explain(new StatusMessage.SetupAdvice(setup.Item)),
            ConfigRow.Account account => new RowDecision.Act(new AskForAccountLabel(account.Known.Account)),
            _ => new RowDecision.Act(new EditSetting(SettingsScope.For(row))),
        };
    }

    /// <summary>r resets a setting, any root standing for them all; setup and accounts are not settings.</summary>
    private static RowDecision Reset(ConfigRow row) => row switch
    {
        ConfigRow.RepositoryRoot => Reset(ResetTarget.RepositoryRoots),
        ConfigRow.WorktreeRoot => Reset(ResetTarget.WorktreeRoot),
        ConfigRow.OpenFolderWith => Reset(ResetTarget.OpenFolderWith),
        ConfigRow.DefaultBase => Reset(ResetTarget.DefaultBase),
        ConfigRow.BeforeBranching => Reset(ResetTarget.BeforeBranching),
        ConfigRow.DefaultPlace => Reset(ResetTarget.DefaultPlace),
        ConfigRow.PowerShellProfile => Reset(ResetTarget.PowerShellProfile),
        ConfigRow.SessionsRefresh => Reset(ResetTarget.SessionsRefresh),
        ConfigRow.WorktreesRefresh => Reset(ResetTarget.WorktreesRefresh),
        ConfigRow.CheckForUpdates => Reset(ResetTarget.CheckForUpdates),
        ConfigRow.DiagnosticLog => Reset(ResetTarget.DiagnosticLog),
        ConfigRow.Setup or ConfigRow.Account or ConfigRow.Heading => new RowDecision.Explain(new StatusMessage.ResetsOnlySettings()),
    };

    private static RowDecision.Act Reset(ResetTarget target) => new(new AskToReset(target));

    /// <summary>d asks to clear the log from either log file row, whatever the setting, once its files are read and one is there.</summary>
    private static RowDecision ClearLog(ConfigRow row)
    {
        return row is ConfigRow.Setup { Item: SetupItem.DiagnosticLogFile or SetupItem.OlderDiagnosticLogFile } log
            ? ClearLog(log.State)
            : new RowDecision.Explain(new StatusMessage.ClearsOnlyTheLog());
    }

    private static RowDecision ClearLog(SetupState state)
    {
        return state switch
        {
            SetupState.LogFile file => ClearLog(file.Files),
            SetupState.LogOff off => ClearLog(off.Files),
            SetupState.OlderLog older => ClearLog(older.Files),
            _ => new RowDecision.Explain(new StatusMessage.LogFilesNotRead()),
        };
    }

    private static RowDecision ClearLog(LogFiles files)
    {
        return files is { Current: LogFileOnDisc.Absent, Older: LogFileOnDisc.Absent }
            ? new RowDecision.Explain(new StatusMessage.NoLogToClear())
            : new RowDecision.Act(new ClearDiagnosticLog(files));
    }

    private static RowDecision WithPath(ConfigRow row, Func<string, ViewEffect> effect) => TryPathOf(row, out string? path) ? new RowDecision.Act(effect(path)) : new RowDecision.Explain(new StatusMessage.NoPathHere());

    /// <summary>The settings and the diagnostic log files open themselves; every other path opens as a folder.</summary>
    private static ViewEffect OpenEffect(ConfigRow row, string path)
    {
        return row is ConfigRow.Setup { Item: SetupItem.SettingsFile or SetupItem.DiagnosticLogFile or SetupItem.OlderDiagnosticLogFile }
            ? new OpenFileInEditor(FolderPath.From(path))
            : new OpenFolderInEditor(FolderOf(row, path));
    }

    /// <summary>A setup row's path is a file, so the folder holding it is the one to open; a root, Cader's own folder and the Claude folder are folders already.</summary>
    private static FolderPath FolderOf(ConfigRow row, string path)
    {
        FolderPath folder = FolderPath.From(path);

        return row is ConfigRow.Setup { State: not (SetupState.Folder or SetupState.ThisCopy) } && folder.Parent is FolderPath parent ? parent : folder;
    }
}