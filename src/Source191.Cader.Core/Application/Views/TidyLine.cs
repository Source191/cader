using Source191.Cader.Domain;

namespace Source191.Cader.Application.Views;

/// <summary>A line of the tidy-up dialog: a heading the selection steps over, or an item with what removing it would cost and what it removes.</summary>
public closed record TidyLine
{
    public sealed record Heading(TidyGroup Group) : TidyLine;

    /// <summary>An item keyed as its row is (or by its session's job), named by the folder, branch or session it shows and is sorted by.</summary>
    public sealed record Item(string Key, TidyGroup Group, string Name, TidyVerdict Verdict, TidyTarget Target) : TidyLine;
}