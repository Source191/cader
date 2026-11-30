using System.Diagnostics.CodeAnalysis;

namespace Source191.Cader.Domain;

/// <summary>
/// What a person says a session is for: one line of 1 to 200 characters with no surrounding spaces and no control
/// characters. It stays on the machine: nothing logs it, reports it or gives it to Claude Code.
/// </summary>
public sealed record SessionDescription : ITextValue<SessionDescription>
{
    public const int MostCharacters = 200;

    private static readonly char[] Breaks = ['\r', '\n', '\t'];

    private SessionDescription(string text)
    {
        if (text != text.Trim() || HasProblem(text, out _))
        {
            throw new ArgumentException("Not a session description.", nameof(text));
        }

        Value = text;
    }

    public static SessionDescription From(string text) => new(text);

    public string Value { get; }

    /// <summary>Checks typed text, its line breaks and tabs made single spaces and its ends trimmed: refused when blank, longer than <see cref="MostCharacters"/> or holding a control character.</summary>
    public static SessionDescriptionValidation Validate(string text)
    {
        string line = string.Join(' ', text.Split(Breaks, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

        return HasProblem(line, out SessionDescriptionProblem problem)
            ? new SessionDescriptionValidation.Refused(problem)
            : new SessionDescriptionValidation.Valid(SessionDescription.From(line));
    }

    public static bool TryParse(string? text, [MaybeNullWhen(false)] out SessionDescription value)
    {
        value = text is not null && text == text.Trim() && !HasProblem(text, out _) ? SessionDescription.From(text) : null;
        return value is not null;
    }

    public override string ToString() => Value;

    private static bool HasProblem(string text, out SessionDescriptionProblem problem)
    {
        (bool refused, problem) = text switch
        {
            { Length: 0 } => (true, SessionDescriptionProblem.Blank),
            { Length: > MostCharacters } => (true, SessionDescriptionProblem.TooLong),
            _ when text.Any(char.IsControl) => (true, SessionDescriptionProblem.ControlCharacter),
            _ => (false, default(SessionDescriptionProblem)),
        };

        return refused;
    }
}