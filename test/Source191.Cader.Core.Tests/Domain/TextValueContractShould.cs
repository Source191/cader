using Source191.Cader.Domain;

namespace Source191.Cader.Core.Tests.Domain;

/// <summary>The contract every text value keeps, written once: <c>From</c> throws what <c>TryParse</c> refuses.</summary>
public sealed class TextValueContractShould
{
    public static TheoryData<ContractCase> Cases => new(
        ContractCase.For<FolderPath>(@"repos\Northwind.Orders", @"C:\Users\me\repos\Northwind.Orders"),
        ContractCase.For<SessionId>("not a session id", "0f3a9c1e-1111-2222-3333-444455556666"),
        ContractCase.For<JobId>("0f3a9c1e-1111", "0f3a9c1e"),
        ContractCase.For<BranchName>("not a branch", "feature/northwind-orders"),
        ContractCase.For<SessionName>("   ", "northwind orders"),
        ContractCase.For<WorktreeSlug>("---", "northwind"),
        ContractCase.For<AccountLabel>("   ", "work"),
        ContractCase.For<CommitId>("not a commit", "a1b2c3d4e5f60718293a4b5c6d7e8f9012345678"),
        ContractCase.For<RemoteBranch>("main", "origin/main"));

    [Theory]
    [MemberData(nameof(Cases))]
    public void RefuseWithArgumentExceptionTheTextTryParseRefuses(ContractCase contract) => Should.NotThrow(contract.RefusedTextThrows);

    [Theory]
    [MemberData(nameof(Cases))]
    public void GiveTheValueTryParseGives(ContractCase contract) => Should.NotThrow(contract.AcceptedTextEqualsParsed);

    [Theory]
    [MemberData(nameof(Cases))]
    public void KeepTheTextGiven(ContractCase contract) => Should.NotThrow(contract.ValueIsTheTextGiven);

    [Theory]
    [MemberData(nameof(Cases))]
    public void NameTheRefusedTextInItsMessage(ContractCase contract) => Should.NotThrow(contract.RefusalNamesTheText);

    public sealed record ContractCase(string Name, Action RefusedTextThrows, Action AcceptedTextEqualsParsed, Action ValueIsTheTextGiven, Action RefusalNamesTheText)
    {
        public static ContractCase For<T>(string refused, string accepted)
            where T : class, ITextValue<T>
        {
            return new ContractCase(
                typeof(T).Name,
                () =>
                {
                    T.TryParse(refused, out _).ShouldBeFalse();
                    Should.Throw<ArgumentException>(() => T.From(refused));
                },
                () =>
                {
                    T.TryParse(accepted, out T? parsed).ShouldBeTrue();
                    T.From(accepted).ShouldBe(parsed);
                },
                () => T.From(accepted).Value.ShouldBe(accepted),
                () => Should.Throw<ArgumentException>(() => T.From(refused)).Message.ShouldContain(refused));
        }

        public override string ToString() => Name;
    }
}