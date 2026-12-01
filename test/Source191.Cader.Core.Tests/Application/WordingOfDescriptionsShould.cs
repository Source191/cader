using Source191.Cader.Application;
using Source191.Cader.Application.Actions;
using Source191.Cader.Application.Launch;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Core.Tests.Application;

public sealed class WordingOfDescriptionsShould
{
    private static readonly OptionalDescription Given = new OptionalDescription.Given(SessionDescription.From("Chase the flaky stock import"));

    [Fact]
    public void ShowTheWholeDescriptionOnHover() => Wording.SessionRowTip(Row() with { Description = Given }).ShouldBe("Chase the flaky stock import");

    [Fact]
    public void WrapALongOneOnHover()
    {
        string words = string.Join(' ', Enumerable.Repeat("importing", 20));

        string[] lines = Wording.SessionRowTip(Row() with { Description = new OptionalDescription.Given(SessionDescription.From(words)) }).Split('\n');

        lines.Length.ShouldBe(3);
        lines.ShouldAllBe(line => line.Length <= 80);
        string.Join(' ', lines).ShouldBe(words);
    }

    [Fact]
    public void FollowAGoneFoldersSentenceOnHover() => Wording.SessionRowTip(Row() with { Location = new SessionLocation.FolderGone("Northwind.Orders"), Description = Given }).ShouldBe("This session's folder no longer exists; d deletes the session.\nChase the flaky stock import");

    [Fact]
    public void ShowNothingOnHoverWithoutOne() => Wording.SessionRowTip(Row()).ShouldBeEmpty();

    [Fact]
    public void WordTheBox()
    {
        Wording.DescriptionTitle.ShouldBe("Describe session");
        Wording.DescriptionPrompt(Listed.As("fix-123")).ShouldBe("What fix-123 is for, kept on this machine only.\nBlank removes it.");
        Wording.DescriptionBoxCaption.ShouldBe("Description, then Enter:");
        Wording.DescriptionBoxHint.ShouldBe("Esc keeps it as it is.");
        Wording.DescriptionCaption.ShouldBe("Description (optional)");
        Wording.NameBoxCaption.ShouldBe("New name, then Enter:");
        Wording.NameBoxHint.ShouldBe("Esc keeps the current name.");
        Wording.DescriptionText(Given).ShouldBe("Chase the flaky stock import");
        Wording.DescriptionText(new OptionalDescription.None()).ShouldBeEmpty();
    }

    [Theory]
    [InlineData(SessionDescriptionProblem.Blank, "A description cannot be blank.")]
    [InlineData(SessionDescriptionProblem.TooLong, "A description is at most 200 characters.")]
    [InlineData(SessionDescriptionProblem.ControlCharacter, "A description cannot hold a control character.")]
    public void SayWhyOneIsRefused(SessionDescriptionProblem problem, string words)
    {
        Wording.Describe(new StatusMessage.InvalidDescription(problem)).ShouldBe(words);
        Wording.Describe(new WizardProblem.Refused(new LaunchProblem.InvalidDescription(problem))).ShouldBe(words);
    }

    [Fact]
    public void SayWhatBecameOfIt()
    {
        Wording.Describe(new DescribeSessionOutcome.Described(Listed.As("fix-123"))).ShouldBe("Saved what fix-123 is for.");
        Wording.Describe(new DescribeSessionOutcome.Removed(Listed.As("fix-123"))).ShouldBe("fix-123 has no description now.");
        Wording.Describe(new StatusMessage.CannotBeDescribed(Listed.As("fix-123"))).ShouldBe("fix-123 has no id a description can be kept under.");
        Wording.Describe(new StatusMessage.Working(new DescribeSession(JobId.From("81cdb0f9"), Listed.As("fix-123"), Given))).ShouldBe("Saving the description...");
    }

    private static SessionRow Row() => new(
        new Session.Background(SessionId.From("81cdb0f9-1111-2222-3333-444455556666"), JobId.From("81cdb0f9"), Listed.As("fix-123"), FolderPath.From(@"C:\repos\Northwind.Orders"), Fixtures.Noon, DisplayState.Working, new JobProcess.Running(100)),
        new SessionLocation.InRepository("Northwind.Orders", FolderPath.From(@"C:\repos\Northwind.Orders")),
        new Head.Unknown(),
        new LiveTab.None(),
        HasTranscript: true);
}