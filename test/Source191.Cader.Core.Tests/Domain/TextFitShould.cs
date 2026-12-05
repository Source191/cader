using Source191.Cader.Domain;

namespace Source191.Cader.Core.Tests.Domain;

public sealed class TextFitShould
{
    [Theory]
    [InlineData("ab\U0001F600cdefgh", 7, "ab…fgh")]
    [InlineData("abcdef\U0001F600hi", 7, "abc…hi")]
    [InlineData("\U0001F600a", 1, "")]
    public void NeverCutACharacterOutsideTheBasicPlaneInHalf(string text, int width, string expected)
    {
        TextFit.ElideMiddle(text, width).ShouldBe(expected);
    }

    [Fact]
    public void NeverCutACharacterOutsideTheBasicPlaneInHalfAtTheEnd()
    {
        TextFit.CutEnd("ab\U0001F600cd", 4).ShouldBe("ab…");
    }

    [Fact]
    public void KeepTheOddCharacterAtTheHead()
    {
        TextFit.ElideMiddle("Northwind.Orders", 10).ShouldBe("North…ders");
    }

    [Fact]
    public void ReturnTextThatFits()
    {
        TextFit.ElideMiddle("Northwind", 9).ShouldBe("Northwind");
        TextFit.ElideMiddle("Northwind", 20).ShouldBe("Northwind");
    }

    [Theory]
    [InlineData(0, "")]
    [InlineData(1, "N")]
    [InlineData(2, "No")]
    public void CutWithoutAnEllipsisBelowThree(int width, string expected)
    {
        TextFit.ElideMiddle("Northwind.Orders", width).ShouldBe(expected);
    }

    [Fact]
    public void ShowACharacterEachSideAtWidthThree()
    {
        TextFit.ElideMiddle("Northwind.Orders", 3).ShouldBe("N…s");
    }

    [Fact]
    public void RefuseANegativeWidth()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => TextFit.ElideMiddle("Northwind", -1)).ParamName.ShouldBe("width");
        Should.Throw<ArgumentOutOfRangeException>(() => TextFit.CutEnd("Northwind", -1)).ParamName.ShouldBe("width");
    }

    [Theory]
    [InlineData(22, "northwind-orders-spike")]
    [InlineData(21, "northwind-orders-spi…")]
    [InlineData(10, "northwind…")]
    [InlineData(1, "…")]
    [InlineData(0, "")]
    public void CutAtTheEndWithAnEllipsis(int width, string expected)
    {
        TextFit.CutEnd("northwind-orders-spike", width).ShouldBe(expected);
    }
}