using Source191.Cader.Application.Actions;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;

namespace Source191.Cader.Application;

/// <summary>The words around a session's description: its box, its line in the pane and its tooltip.</summary>
public static partial class Wording
{
    /// <summary>The widest line of a description's tooltip.</summary>
    private const int DescriptionTipWidth = 80;

    public static string DescriptionCaption => "Description (optional)";

    public static string DescriptionTitle => "Describe session";

    public static string DescriptionPrompt(ListedName name) => $"""
        What {Name(name)} is for, kept on this machine only.
        Blank removes it.
        """.ReplaceLineEndings("\n");

    public static string DescriptionBoxCaption => "Description, then Enter:";

    public static string DescriptionBoxHint => "Esc keeps it as it is.";

    /// <summary>The box of a rename's dialog, a session's or an account's.</summary>
    public static string NameBoxCaption => "New name, then Enter:";

    public static string NameBoxHint => "Esc keeps the current name.";

    /// <summary>A description's text, or none.</summary>
    public static string DescriptionText(OptionalDescription description) => description switch
    {
        OptionalDescription.Given given => given.Description.Value,
        OptionalDescription.None => string.Empty,
    };

    private static string Describe(SessionDescriptionProblem problem) => problem switch
    {
        SessionDescriptionProblem.Blank => "A description cannot be blank.",
        SessionDescriptionProblem.TooLong => $"A description is at most {SessionDescription.MostCharacters} characters.",
        SessionDescriptionProblem.ControlCharacter => "A description cannot hold a control character.",
    };

    private static string Describe(DescribeSessionOutcome outcome) => outcome switch
    {
        DescribeSessionOutcome.Described described => $"Saved what {Name(described.Name)} is for.",
        DescribeSessionOutcome.Removed removed => $"{Name(removed.Name)} has no description now.",
    };

    private static string DescriptionLine(OptionalDescription description) => description switch
    {
        OptionalDescription.Given given => given.Description.Value,
        OptionalDescription.None => "none (i adds one)",
    };

    private static IEnumerable<string> DescriptionTip(OptionalDescription description) => description switch
    {
        OptionalDescription.Given given => StatusLayout.Rows(given.Description.Value, DescriptionTipWidth),
        OptionalDescription.None => [],
    };
}