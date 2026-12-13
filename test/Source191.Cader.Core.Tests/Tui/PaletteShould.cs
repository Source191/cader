using Source191.Cader.Application;
using Source191.Cader.Domain;
using Source191.Cader.TestDoubles;
using Source191.Cader.Tui;
using Terminal.Gui.Drawing;

namespace Source191.Cader.Core.Tests.Tui;

public sealed class PaletteShould
{
    [Fact]
    public void DrawFieldTextAtLeastFourAndAHalfToOneFromItsBackground()
    {
        ContrastRatio(Palette.White, Palette.FieldBackground).ShouldBeGreaterThanOrEqualTo(4.5);
    }

    [Fact]
    public void SetAFieldAtLeastThreeToOneApartFromTheConsolesBackground()
    {
        ContrastRatio(Palette.FieldBackground, Palette.Background).ShouldBeGreaterThanOrEqualTo(3.0);
    }

    [Fact]
    public void HandOutOneSchemePerColour()
    {
        Palette.Plain(Palette.Amber).ShouldBeSameAs(Palette.Plain(Palette.Amber));
        Palette.SelectedRow(Palette.Amber).ShouldBeSameAs(Palette.SelectedRow(Palette.Amber));

        long allocated = Allocations.Of(() =>
        {
            Palette.Plain(Palette.Amber);
            Palette.SelectedRow(Palette.Amber);
        });

        allocated.ShouldBe(0);
    }

    /// <summary>The WCAG 2.2 contrast ratio between two colours, from their relative luminance.</summary>
    public static TheoryData<string, Color> TextColours => new()
    {
        { "White", Palette.White },
        { "Amber", Palette.Amber },
        { "Cyan", Palette.Cyan },
        { "Green", Palette.Green },
        { "Red", Palette.Red },
        { "Grey", Palette.Grey },
        { "Orange", Palette.Orange },
        { "Blue", Palette.Blue },
    };

    [Theory]
    [MemberData(nameof(TextColours))]
    public void DrawEveryTextColourAtLeastFourAndAHalfToOneFromTheBackground(string name, Color colour)
    {
        ContrastRatio(colour, Palette.Background).ShouldBeGreaterThanOrEqualTo(4.5, name);
    }

    public static TheoryData<DisplayStateKind, Color> StateColours => new()
    {
        { DisplayStateKind.Working, new Color(0, 183, 195) },
        { DisplayStateKind.NeedsInput, new Color(255, 185, 0) },
        { DisplayStateKind.Idle, new Color(230, 230, 230) },
        { DisplayStateKind.Completed, new Color(22, 198, 12) },
        { DisplayStateKind.Failed, new Color(231, 72, 86) },
        { DisplayStateKind.Stopped, new Color(134, 129, 128) },
        { DisplayStateKind.Unknown, new Color(134, 129, 128) },
    };

    [Theory]
    [MemberData(nameof(StateColours))]
    public void ColourEachStateAsTheKeySays(DisplayStateKind kind, Color colour)
    {
        Palette.ForState(kind).ShouldBe(colour);
    }

    public static TheoryData<TextTone, Color> ToneColours => new()
    {
        { TextTone.Plain, new Color(230, 230, 230) },
        { TextTone.Amber, new Color(255, 185, 0) },
        { TextTone.Cyan, new Color(0, 183, 195) },
        { TextTone.Green, new Color(22, 198, 12) },
        { TextTone.Red, new Color(231, 72, 86) },
        { TextTone.Grey, new Color(134, 129, 128) },
        { TextTone.Orange, new Color(247, 99, 12) },
    };

    [Theory]
    [MemberData(nameof(ToneColours))]
    public void ColourEachTone(TextTone tone, Color colour)
    {
        Palette.ForTone(tone).ShouldBe(colour);
    }
    private static double ContrastRatio(Color first, Color second)
    {
        double lighter = Math.Max(Luminance(first), Luminance(second));
        double darker = Math.Min(Luminance(first), Luminance(second));

        return (lighter + 0.05) / (darker + 0.05);
    }

    private static double Luminance(Color colour) => (0.2126 * Linear(colour.R)) + (0.7152 * Linear(colour.G)) + (0.0722 * Linear(colour.B));

    private static double Linear(byte channel)
    {
        double value = channel / 255.0;

        return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
    }
}