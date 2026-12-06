using Source191.Cader.Application.Views;

namespace Source191.Cader.Core.Tests.Application.Views;

public sealed class WizardFitShould
{
    [Theory]
    [InlineData(120, 36, 34, 9)]
    [InlineData(120, 30, 28, 3)]
    [InlineData(80, 36, 34, 9)]
    [InlineData(80, 26, 26, 1)]
    public void FitTheOverviewWizardWithTheListRowsTheScreenAllows(int columns, int rows, int height, int listRows)
    {
        WizardFit.For(screenColumns: columns, screenRows: rows, chooser: true).ShouldBe(new WizardFit.Fits(Width: 80, Height: height, ListRows: listRows));
    }

    [Fact]
    public void KeepAMarginOfUpToTwoRows()
    {
        Height(screenRows: 26).ShouldBe(26);
        Height(screenRows: 27).ShouldBe(26);
        Height(screenRows: 28).ShouldBe(26);
        Height(screenRows: 50).ShouldBe(48);
    }

    [Theory]
    [MemberData(nameof(ScreenRows))]
    public void NeverShrinkAsTheScreenGrows(int screenRows)
    {
        Height(screenRows + 1).ShouldBeGreaterThanOrEqualTo(Height(screenRows));
    }

    [Fact]
    public void RefuseBelowItsMinimum()
    {
        WizardFit.TooSmall needed = new(NeededColumns: 80, NeededRows: 26);

        WizardFit.For(screenColumns: 79, screenRows: 36, chooser: true).ShouldBe(needed);
        WizardFit.For(screenColumns: 120, screenRows: 25, chooser: true).ShouldBe(needed);
    }

    [Fact]
    public void FitTheFixedFolderWizardAt84By17()
    {
        WizardFit.Fits fixedSize = new(Width: 84, Height: 17, ListRows: 0);

        WizardFit.For(screenColumns: 84, screenRows: 17, chooser: false).ShouldBe(fixedSize);
        WizardFit.For(screenColumns: 120, screenRows: 36, chooser: false).ShouldBe(fixedSize);
    }

    [Fact]
    public void RefuseTheFixedFolderWizardBelow84By17()
    {
        WizardFit.TooSmall needed = new(NeededColumns: 84, NeededRows: 17);

        WizardFit.For(screenColumns: 83, screenRows: 36, chooser: false).ShouldBe(needed);
        WizardFit.For(screenColumns: 120, screenRows: 16, chooser: false).ShouldBe(needed);
    }

    public static TheoryData<int> ScreenRows() => [.. Enumerable.Range(26, 25)];

    private static int Height(int screenRows)
    {
        WizardFit fit = WizardFit.For(screenColumns: 120, screenRows, chooser: true);

        return fit.ShouldBeOfType<WizardFit.Fits>().Height;
    }
}