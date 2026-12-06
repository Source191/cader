using Source191.Cader.Tui;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;

namespace Source191.Cader.Core.Tests.Tui;

public sealed class ColumnFitsShould
{
    [Fact]
    public void CapAColumnAtItsCellsWithAnEllipsis()
    {
        ColumnStyle style = new();

        ColumnFits.Apply(style, new ColumnFit.Capped(28));

        style.MaxWidth.ShouldBe(28);
        style.TruncationIndicator.ShouldBe("…");
    }

    [Fact]
    public void RightAlignAColumn()
    {
        ColumnStyle style = new();

        ColumnFits.Apply(style, new ColumnFit.RightAligned());

        style.Alignment.ShouldBe(Alignment.End);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void LeaveNaturalAndElasticUnstyled(bool natural)
    {
        ColumnStyle style = new();
        ColumnStyle fresh = new();

        ColumnFits.Apply(style, natural ? new ColumnFit.Natural() : new ColumnFit.Elastic());

        style.Alignment.ShouldBe(fresh.Alignment);
        style.MaxWidth.ShouldBe(fresh.MaxWidth);
        style.TruncationIndicator.ShouldBe(fresh.TruncationIndicator);
    }
}