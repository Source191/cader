using Source191.Cader.Application;

namespace Source191.Cader.Core.Tests.Application;

public sealed class LoadSequenceShould
{
    [Fact]
    public void AcceptLoadsInTheOrderTheyBegan()
    {
        LoadSequence sequence = new();

        int first = sequence.Begin();
        int second = sequence.Begin();
        int third = sequence.Begin();

        first.ShouldBe(1);
        second.ShouldBe(2);
        third.ShouldBe(3);
        sequence.Accept(first).ShouldBeTrue();
        sequence.Accept(second).ShouldBeTrue();
        sequence.Accept(third).ShouldBeTrue();
    }

    [Fact]
    public void DropAResultOlderThanTheLastApplied()
    {
        LoadSequence sequence = new();
        int first = sequence.Begin();
        int second = sequence.Begin();

        sequence.Accept(second).ShouldBeTrue();
        sequence.Accept(first).ShouldBeFalse();

        int third = sequence.Begin();

        sequence.Accept(third).ShouldBeTrue();
    }

    [Fact]
    public void DropALoadThatWasAlreadyApplied()
    {
        LoadSequence sequence = new();
        int ticket = sequence.Begin();

        sequence.Accept(ticket).ShouldBeTrue();
        sequence.Accept(ticket).ShouldBeFalse();
    }

    [Fact]
    public void AcceptAPartialInputOnlyForTheNewestTicket()
    {
        LoadSequence sequence = new();
        int first = sequence.Begin();

        bool whileNewest = sequence.AcceptPartial(first);
        bool again = sequence.AcceptPartial(first);
        int second = sequence.Begin();

        whileNewest.ShouldBeTrue();
        again.ShouldBeTrue("a load reports as often as it reads");
        sequence.AcceptPartial(first).ShouldBeFalse("a later load has begun");
        sequence.AcceptPartial(second).ShouldBeTrue();
        sequence.Accept(first).ShouldBeTrue("a partial input never stands for its load's final one");
    }

    [Fact]
    public void DropAPartialInputAfterItsFinal()
    {
        LoadSequence sequence = new();
        int ticket = sequence.Begin();

        sequence.Accept(ticket).ShouldBeTrue();

        sequence.AcceptPartial(ticket).ShouldBeFalse();
    }
}