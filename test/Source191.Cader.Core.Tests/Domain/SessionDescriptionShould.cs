using Source191.Cader.Domain;

namespace Source191.Cader.Core.Tests.Domain;

public sealed class SessionDescriptionShould
{
    [Theory]
    [InlineData("Chase the flaky stock import", "Chase the flaky stock import")]
    [InlineData("  trimmed at both ends ", "trimmed at both ends")]
    [InlineData("two\r\nlines", "two lines")]
    [InlineData("a\ttab\n\n and breaks", "a tab and breaks")]
    public void TakeTypedTextAsOneLine(string typed, string description)
    {
        SessionDescription.Validate(typed).ShouldBe(new SessionDescriptionValidation.Valid(SessionDescription.From(description)));
    }

    [Theory]
    [InlineData("", SessionDescriptionProblem.Blank)]
    [InlineData(" \r\n\t ", SessionDescriptionProblem.Blank)]
    [InlineData("bell\a", SessionDescriptionProblem.ControlCharacter)]
    public void RefuseTextThatIsNotOne(string typed, SessionDescriptionProblem problem)
    {
        SessionDescription.Validate(typed).ShouldBe(new SessionDescriptionValidation.Refused(problem));
    }

    [Fact]
    public void BeAtMostTwoHundredCharacters()
    {
        SessionDescription.Validate(new string('a', 200)).ShouldBeOfType<SessionDescriptionValidation.Valid>();
        SessionDescription.Validate(new string('a', 201)).ShouldBe(new SessionDescriptionValidation.Refused(SessionDescriptionProblem.TooLong));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" spaced")]
    [InlineData("two\nlines")]
    public void ReadNoneFromTextThatWasNotSavedAsOne(string? text)
    {
        SessionDescription.TryParse(text, out _).ShouldBeFalse();
    }

    [Fact]
    public void ReadASavedOneBack()
    {
        SessionDescription.TryParse("Chase it", out SessionDescription? description).ShouldBeTrue();
        description.ShouldBe(SessionDescription.From("Chase it"));
        description.ToString().ShouldBe("Chase it");
        ArgumentException refusal = Should.Throw<ArgumentException>(() => SessionDescription.From(" "));
        refusal.Message.ShouldStartWith("Not a session description.");
        refusal.Message.ShouldNotContain("' '");
    }
}