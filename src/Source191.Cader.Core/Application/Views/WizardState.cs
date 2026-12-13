using Source191.Cader.Application.Launch;
using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Application.Views;

/// <summary>
/// Everything the new-session wizard shows. The repositories are read once when it opens; the choices, the chosen
/// repository and the preview follow from the filter, the selection, the name and the mode, so they are never stale.
/// <paramref name="RepositoryConfirmed"/> says the chosen repository was confirmed (Enter, or moving on from the list) and
/// not moved from since; <paramref name="Prefetched"/> are the repositories this wizard has asked to fetch early.
/// </summary>
public sealed record WizardState(
    RepositoryChoices AllChoices,
    WizardOrigin Origin,
    IFolders Folders,
    string Filter,
    int? SelectedIndex,
    string Name,
    LaunchMode Mode,
    WorktreeBase Base,
    WizardProblem Problem,
    FolderPath WorktreeRoot,
    WizardField Focus,
    BeforeBranching BeforeBranching,
    bool RepositoryConfirmed,
    IReadOnlyList<FolderPath> Prefetched)
{
    /// <summary>The wizard as it opens, with the default place, the worktree root, the default base and what happens before branching from the settings saved now. Fixed on a folder (n on a Worktrees row) the session starts there on its current branch: no repository list, no worktree choice.</summary>
    public static WizardState Open(RepositoryCatalogue catalogue, IReadOnlyList<FolderPath> recent, IFolders folders, Settings settings, WizardOrigin origin)
    {
        bool anywhere = origin is WizardOrigin.Anywhere;
        RepositoryChoices all = anywhere ? catalogue.Choices(recent) : RepositoryChoices.None;

        return new(
            all,
            origin,
            folders,
            Filter: string.Empty,
            SelectedIndex: FirstChoice(WizardRow.For(all)),
            Name: string.Empty,
            anywhere ? settings.DefaultPlace : LaunchMode.CurrentBranch,
            settings.DefaultBase,
            Problem: new WizardProblem.None(),
            settings.WorktreeRoot,
            anywhere ? WizardField.RepositoryFilter : WizardField.Name,
            settings.BeforeBranching,
            RepositoryConfirmed: false,
            Prefetched: []);
    }

    /// <summary>The description as typed; blank for none.</summary>
    public string Description { get; init; } = string.Empty;

    /// <summary>What Claude Code trusts, read as the wizard opens; unknown, which marks nothing, until then and for a fixed folder.</summary>
    public WorkspaceTrust Trust { get; init; } = new WorkspaceTrust.Unknown();

    /// <summary>The chosen repository or folder when Claude Code's records say it does not trust it yet.</summary>
    public RepositoryPick Untrusted => Chosen is RepositoryPick.Picked picked && ShowsChooser && Trust.Marks(picked.Choice.Path) ? picked : new RepositoryPick.None();

    /// <summary>False for a fixed directory: the filter, the list and the worktree choices are hidden.</summary>
    public bool ShowsChooser => Origin is WizardOrigin.Anywhere;

    /// <summary>The list as the dialog shows it: each group the filter leaves a choice in, under its heading. The selection indexes these rows.</summary>
    public IReadOnlyList<WizardRow> Rows => WizardRow.For(AllChoices.Matching(Filter));

    /// <summary>The choices among the rows, in the order they are listed.</summary>
    public IReadOnlyList<RepositoryChoice> Choices() => [.. Rows.OfType<WizardRow.Offered>().Select(offered => offered.Choice)];

    public RepositoryPick Chosen => Origin switch
    {
        WizardOrigin.Fixed pinned => new RepositoryPick.Picked(pinned.Choice),
        WizardOrigin.Anywhere => SelectedIndex is int index && Rows.ElementAtOrDefault(index) is WizardRow.Offered selected ? new RepositoryPick.Picked(selected.Choice) : new RepositoryPick.None(),
    };

    /// <summary>The first row that is a choice, or none when there is no choice to select.</summary>
    internal static int? FirstChoice(IReadOnlyList<WizardRow> rows) => Nearest(rows, 0, 1);

    /// <summary>The first choice walking from a row by a step of one up or down, or none before the list ends.</summary>
    internal static int? Nearest(IReadOnlyList<WizardRow> rows, int from, int step)
    {
        for (int index = from; index >= 0 && index < rows.Count; index += step)
        {
            if (rows[index] is WizardRow.Offered)
            {
                return index;
            }
        }

        return null;
    }

    /// <summary>What the name will become, or nothing while no repository is chosen.</summary>
    public string Preview => Chosen is RepositoryPick.Picked picked ? LaunchPreview.Describe(picked.Choice, Name, Mode, WorktreeRoot) : string.Empty;
}