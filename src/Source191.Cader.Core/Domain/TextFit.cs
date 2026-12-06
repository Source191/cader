namespace Source191.Cader.Domain;

/// <summary>Fits text into a cell's width. Widths are UTF-16 characters, as everywhere in the console's cells; a surrogate pair is never cut in half, so a cut may leave the text one short.</summary>
public static class TextFit
{
    public const string Ellipsis = "…";

    /// <summary>A character, the ellipsis and a character: the least an elision can show.</summary>
    private const int LeastElided = 3;

    /// <summary>The text within <paramref name="width"/> characters: whole when it fits, else its start and an ellipsis, and nothing at width zero.</summary>
    public static string CutEnd(string text, int width)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(width);

        return (text.Length <= width, width) switch
        {
            (true, _) => text,
            (_, 0) => string.Empty,
            _ => Start(text, width - Ellipsis.Length) + Ellipsis,
        };
    }

    /// <summary>
    /// The text within <paramref name="width"/> characters: whole when it fits, else its start and its end around an ellipsis
    /// (the odd character kept at the start), and below three characters cut at its end with no ellipsis.
    /// </summary>
    public static string ElideMiddle(string text, int width)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(width);

        if (text.Length <= width)
        {
            return text;
        }

        if (width < LeastElided)
        {
            return Start(text, width);
        }

        int kept = width - Ellipsis.Length;
        int head = (kept + 1) / 2;

        return Start(text, head) + Ellipsis + End(text, kept - head);
    }

    /// <summary>The first <paramref name="length"/> characters, one fewer where the last would be half of a surrogate pair (an emoji).</summary>
    private static string Start(string text, int length) => length > 0 && char.IsHighSurrogate(text[length - 1]) ? text[..(length - 1)] : text[..length];

    /// <summary>
    /// The last <paramref name="length"/> characters, one fewer where the first would be half of a surrogate pair. Only an
    /// elision of at least three characters keeps an end, so it is always at least one character.
    /// </summary>
    private static string End(string text, int length) => char.IsLowSurrogate(text[^length]) ? text[^(length - 1)..] : text[^length..];
}