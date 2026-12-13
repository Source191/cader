using Source191.Cader.Domain;
using System.Collections.Immutable;

namespace Source191.Cader.Application.Views;

/// <summary>The tidy-up dialog's state: its lines, the keys of the ticked items, and the index of the selected line, always an item.</summary>
public sealed record TidyUpState(IReadOnlyList<TidyLine> Lines, ImmutableHashSet<string> Ticked, int Selected)
{
    /// <summary>Every line that loses nothing starts ticked; the first item is selected.</summary>
    public static TidyUpState Open(IReadOnlyList<TidyLine> lines) => new(
        lines,
        [.. lines.OfType<TidyLine.Item>().Where(item => item.Verdict is TidyVerdict.Ready).Select(item => item.Key)],
        lines.ToList().FindIndex(line => line is TidyLine.Item));
}