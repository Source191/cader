using Source191.Cader.Application;

namespace Source191.Cader.Core.Tests.Application;

public sealed class HangingWrapShould
{
    private const string Entry = "    • A supplier's orders are listed under its own heading, with the newest first and the paid ones last (#171)";

    [Fact]
    public void LeaveALineThatFitsAsItIs()
    {
        HangingWrap.Lines(["0.21.0", string.Empty, "  Added"], 40).ShouldBe(["0.21.0", string.Empty, "  Added"]);
    }

    [Fact]
    public void LeaveALineExactlyAsWideAsTheBox()
    {
        HangingWrap.Lines(["twelve chars"], 12).ShouldBe(["twelve chars"]);
    }

    [Fact]
    public void StartABulletsLaterLinesUnderItsText()
    {
        HangingWrap.Lines([Entry], 48).ShouldBe(
        [
            "    • A supplier's orders are listed under its",
            "      own heading, with the newest first and the",
            "      paid ones last (#171)",
        ]);
    }

    [Fact]
    public void StartAPlainLinesLaterLinesUnderItsFirst()
    {
        HangingWrap.Lines(["  No changes you would notice."], 20).ShouldBe(["  No changes you", "  would notice."]);
    }

    [Fact]
    public void KeepTheOrderOfTheLines()
    {
        HangingWrap.Lines(["0.21.0", Entry, "0.20.0"], 80).ShouldBe(["0.21.0", "    • A supplier's orders are listed under its own heading, with the newest", "      first and the paid ones last (#171)", "0.20.0"]);
    }

    [Fact]
    public void CutAWordLongerThanTheBox()
    {
        HangingWrap.Lines(["  • https://northwind.example/orders/latest"], 20).ShouldBe(["  • https://northwin", "    d.example/orders", "    /latest"]);
    }

    [Fact]
    public void HangLaterLinesNoFurtherInThanHalfTheBox()
    {
        HangingWrap.Lines(["        ab cd ef"], 12).ShouldBe(["        ab", "      cd ef"]);
    }

    [Fact]
    public void CutALongWordOnTheFirstLineRatherThanLeaveItBlank()
    {
        HangingWrap.Lines(["       abcdefghijkl"], 12).ShouldBe(["       abcde", "      fghijk", "      l"]);
    }

    [Fact]
    public void NeverCutASurrogatePair()
    {
        HangingWrap.Lines([new string('x', 19) + "😀"], 20).ShouldBe([new string('x', 19), "😀"]);
    }

    [Theory]
    [InlineData(-5)]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(10)]
    [InlineData(37)]
    [InlineData(94)]
    public void LoseNoTextAtAnyWidth(int width)
    {
        IReadOnlyList<string> lines = HangingWrap.Lines([Entry], width);

        lines.ShouldAllBe(line => line.Length <= Math.Max(width, HangingWrap.Narrowest));
        string.Concat(lines).Replace(" ", string.Empty, StringComparison.Ordinal).ShouldBe(Entry.Replace(" ", string.Empty, StringComparison.Ordinal));
    }
}