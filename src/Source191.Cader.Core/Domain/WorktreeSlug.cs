using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace Source191.Cader.Domain;

/// <summary>
/// The part of a worktree's folder and branch that comes from a session name: lower case, each run of anything but
/// ASCII letters and digits a hyphen, and no hyphen at either end; at most 40 characters, and never a Windows device name. Derived rather than parsed, so a name with no ASCII
/// letters or digits has none.
/// </summary>
public sealed partial record WorktreeSlug : ITextValue<WorktreeSlug>
{
    /// <summary>The slug of text known to hold letters or digits; throws otherwise.</summary>
    private WorktreeSlug(string text)
    {
        string slug = Slugged(text);
        if (slug.Length == 0)
        {
            throw new ArgumentException($"'{text}' has no letters or digits to make a worktree slug from.", nameof(text));
        }

        Value = slug;
    }

    public static WorktreeSlug From(string text) => new(text);

    public string Value { get; }

    /// <summary>The slug of a name being typed or planned; false when it has no letters or digits.</summary>
    public static bool TryParse(string? text, [MaybeNullWhen(false)] out WorktreeSlug value)
    {
        value = text is not null && Slugged(text).Length > 0 ? WorktreeSlug.From(text) : null;
        return value is not null;
    }

    /// <summary>The longest a slug is: a worktree's folder adds it to the repository's name under the worktree root, and Windows paths stop at 260 characters.</summary>
    private const int Longest = 40;

    /// <summary>The names Windows keeps for devices, which git cannot create as a branch (checked 5 December 2026, git 2.56.1.windows.2).</summary>
    private static readonly HashSet<string> DeviceNames = ["con", "prn", "aux", "nul", "com1", "com2", "com3", "com4", "com5", "com6", "com7", "com8", "com9", "lpt1", "lpt2", "lpt3", "lpt4", "lpt5", "lpt6", "lpt7", "lpt8", "lpt9"];

    private static string Slugged(string text)
    {
        string slug = Shortened(NonAlphanumericRuns().Replace(text.ToLowerInvariant(), "-").Trim('-'));

        return DeviceNames.Contains(slug) ? $"{slug}-session" : slug;
    }

    /// <summary>At most <see cref="Longest"/> characters, cut at the last hyphen that leaves some, or else at the limit.</summary>
    private static string Shortened(string slug)
    {
        if (slug.Length <= Longest)
        {
            return slug;
        }

        int hyphen = slug.LastIndexOf('-', Longest);

        return hyphen is -1 ? slug[..Longest] : slug[..hyphen];
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NonAlphanumericRuns();
}