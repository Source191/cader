using Source191.Cader.Domain;

namespace Source191.Cader.Core.Tests.Domain;

public sealed class WorkspaceTrustShould
{
    private static readonly FolderPath Orders = FolderPath.From(@"C:\Users\me\source\repos\Northwind.Orders");

    [Fact]
    public void MarkAFolderNothingCovers()
    {
        WorkspaceTrust trust = new WorkspaceTrust.Known([FolderPath.From(@"C:\Users\me\source\repos\Northwind.Billing")]);

        trust.Marks(Orders).ShouldBeTrue();
    }

    [Theory]
    [InlineData("C:/Users/me/source/repos/Northwind.Orders")]
    [InlineData(@"c:\users\me\source\repos\northwind.orders")]
    [InlineData(@"C:\Users\me\source\repos\Northwind.Orders\")]
    [InlineData(@"C:\Users\me\source\repos")]
    [InlineData(@"C:\Users\me")]
    [InlineData(@"C:\")]
    public void NotMarkAFolderWithItsOwnRecordOrOneAboveItHoweverItIsSpelt(string record)
    {
        WorkspaceTrust trust = new WorkspaceTrust.Known([FolderPath.From(record)]);

        trust.Marks(Orders).ShouldBeFalse();
    }

    [Fact]
    public void MarkAFolderBesideATrustedOneThatSharesItsName()
    {
        WorkspaceTrust trust = new WorkspaceTrust.Known([FolderPath.From(@"C:\Users\me\source\repos\Northwind")]);

        trust.Marks(FolderPath.From(@"C:\Users\me\source\repos\Northwind.Orders")).ShouldBeTrue();
    }

    [Fact]
    public void MarkAFolderAboveATrustedOne()
    {
        WorkspaceTrust trust = new WorkspaceTrust.Known([Orders]);

        trust.Marks(FolderPath.From(@"C:\Users\me\source\repos")).ShouldBeTrue();
    }

    [Fact]
    public void MarkNothingWhenTheRecordsAreUnknown()
    {
        new WorkspaceTrust.Unknown().Marks(Orders).ShouldBeFalse();
    }
}