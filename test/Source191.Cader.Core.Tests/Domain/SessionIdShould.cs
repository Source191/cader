using Source191.Cader.Domain;

namespace Source191.Cader.Core.Tests.Domain;

public sealed class SessionIdShould
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("--dangerously-skip-permissions")]
    [InlineData("-x")]
    [InlineData(@"..\..\Northwind")]
    [InlineData("a/b")]
    [InlineData("a b")]
    [InlineData("sessión")]
    public void RejectTextThatIsNotTheCliShapeOfAnId(string text)
    {
        Should.Throw<ArgumentException>(() => SessionId.From(text));
        SessionId.TryParse(text, out SessionId? id).ShouldBeFalse();
        id.ShouldBeNull();
    }

    [Theory]
    [InlineData("1a4d2d86-8e87-44fe-a9f7-61d47d481ae3")]
    [InlineData("81cdb0f9-8c3f-4c9b-b478-ca0a5ebf85c6")]
    public void KeepTheTextAndReadAsIt(string text)
    {
        SessionId id = SessionId.From(text);

        id.Value.ShouldBe(text);
        $"{id}".ShouldBe(text);
        SessionId.TryParse(text, out SessionId? parsed).ShouldBeTrue();
        parsed.ShouldBe(id);
    }
}
