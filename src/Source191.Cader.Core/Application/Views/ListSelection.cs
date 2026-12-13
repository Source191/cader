using Source191.Cader.Domain;

using System.Diagnostics.CodeAnalysis;

namespace Source191.Cader.Application.Views;

/// <summary>
/// The part of a table view that every table view has: the rows, which one is selected (by key, so it survives a
/// refresh that reorders rows), the filter being typed, and whether the first load has arrived. Every operation is a
/// pure function returning the next selection; the views compose it and add what is theirs.
/// </summary>
public sealed record ListSelection<TRow>(
    ListPolicy<TRow> Policy,
    IReadOnlyList<TRow> Rows,
    string? SelectedKey,
    RowFilter Filter,
    bool FilterEditing,
    bool Loaded)
{
    public IReadOnlyList<TRow> Visible() => [.. Policy.Order(Rows.Where(row => Filter.Matches(Policy.FilterFields(row))))];

    public TRow? Selected => Visible().FirstOrDefault(IsSelected);

    /// <summary>The visible rows the selection may rest on, in table order.</summary>
    private IReadOnlyList<TRow> Choosable() => [.. Visible().Where(Policy.Selectable)];

    /// <summary>What the table's title says: how many rows show of how many, the filter if one is set, and the selected row's label.</summary>
    public TableTitle Title(string noun, Func<TRow, string> labelOf)
    {
        TRow? current = Selected;

        return new TableTitle(noun, Choosable().Count, Rows.Count(Policy.Selectable), Filter.Text, current is null ? null : labelOf(current));
    }

    /// <summary>
    /// New rows keep the selected key when it is still visible, otherwise the selectable row nearest its position; the
    /// first load selects the first selectable row.
    /// </summary>
    public ListSelection<TRow> Load(IReadOnlyList<TRow> rows) => WithRows(rows, loaded: true);

    /// <summary>The rows a load still running has read so far, the selection kept as <see cref="Load"/> keeps it, and whether the list is loaded left as it was.</summary>
    public ListSelection<TRow> LoadSoFar(IReadOnlyList<TRow> rows) => WithRows(rows, Loaded);

    private ListSelection<TRow> WithRows(IReadOnlyList<TRow> rows, bool loaded)
    {
        int previousIndex = IndexOfSelected();
        ListSelection<TRow> withRows = this with { Rows = rows, Loaded = loaded };
        if (withRows.Selected is not null)
        {
            return withRows;
        }

        IReadOnlyList<TRow> visible = withRows.Visible();
        List<int> choosable = [.. Enumerable.Range(0, visible.Count).Where(index => Policy.Selectable(visible[index]))];
        if (choosable.Count == 0)
        {
            return withRows with { SelectedKey = null };
        }

        int nearest = choosable.MinBy(index => Math.Abs(index - previousIndex));

        return withRows with { SelectedKey = Policy.KeyOf(visible[nearest]) };
    }

    /// <summary>Moves the selection by this many selectable rows, stepping over the rest and staying put at either end.</summary>
    public ListSelection<TRow> Move(int delta)
    {
        IReadOnlyList<TRow> choosable = Choosable();
        if (choosable.Count == 0)
        {
            return this;
        }

        int position = Math.Max(choosable.ToList().FindIndex(IsSelected), 0);
        int index = Math.Clamp(position + delta, 0, choosable.Count - 1);

        return this with { SelectedKey = Policy.KeyOf(choosable[index]) };
    }

    /// <summary>Moves the selection to the next selectable row after the selected one that is wanted, in table order and wrapping to the top; false when no row is.</summary>
    public bool TryMoveToNext(Func<TRow, bool> wanted, [MaybeNullWhen(false)] out ListSelection<TRow> moved)
    {
        IReadOnlyList<TRow> choosable = Choosable();
        int position = Math.Max(choosable.ToList().FindIndex(IsSelected), 0);
        TRow? next = choosable.Skip(position + 1).Concat(choosable.Take(position + 1)).FirstOrDefault(wanted);
        moved = next is null ? null : this with { SelectedKey = Policy.KeyOf(next) };

        return moved is not null;
    }

    public ListSelection<TRow> StartFilter() => this with { FilterEditing = true, Filter = RowFilter.None };

    public ListSelection<TRow> ClearFilter() => (this with { FilterEditing = false, Filter = RowFilter.None }).Reselect();

    /// <summary>A key typed while the filter is being edited: Enter keeps it, Escape clears it, the rest edit the text and keep a row selected.</summary>
    public ListSelection<TRow> EditFilter(Key key)
    {
        return key.Name switch
        {
            KeyName.Enter => this with { FilterEditing = false },
            KeyName.Escape => ClearFilter(),
            KeyName.Backspace => (this with { Filter = new RowFilter(Filter.Text[..Math.Max(0, Filter.Text.Length - 1)]) }).Reselect(),
            KeyName.Character => (this with { Filter = new RowFilter(Filter.Text + key.Character) }).Reselect(),
            KeyName.Up => this,
            KeyName.Down => this,
            KeyName.Left => this,
            KeyName.Right => this,
            KeyName.F5 => this,
        };
    }

    /// <summary>Selects the selectable row with this key when there is one; a filter that would hide it is cleared so it shows.</summary>
    public ListSelection<TRow> Select(string key)
    {
        if (!Rows.Any(row => Policy.Selectable(row) && string.Equals(Policy.KeyOf(row), key, Policy.KeyComparison)))
        {
            return this;
        }

        ListSelection<TRow> selected = this with { SelectedKey = key };

        return selected.Selected is null
            ? selected with { Filter = RowFilter.None, FilterEditing = false }
            : selected;
    }

    /// <summary>The same rows loaded again, keeping whether the first load has arrived: a visible selection stays, a hidden one moves to the nearest row.</summary>
    private ListSelection<TRow> Reselect() => Load(Rows) with { Loaded = Loaded };

    private int IndexOfSelected() => Math.Max(Visible().ToList().FindIndex(IsSelected), 0);

    private bool IsSelected(TRow row) => SelectedKey is not null && string.Equals(Policy.KeyOf(row), SelectedKey, Policy.KeyComparison);
}