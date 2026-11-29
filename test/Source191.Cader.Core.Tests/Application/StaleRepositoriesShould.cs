using Source191.Cader.Application;
using Source191.Cader.Domain;

namespace Source191.Cader.Core.Tests.Application;

public sealed class StaleRepositoriesShould
{
    private static readonly FolderPath Orders = FolderPath.From(@"C:\Users\me\source\repos\Northwind.Orders");
    private static readonly FolderPath Billing = FolderPath.From(@"C:\Users\me\source\repos\Northwind.Billing");

    private readonly StaleRepositories stale = new();

    [Fact]
    public void KnowNoMarkBeforeAnyIsMade()
    {
        stale.MarkedSince(Orders, stale.Stamp()).ShouldBeFalse();
    }

    [Fact]
    public void CountAMarkMadeAfterTheStamp()
    {
        long read = stale.Stamp();

        stale.Mark(Orders);

        stale.MarkedSince(Orders, read).ShouldBeTrue();
        stale.MarkedSince(Billing, read).ShouldBeFalse();
    }

    [Fact]
    public void NotCountAMarkMadeBeforeTheStamp()
    {
        stale.Mark(Orders);

        long read = stale.Stamp();

        stale.MarkedSince(Orders, read).ShouldBeFalse("a read that began after the mark saw the change");
    }

    [Fact]
    public void MatchARepositoryWhateverItsSpelling()
    {
        long read = stale.Stamp();

        stale.Mark(FolderPath.From(@"c:\users\me\source\repos\northwind.orders"));

        stale.MarkedSince(Orders, read).ShouldBeTrue();
    }

    [Fact]
    public void CountAMarkOfEveryRepositoryForEach()
    {
        long read = stale.Stamp();

        stale.MarkEvery();

        stale.MarkedSince(Orders, read).ShouldBeTrue();
        stale.MarkedSince(Billing, read).ShouldBeTrue();
        stale.MarkedSince(Billing, stale.Stamp()).ShouldBeFalse();
    }

    [Fact]
    public void KeepAMarkForEveryReadThatBeganBeforeIt()
    {
        long first = stale.Stamp();
        long second = stale.Stamp();

        stale.Mark(Orders);

        stale.MarkedSince(Orders, first).ShouldBeTrue();
        stale.MarkedSince(Orders, second).ShouldBeTrue("a mark is never taken away by one scan");
    }
}
