namespace Source191.Cader.Application;

/// <summary>How the What's new dialog fits a screen: its size and its lines, wrapped to it, worked out together because the height depends on how many there are.</summary>
public sealed record NotesFit(int Width, int Height, IReadOnlyList<string> Lines)
{
    private const int Widest = 100;
    private const int Usual = 50;

    /// <summary>The frame, the space either side of the text, the shadow and the scroll bar's column with a space before it, kept free so the lines never wrap again when it shows.</summary>
    private const int ColumnsAround = 7;

    /// <summary>The frame, the buttons and the shadow.</summary>
    private const int RowsAround = 6;

    public static NotesFit For(IReadOnlyList<string> lines, string title, int columns, int rows)
    {
        int wanted = Math.Max(lines.Max(line => line.Length), title.Length) + ColumnsAround;
        int width = Math.Max(Math.Min(Math.Max(wanted, Usual), Math.Min(Widest, columns - 2)), 1);
        IReadOnlyList<string> wrapped = HangingWrap.Lines(lines, width - ColumnsAround);

        return new NotesFit(width, Math.Max(Math.Min(wrapped.Count + RowsAround, rows * 9 / 10), 1), wrapped);
    }
}