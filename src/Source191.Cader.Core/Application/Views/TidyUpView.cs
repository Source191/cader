using Source191.Cader.Domain;

namespace Source191.Cader.Application.Views;

/// <summary>
/// The tidy-up dialog's rules as a pure function of state and input; the dialog only binds its list to it. The
/// selection lands only on items, a page move passing a heading in the direction it goes, and a line that needs force
/// or cannot be removed is never ticked.
/// </summary>
public static class TidyUpView
{
    public static TidyUpUpdate Reduce(TidyUpState state, TidyUpInput input) => input switch
    {
        TidyUpInput.Up => Moved(state, ItemAtOrBefore(state, state.Selected - 1, state.Selected)),
        TidyUpInput.Down => Moved(state, ItemAtOrAfter(state, state.Selected + 1, state.Selected)),
        TidyUpInput.PageUp page => Moved(state, ItemAtOrBefore(state, state.Selected - page.Rows, FirstItem(state))),
        TidyUpInput.PageDown page => Moved(state, ItemAtOrAfter(state, state.Selected + page.Rows, LastItem(state))),
        TidyUpInput.Selected clicked => Moved(state, clicked.Index >= 0 && clicked.Index < state.Lines.Count && state.Lines[clicked.Index] is TidyLine.Item ? clicked.Index : state.Selected),
        TidyUpInput.Toggle => Toggled(state),
        TidyUpInput.Confirm => Confirmed(state),
        TidyUpInput.Cancel => new TidyUpUpdate(state, new TidyUpEffect.Close()),
    };

    private static TidyUpUpdate Moved(TidyUpState state, int selected) => new(state with { Selected = selected }, new TidyUpEffect.None());

    private static TidyUpUpdate Toggled(TidyUpState state)
    {
        if (state.Lines[state.Selected] is not TidyLine.Item { Verdict: not TidyVerdict.Blocked } item)
        {
            return new TidyUpUpdate(state, new TidyUpEffect.None());
        }

        return new TidyUpUpdate(state with { Ticked = state.Ticked.Contains(item.Key) ? state.Ticked.Remove(item.Key) : state.Ticked.Add(item.Key) }, new TidyUpEffect.None());
    }

    private static TidyUpUpdate Confirmed(TidyUpState state)
    {
        TidyLine.Item[] ticked = [.. state.Lines.OfType<TidyLine.Item>().Where(item => state.Ticked.Contains(item.Key))];

        return new TidyUpUpdate(state, ticked.Length == 0 ? new TidyUpEffect.NothingTicked() : new TidyUpEffect.Remove(ticked));
    }

    private static int ItemAtOrBefore(TidyUpState state, int index, int otherwise) =>
        Enumerable.Range(0, Math.Clamp(index + 1, 0, state.Lines.Count)).Reverse().Where(at => state.Lines[at] is TidyLine.Item).DefaultIfEmpty(otherwise).First();

    private static int ItemAtOrAfter(TidyUpState state, int index, int otherwise)
    {
        int from = Math.Clamp(index, 0, state.Lines.Count);

        return Enumerable.Range(from, state.Lines.Count - from).Where(at => state.Lines[at] is TidyLine.Item).DefaultIfEmpty(otherwise).First();
    }

    private static int FirstItem(TidyUpState state) => ItemAtOrAfter(state, 0, state.Selected);

    private static int LastItem(TidyUpState state) => ItemAtOrBefore(state, state.Lines.Count - 1, state.Selected);
}