using System.Diagnostics.CodeAnalysis;

namespace Source191.Cader.Application.Diagnostics;

/// <summary>Turns the Claude Code version text the settings row shows into a number, so a diagnostic record never holds the text itself.</summary>
public static class ClaudeVersion
{
    /// <summary>What starts a prerelease's label or build metadata.</summary>
    private static readonly char[] LabelMarks = ['-', '+'];

    /// <summary>The release part only: a prerelease's label (<c>2.2.0-beta.1</c>) or build metadata is left off, as <see cref="Version"/> has no place for it.</summary>
    public static bool TryParse(string? text, [MaybeNullWhen(false)] out Version version) => Version.TryParse(text?.Split(LabelMarks)[0], out version);
}