using Source191.Cader.Application.Launch;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application.Views;

/// <summary>What the new-session wizard opens with, for a repository to be chosen and for a fixed folder.</summary>
public sealed class WizardStateShould
{
    private const string Root = @"C:\Users\me\source\repos";
    private static readonly string Billing = Path.Combine(Root, "Northwind.Billing");

    private readonly FakeFolders folders = new FakeFolders().WithDirectory(Path.Combine(Billing, ".git"));

    private RepositoryCatalogue Catalogue => new(folders, TestSettings.Current(Root));

    [Fact]
    public void OpenToChooseARepositoryWithTheFirstSelectedAndNothingTyped()
    {
        WizardState opened = WizardState.Open(Catalogue, [], [], folders, TestSettings.For(Root), new WizardOrigin.Anywhere());

        opened.Choices.Select(choice => choice.Name).ShouldBe([Root, "Northwind.Billing"]);
        opened.SelectedIndex.ShouldBe(1, "the first choice, after the Folders heading");
        opened.Prompt.ShouldBeEmpty();
    }

    [Fact]
    public void SelectNothingWhenThereIsNoRepositoryToChoose()
    {
        FakeFolders none = new();

        WizardState opened = WizardState.Open(new RepositoryCatalogue(none, TestSettings.Current(Root)), [], [], none, TestSettings.For(Root), new WizardOrigin.Anywhere());

        opened.Choices.ShouldBeEmpty();
        opened.SelectedIndex.ShouldBeNull();
    }

    [Fact]
    public void OpenOnTheNewestDraftWhoseRepositoryIsAChoice()
    {
        LaunchDraft gone = Draft(@"C:\Users\me\source\old\Northwind.Retired", "retired");
        LaunchDraft billing = Draft(Billing, "fix-tests");

        WizardState opened = WizardState.Open(Catalogue, [], [gone, billing], folders, TestSettings.For(Root), new WizardOrigin.Anywhere());

        opened.Drafts.Offered.ShouldBe([billing], "a draft for a repository no longer listed is not offered");
        opened.Chosen.ShouldBe(new RepositoryPick.Picked(opened.Choices.Single(choice => choice.Path == FolderPath.From(Billing))));
        opened.Name.ShouldBe("fix-tests");
        opened.Description.ShouldBe("Flaky orders suite");
        opened.Prompt.ShouldBe("Fix the flaky tests");
        opened.Mode.ShouldBe(LaunchMode.NewWorktree);
        opened.Base.ShouldBe(WorktreeBase.Head);
        opened.BeforeBranching.ShouldBe(BeforeBranching.Pull);
        opened.RepositoryConfirmed.ShouldBeTrue();
        opened.Focus.ShouldBe(WizardField.Name);
    }

    [Fact]
    public void OpenAFixedFolderOnlyOnThatFoldersDraft()
    {
        string worktree = @"C:\Users\me\source\worktrees\Northwind.Billing-fix-tests";
        LaunchDraft other = Draft(Billing, "elsewhere");
        LaunchDraft own = Draft(worktree, "fix-tests") with { Mode = LaunchMode.CurrentBranch };

        WizardState opened = WizardState.Open(Catalogue, [], [other, own], folders, TestSettings.For(Root), WizardOrigin.In(FolderPath.From(worktree)));

        opened.Drafts.Offered.ShouldBe([own]);
        opened.Name.ShouldBe("fix-tests");
        opened.Mode.ShouldBe(LaunchMode.CurrentBranch);
        opened.Focus.ShouldBe(WizardField.Name);
    }

    [Fact]
    public void OpenAsBeforeWithNoDraftToOffer()
    {
        WizardState opened = WizardState.Open(Catalogue, [], [Draft(@"C:\Users\me\source\old\Northwind.Retired", "retired")], folders, TestSettings.For(Root), new WizardOrigin.Anywhere());

        opened.Drafts.Offered.ShouldBeEmpty();
        opened.Name.ShouldBeEmpty();
        opened.RepositoryConfirmed.ShouldBeFalse();
        opened.Focus.ShouldBe(WizardField.RepositoryFilter);
    }

    private static LaunchDraft Draft(string folder, string name) =>
        new(DraftId.New(), FolderPath.From(folder), FolderPath.From(folder), name, "Flaky orders suite", "Fix the flaky tests", LaunchMode.NewWorktree, WorktreeBase.Head, BeforeBranching.Pull, Fixtures.Noon);

    [Fact]
    public void OfferNoRepositoryToChooseForAFixedFolder()
    {
        WizardState opened = WizardState.Open(Catalogue, [], [], folders, TestSettings.For(Root), WizardOrigin.In(FolderPath.From(Billing)));

        opened.Rows.ShouldBeEmpty();
        opened.SelectedIndex.ShouldBeNull();
        opened.Prompt.ShouldBeEmpty();
    }
}