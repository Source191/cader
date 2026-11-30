namespace Source191.Cader.Application;

/// <summary>
/// Wraps lines between words to a width in columns, each later line starting under the text of the first: past its leading
/// spaces and its <see cref="Wording.Bullet"/>, if it has one. A word longer than the width is cut.
/// </summary>
public static class HangingWrap
{
    /// <summary>The least width it wraps to, so every line has room for text after its indent.</summary>
    public const int Narrowest = 12;

    public static IReadOnlyList<string> Lines(IReadOnlyList<string> lines, int width)
    {
        int room = Math.Max(width, Narrowest);

        return [.. lines.SelectMany(line => Wrapped(line, room))];
    }

    private static IEnumerable<string> Wrapped(string line, int room)
    {
        int indent = Math.Min(Indent(line), room / 2);
        string rest = line;
        while (rest.Length > room)
        {
            int cut = Cut(rest, indent, room);
            yield return rest[..cut].TrimEnd();
            rest = new string(' ', indent) + rest[cut..].TrimStart();
        }

        yield return rest;
    }

    /// <summary>Where the line's text starts.</summary>
    private static int Indent(string line)
    {
        int spaces = line.Length - line.TrimStart().Length;
        string bullet = $"{Wording.Bullet} ";

        return line.AsSpan(spaces).StartsWith(bullet, StringComparison.Ordinal) ? spaces + bullet.Length : spaces;
    }

    /// <summary>The last space that leaves text on this line, or the width, one less where that would cut a surrogate pair.</summary>
    private static int Cut(string line, int indent, int room)
    {
        int space = line.LastIndexOf(' ', room);
        if (space > indent)
        {
            return space;
        }

        return char.IsHighSurrogate(line[room - 1]) ? room - 1 : room;
    }
}