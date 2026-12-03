using Source191.Cader.Domain;

namespace Source191.Cader.Core.Tests.Domain;

public sealed class DraftIdShould
{
    [Fact]
    public void BeWrittenAsThirtyTwoHexDigits()
    {
        DraftId id = DraftId.From("0f8fad5bd9cb469fa16570867728950e");

        id.Value.ShouldBe("0f8fad5bd9cb469fa16570867728950e");
        id.ToString().ShouldBe("0f8fad5bd9cb469fa16570867728950e");
        DraftId.TryParse("0f8fad5bd9cb469fa16570867728950e", out DraftId? parsed).ShouldBeTrue();
        parsed.ShouldBe(id);
    }

    [Fact]
    public void BeNewEachTime()
    {
        DraftId first = DraftId.New();
        DraftId second = DraftId.New();

        first.ShouldNotBe(second);
        DraftId.TryParse(first.Value, out DraftId? parsed).ShouldBeTrue();
        parsed.ShouldBe(first);
    }

    [Theory]
    [InlineData("")]
    [InlineData("0f8fad5b-d9cb-469f-a165-70867728950e")]
    [InlineData("0f8fad5bd9cb469fa16570867728950")]
    [InlineData("0f8fad5bd9cb469fa16570867728950g")]
    [InlineData("..\0f8fad5bd9cb469fa16570867728950")]
    public void RefuseAnythingElse(string text)
    {
        Should.Throw<ArgumentException>(() => DraftId.From(text));
        DraftId.TryParse(text, out DraftId? id).ShouldBeFalse();
        id.ShouldBeNull();
    }

    [Fact]
    public void SayWhatItRefusedAndWhatItNeeds()
    {
        ArgumentException refused = Should.Throw<ArgumentException>(() => DraftId.From("0f8fad5b"));

        refused.Message.ShouldStartWith("0f8fad5b is not a draft id: 32 hex digits.");
    }

    [Fact]
    public void RefuseNothing()
    {
        DraftId.TryParse(null, out DraftId? id).ShouldBeFalse();
        id.ShouldBeNull();
    }
}