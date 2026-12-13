using Source191.Cader.Application;
using Source191.Cader.Domain;
using Source191.Cader.Ports;

namespace Source191.Cader.Core.Tests.Application;

public sealed class WordingOfAccountsShould
{
    private static readonly KnownAccount Work = new(OrganisationId.From("6f1c2a8e-4b7d-4c1e-9a3f-2d5e8b0c7a91"), "me@northwind.example", "Northwind Traders", AccountLabel.From("work"), Renamed: true);

    [Fact]
    public void MarkTheAccountLoggedInNow()
    {
        Wording.AccountCell(new RowAccount.Known(Work, LoggedInNow: true)).ShouldBe("● work");
    }

    [Fact]
    public void ShowAnotherAccountsLabelAlone()
    {
        Wording.AccountCell(new RowAccount.Known(Work with { Label = AccountLabel.From("personal") }, LoggedInNow: false)).ShouldBe("personal");
    }

    [Fact]
    public void ShowAnOwnerNotYetSeenAsAQuestionMark()
    {
        Wording.AccountCell(new RowAccount.Unseen()).ShouldBe("?");
    }

    [Fact]
    public void LeaveTheCellBlankWhenNoOwnerIsRecorded()
    {
        Wording.AccountCell(new RowAccount.Unrecorded()).ShouldBeEmpty();
    }

    [Fact]
    public void ExplainTheColumnInTheHelp()
    {
        Wording.AccountColumn.Meaning.ShouldSatisfyAllConditions(
            meaning => meaning.ShouldContain("the account it belongs to"),
            meaning => meaning.ShouldContain("● logged in now"),
            meaning => meaning.ShouldContain("? not yet seen logged in"),
            meaning => meaning.ShouldContain("Config lists and renames them"));
    }

    [Fact]
    public void TitleTheRenameDialog()
    {
        Wording.AccountLabelTitle.ShouldBe("Rename account");
    }

    [Fact]
    public void AskForALabelNamingTheAccountInFull()
    {
        Wording.AccountLabelPrompt(Work).ShouldBe("A label of up to 8 characters for:\nwork · me@northwind.example · Northwind Traders");
    }

    [Fact]
    public void LeaveOutABlankOrganisationInTheLabelPrompt()
    {
        Wording.AccountLabelPrompt(Work with { OrganisationName = string.Empty }).ShouldBe("A label of up to 8 characters for:\nwork · me@northwind.example");
    }
}