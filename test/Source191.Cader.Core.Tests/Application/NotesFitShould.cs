using Source191.Cader.Application;

namespace Source191.Cader.Core.Tests.Application;

public sealed class NotesFitShould
{
    private const string Title = "What's new in 0.21.0";

    private static readonly string Long = "    • " + string.Join(' ', Enumerable.Repeat("order", 80));

    [Theory]
    [InlineData(190)]
    [InlineData(120)]
    [InlineData(102)]
    public void BeAHundredColumnsWideAtMost(int columns)
    {
        NotesFit.For([Long], Title, columns, rows: 36).Width.ShouldBe(100);
    }

    [Theory]
    [InlineData(101, 99)]
    [InlineData(60, 58)]
    [InlineData(40, 38)]
    public void LeaveTwoColumnsOfANarrowerScreen(int columns, int width)
    {
        NotesFit.For([Long], Title, columns, rows: 36).Width.ShouldBe(width);
    }

    [Fact]
    public void BeFiftyColumnsWideForShortLines()
    {
        NotesFit.For(["0.21.0"], Title, columns: 120, rows: 36).Width.ShouldBe(50);
    }

    [Fact]
    public void BeAsWideAsItsLongestLineNeeds()
    {
        NotesFit.For(["0.21.0", new string('x', 70), "  Added"], Title, columns: 120, rows: 36).Width.ShouldBe(77);
    }

    [Fact]
    public void BeWideEnoughForItsTitle()
    {
        NotesFit.For(["0.21.0"], new string('t', 60), columns: 120, rows: 36).Width.ShouldBe(67);
    }

    [Fact]
    public void WrapTheLinesInsideItsFrame()
    {
        NotesFit fit = NotesFit.For([Long], Title, columns: 190, rows: 48);

        fit.Lines.Count.ShouldBe(6);
        fit.Lines.ShouldAllBe(line => line.Length <= 93);
    }

    [Fact]
    public void BeAsTallAsTheWrappedLinesNeed()
    {
        NotesFit.For([Long], Title, columns: 190, rows: 48).Height.ShouldBe(12);
    }

    [Fact]
    public void BeNineTenthsOfTheScreenTallAtMost()
    {
        NotesFit.For([.. Enumerable.Repeat(Long, 40)], Title, columns: 120, rows: 36).Height.ShouldBe(32);
    }

    [Fact]
    public void FitAScreenTooSmallForAnything()
    {
        NotesFit fit = NotesFit.For([Long], Title, columns: 3, rows: 2);

        fit.Width.ShouldBe(1);
        fit.Height.ShouldBe(1);
        fit.Lines.ShouldNotBeEmpty();
    }
}