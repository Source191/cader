using Source191.Cader.Application;
using Source191.Cader.Application.Detail;

namespace Source191.Cader.Core.Tests.Application.Detail;

public sealed class DetailRequestsShould
{
    [Fact]
    public void NumberEachRequestInTheOrderAsked()
    {
        DetailRequests requests = new();

        DetailRequest first = Started(requests.Ask("fix-123"));
        requests.Ended();
        DetailRequest second = Started(requests.Ask("fix-123"));

        (first.Number, second.Number).ShouldBe((1, 2));
        second.Key.ShouldBe("fix-123");
    }

    [Fact]
    public void ShowAnAnswerForTheSelectedRow()
    {
        DetailRequests requests = new();
        DetailRequest asked = Started(requests.Ask("fix-123"));

        requests.Accept(asked, Content("fix-123")).ShouldBeOfType<DetailAnswer.Show>().Content.Title.ShouldBe("fix-123");
    }

    [Fact]
    public void DropAnAnswerForARowNoLongerSelected()
    {
        DetailRequests requests = new();
        DetailRequest first = Started(requests.Ask("fix-123"));
        requests.Moved("invoice-pdf");

        requests.Accept(first, Content("fix-123")).ShouldBeOfType<DetailAnswer.Dropped>();
    }

    [Fact]
    public void DropTheOldRowsAnswerOnceTheSelectionMoves()
    {
        DetailRequests requests = new();
        DetailRequest first = Started(requests.Ask("fix-123"));

        DetailStep.Rest rest = requests.Moved("invoice-pdf").ShouldBeOfType<DetailStep.Rest>();

        requests.Accept(first, Content("fix-123")).ShouldBeOfType<DetailAnswer.Dropped>();
        requests.Ended();
        DetailRequest moved = Started(requests.Rested(rest.Ticket));
        requests.Accept(moved, Content("invoice-pdf")).ShouldBeOfType<DetailAnswer.Show>().Content.Title.ShouldBe("invoice-pdf");
    }

    [Fact]
    public void DropAnAnswerOlderThanTheOneShown()
    {
        DetailRequests requests = new();
        DetailRequest older = Started(requests.Ask("Northwind.Orders-fix-123"));
        requests.Ended();
        DetailRequest newer = Started(requests.Ask("Northwind.Orders-fix-123"));
        requests.Accept(newer, Content("newer")).ShouldBeOfType<DetailAnswer.Show>();

        requests.Accept(older, Content("older")).ShouldBeOfType<DetailAnswer.Dropped>();
    }

    [Fact]
    public void ShowNothingOnceNoRowIsSelected()
    {
        DetailRequests requests = new();
        DetailRequest asked = Started(requests.Ask("fix-123"));

        requests.Cleared();

        requests.Accept(asked, Content("fix-123")).ShouldBeOfType<DetailAnswer.Dropped>();
    }

    [Fact]
    public void DropAnAnswerThatArrivesTwice()
    {
        DetailRequests requests = new();
        DetailRequest asked = Started(requests.Ask("fix-123"));
        requests.Accept(asked, Content("fix-123")).ShouldBeOfType<DetailAnswer.Show>();

        requests.Accept(asked, Content("fix-123")).ShouldBeOfType<DetailAnswer.Dropped>();
    }

    [Fact]
    public void ReadARowOnceTheSelectionHasRestedOnIt()
    {
        DetailRequests requests = new();

        DetailStep.Rest rest = requests.Moved("fix-123").ShouldBeOfType<DetailStep.Rest>();

        Started(requests.Rested(rest.Ticket)).Key.ShouldBe("fix-123");
        DetailRequests.RestBeforeReading.ShouldBe(TimeSpan.FromMilliseconds(150));
    }

    [Fact]
    public void ReadNothingForARestANewerMoveReplaced()
    {
        DetailRequests requests = new();
        DetailStep.Rest passed = requests.Moved("fix-123").ShouldBeOfType<DetailStep.Rest>();
        DetailStep.Rest stopped = requests.Moved("spike").ShouldBeOfType<DetailStep.Rest>();

        requests.Rested(passed.Ticket).ShouldBeOfType<DetailStep.Wait>();
        Started(requests.Rested(stopped.Ticket)).Key.ShouldBe("spike");
    }

    [Fact]
    public void ReadARefreshAtOnceInPlaceOfTheRest()
    {
        DetailRequests requests = new();
        DetailStep.Rest rest = requests.Moved("fix-123").ShouldBeOfType<DetailStep.Rest>();

        Started(requests.Ask("fix-123")).Key.ShouldBe("fix-123");

        requests.Rested(rest.Ticket).ShouldBeOfType<DetailStep.Wait>();
    }

    [Fact]
    public void ReadNothingForARestOnceTheTabIsHidden()
    {
        DetailRequests requests = new();
        DetailStep.Rest rest = requests.Moved("fix-123").ShouldBeOfType<DetailStep.Rest>();

        requests.Hidden();

        requests.Rested(rest.Ticket).ShouldBeOfType<DetailStep.Wait>();
    }

    [Fact]
    public void ReadNothingForARestOnceNoRowIsSelected()
    {
        DetailRequests requests = new();
        DetailStep.Rest rest = requests.Moved("fix-123").ShouldBeOfType<DetailStep.Rest>();

        requests.Cleared();

        requests.Rested(rest.Ticket).ShouldBeOfType<DetailStep.Wait>();
    }

    [Fact]
    public void StartTheFirstReadAtOnce()
    {
        DetailRequests requests = new();

        DetailRequest first = Started(requests.Ask("fix-123"));

        first.ShouldBe(new DetailRequest(1, "fix-123"));
    }

    [Fact]
    public void HoldARequestWhileAReadRuns()
    {
        DetailRequests requests = new();
        Started(requests.Ask("fix-123"));

        DetailStep.Rest rest = requests.Moved("fix-456").ShouldBeOfType<DetailStep.Rest>();

        requests.Rested(rest.Ticket).ShouldBeOfType<DetailStep.Wait>();
        requests.Ask("fix-456").ShouldBeOfType<DetailStep.Wait>();
    }

    [Fact]
    public void StartOnlyTheLatestHeldRequestWhenTheReadEnds()
    {
        DetailRequests requests = new();
        Started(requests.Ask("fix-123"));
        requests.Rested(requests.Moved("fix-456").ShouldBeOfType<DetailStep.Rest>().Ticket).ShouldBeOfType<DetailStep.Wait>();
        requests.Rested(requests.Moved("fix-789").ShouldBeOfType<DetailStep.Rest>().Ticket).ShouldBeOfType<DetailStep.Wait>();

        DetailRequest next = Started(requests.Ended());

        next.Key.ShouldBe("fix-789");
        requests.Ended().ShouldBeOfType<DetailStep.Wait>();
    }

    [Fact]
    public void StartNothingWhenTheReadEndsWithNothingHeld()
    {
        DetailRequests requests = new();
        Started(requests.Ask("fix-123"));

        requests.Ended().ShouldBeOfType<DetailStep.Wait>();

        Started(requests.Ask("fix-123")).Number.ShouldBe(2);
    }

    [Fact]
    public void StartNothingWhenTheSelectionMovedOnFromTheHeldRow()
    {
        DetailRequests requests = new();
        Started(requests.Ask("fix-123"));
        requests.Rested(requests.Moved("fix-456").ShouldBeOfType<DetailStep.Rest>().Ticket).ShouldBeOfType<DetailStep.Wait>();
        DetailStep.Rest rest = requests.Moved("fix-789").ShouldBeOfType<DetailStep.Rest>();

        requests.Ended().ShouldBeOfType<DetailStep.Wait>();

        Started(requests.Rested(rest.Ticket)).Key.ShouldBe("fix-789");
    }

    [Fact]
    public void StartNothingWhenTheSelectionClearedMeanwhile()
    {
        DetailRequests requests = new();
        Started(requests.Ask("fix-123"));
        requests.Ask("fix-123").ShouldBeOfType<DetailStep.Wait>();

        requests.Cleared();

        requests.Ended().ShouldBeOfType<DetailStep.Wait>();
    }

    [Fact]
    public void StartNothingHeldOnceTheTabIsHidden()
    {
        DetailRequests requests = new();
        Started(requests.Ask("fix-123"));
        requests.Ask("fix-123").ShouldBeOfType<DetailStep.Wait>();

        requests.Hidden();

        requests.Ended().ShouldBeOfType<DetailStep.Wait>();
    }

    private static DetailRequest Started(DetailStep step) => step.ShouldBeOfType<DetailStep.Start>().Request;

    private static DetailContent Content(string title) => new(title, [], []);
}