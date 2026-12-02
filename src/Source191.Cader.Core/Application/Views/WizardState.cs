using Source191.Cader.Application.Launch;
using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Application.Views;

/// <summary>
/// Everything the new-session wizard shows. The repositories are read once when it opens; the choices, the chosen
/// repository and the preview follow from the filter, the selection, the name and the mode, so they are never stale.
/// <paramref name="RepositoryConfirmed"/> says the chosen repository was confirmed (Enter, or moving on from the list) and
/// not moved from since; <paramref name="Prefetched"/> are the repositories this wizard has asked to fetch early.
/// <paramref name="Drafts"/> are the launch drafts it can offer, the shown one filled in; <paramref name="Defaults"/> the choices it opened with.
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
    string Prompt,
    WizardProblem Problem,
    FolderPath WorktreeRoot,
    WizardField Focus,
    BeforeBranching BeforeBranching,
    bool RepositoryConfirmed,
    IReadOnlyList<FolderPath> Prefetched,
    WizardDrafts Drafts,
    WizardDefaults Defaults)
{
    /// <summary>
    /// The wizard as it opens, with the default place, the worktree root, the default base and what happens before branching from the settings saved now. Fixed on a folder (n on a Worktrees row) the session starts there on its current branch: no repository list, no worktree choice.
    /// The drafts, newest first, are kept when the wizard can offer their folder (a choice in the list, or the fixed folder itself), and the newest is filled in.
    /// </summary>
    public static WizardState Open(RepositoryCatalogue catalogue, IReadOnlyList<FolderPath> recent, IReadOnlyList<LaunchDraft> drafts, IFolders folders, Settings settings, WizardOrigin origin)
    {
        bool anywhere = origin is WizardOrigin.Anywhere;
        RepositoryChoices all = anywhere ? catalogue.Choices(recent) : RepositoryChoices.None;
        LaunchMode mode = anywhere ? settings.DefaultPlace : LaunchMode.CurrentBranch;
        IReadOnlyList<FolderPath> offerable = origin switch
        {
            WizardOrigin.Anywhere => [.. WizardRow.For(all).OfType<WizardRow.Offered>().Select(offered => offered.Choice.Path)],
            WizardOrigin.Fixed pinned => [pinned.Choice.Path],
        };

        WizardState opened = new(
            all,
            origin,
            folders,
            Filter: string.Empty,
            SelectedIndex: FirstChoice(WizardRow.For(all)),
            Name: string.Empty,
            mode,
            settings.DefaultBase,
            Prompt: string.Empty,
            Problem: new WizardProblem.None(),
            settings.WorktreeRoot,
            anywhere ? WizardField.RepositoryFilter : WizardField.Name,
            settings.BeforeBranching,
            RepositoryConfirmed: false,
            Prefetched: [],
            WizardDrafts.None,
            new WizardDefaults(mode, settings.DefaultBase, settings.BeforeBranching));
        WizardDrafts offered = new([.. drafts.Where(draft => offerable.Contains(draft.Folder))], 0);

        return offered.Offered.Count == 0 ? opened : opened.Showing(offered);
    }

    /// <summary>The wizard showing one of its drafts filled in, its folder selected and the filter cleared so the folder is listed; with none left, cleared to the defaults on the same folder.</summary>
    internal WizardState Showing(WizardDrafts drafts)
    {
        return drafts.Current switch
        {
            DraftLookup.Found found => FilledFrom(found.Draft) with { Drafts = drafts },
            DraftLookup.Gone => this with
            {
                Drafts = drafts,
                Name = string.Empty,
                Description = string.Empty,
                Prompt = string.Empty,
                Mode = Defaults.Mode,
                Base = Defaults.Base,
                BeforeBranching = Defaults.BeforeBranching,
                Problem = new WizardProblem.None(),
                Focus = WizardField.Name,
            },
        };
    }

    private WizardState FilledFrom(LaunchDraft draft)
    {
        WizardState unfiltered = ShowsChooser ? this with { Filter = string.Empty } : this;
        int? row = unfiltered.Rows.Select((listed, index) => (listed, index)).Where(pair => pair.listed is WizardRow.Offered offered && offered.Choice.Path == draft.Folder).Select(pair => (int?)pair.index).FirstOrDefault();

        return unfiltered with
        {
            SelectedIndex = row ?? SelectedIndex,
            Name = draft.Name,
            Description = draft.Description,
            Prompt = draft.Prompt,
            Mode = ShowsChooser ? draft.Mode : LaunchMode.CurrentBranch,
            Base = draft.Base,
            BeforeBranching = draft.BeforeBranching,
            Problem = new WizardProblem.None(),
            RepositoryConfirmed = true,
            Focus = WizardField.Name,
        };
    }

    /// <summary>The description as typed; blank for none.</summary>
    public string Description { get; init; } = string.Empty;

    /// <summary>True while a draft is filled in: Discard draft (F8) shows.</summary>
    public bool ShowsDraft => Drafts.Current is DraftLookup.Found;

    /// <summary>True while more than one draft can be offered: Next draft (F6) shows.</summary>
    public bool OffersAnotherDraft => Drafts.Offered.Count > 1;

    /// <summary>False for a fixed directory: the filter, the list and the worktree choices are hidden.</summary>
    public bool ShowsChooser => Origin is WizardOrigin.Anywhere;

    /// <summary>The list as the dialog shows it: each group the filter leaves a choice in, under its heading. The selection indexes these rows.</summary>
    public IReadOnlyList<WizardRow> Rows => WizardRow.For(AllChoices.Matching(Filter));

    /// <summary>The choices among the rows, in the order they are listed.</summary>
    public IReadOnlyList<RepositoryChoice> Choices => [.. Rows.OfType<WizardRow.Offered>().Select(offered => offered.Choice)];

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