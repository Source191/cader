using Microsoft.Extensions.Time.Testing;
using Source191.Cader.Application.Actions;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application.Actions;

public sealed class DescribeSessionHandlerShould
{
    private static readonly JobId Job = JobId.From("81cdb0f9");
    private static readonly SessionDescription Description = SessionDescription.From("Chase the flaky stock import");

    private readonly InMemoryState state = new();

    private DescribeSessionHandler Handler => new(state, new FakeTimeProvider(Fixtures.Noon));

    [Fact]
    public async Task SaveADescriptionInPlaceOfTheOneBefore()
    {
        await Handler.HandleAsync(new DescribeSession(Job, Listed.As("fix-123"), new OptionalDescription.Given(SessionDescription.From("Before"))), CancellationToken.None);

        (await Handler.HandleAsync(new DescribeSession(Job, Listed.As("fix-123"), new OptionalDescription.Given(Description)), CancellationToken.None)).ShouldBe(new DescribeSessionOutcome.Described(Listed.As("fix-123")));

        (await state.ReadDescriptionsAsync()).ShouldBe([new DescribedSession(Job, Description, Fixtures.Noon)]);
    }

    [Fact]
    public async Task ForgetADescriptionTakenAway()
    {
        await state.WriteDescriptionAsync(new DescribedSession(Job, Description, Fixtures.Noon));

        (await Handler.HandleAsync(new DescribeSession(Job, Listed.As("fix-123"), new OptionalDescription.None()), CancellationToken.None)).ShouldBe(new DescribeSessionOutcome.Removed(Listed.As("fix-123")));

        (await state.ReadDescriptionsAsync()).ShouldBeEmpty();
    }
}