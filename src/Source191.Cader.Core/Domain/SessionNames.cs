namespace Source191.Cader.Domain;

/// <summary>The names of the sessions in one folder, compared by their names in order, so two lists of the same sessions are equal.</summary>
public sealed record SessionNames(IReadOnlyList<ListedName> Names)
{
    public static readonly SessionNames None = new([]);

    public int Count => Names.Count;

    public bool Equals(SessionNames? other) => other is not null && Names.SequenceEqual(other.Names);

    public override int GetHashCode() => Names.Count;
}