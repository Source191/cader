using System.Diagnostics.CodeAnalysis;

namespace Source191.Cader.Domain;

/// <summary>
/// A launch draft's id: a Guid written as 32 lower-case hex digits, so it names the draft's file and is the one thing the
/// trust tab's script is given, never anything typed.
/// </summary>
public sealed record DraftId : ITextValue<DraftId>
{
    private const string Format = "N";

    private DraftId(string text)
    {
        if (!IsDraftId(text))
        {
            throw new ArgumentException($"{text} is not a draft id: 32 hex digits.", nameof(text));
        }

        Value = text;
    }

    public static DraftId New() => new(Guid.NewGuid().ToString(Format));

    public static DraftId From(string text) => new(text);

    public string Value { get; }

    /// <summary>A draft id from outside the program (a file name, the command line); false when it is not one.</summary>
    public static bool TryParse(string? text, [MaybeNullWhen(false)] out DraftId value)
    {
        value = text is not null && IsDraftId(text) ? DraftId.From(text) : null;
        return value is not null;
    }

    public override string ToString() => Value;

    private static bool IsDraftId(string text) => Guid.TryParseExact(text, Format, out _);
}
