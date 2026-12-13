using Source191.Cader.Domain;

namespace Source191.Cader.Application.Reporting;

/// <summary>
/// The diagnostics a problem report carries, built once so the dialog's preview and the opened page hold the same text.
/// Each line knows when it may be left out to fit the page's address: the environment, the headings and the crash
/// itself never; the crash file's earlier lines first, then ordinary events oldest first, then the counts of runs that
/// exited 0, then failures and the other counts oldest first.
/// </summary>
public sealed class ProblemReport
{
    /// <summary>Under GitHub's limit of about 8 KB, and under what Windows can pass to the browser once Desktop has encoded it.</summary>
    public const int AddressLimit = 7500;

    /// <summary>A title as long as one can be, of the ASCII character that escapes longest.</summary>
    private static readonly ReportTitle LongestTitle = ReportTitle.From(new string('%', ReportTitle.MostCharacters));

    private readonly IReadOnlyList<ReportLine> lines;

    internal ProblemReport(IReadOnlyList<ReportLine> lines, bool hasCrash)
    {
        this.lines = lines;
        HasCrash = hasCrash;
    }

    public bool HasCrash { get; }

    public string Text => Join(lines);

    /// <summary>
    /// The text the dialog previews and the page is filled in with: fitted with room for the longest title, so it does not
    /// change as the title is typed. Only a long title of characters outside ASCII can need more room.
    /// </summary>
    public string Fitted => FitWithin(LongestTitle, AddressLimit);

    /// <summary>The text with lines left out, in order, until the address for this title is at most <paramref name="limit"/> characters.</summary>
    public string FitWithin(ReportTitle title, int limit)
    {
        List<ReportLine> kept = [.. lines];
        Queue<ReportLine> droppable = new(lines.Where(line => line.Drop != ReportLine.Never).OrderBy(line => line.Drop));
        int dropped = 0;
        string text = Join(kept);
        while (ProblemReportAddress.Length(title, text) > limit && droppable.TryDequeue(out ReportLine? next))
        {
            kept.Remove(next);
            dropped++;
            text = Join(kept) + LeftOut(dropped);
        }

        return ProblemReportAddress.Length(title, text) <= limit ? text : Cut(title, text, limit);
    }

    /// <summary>
    /// The longest start of the text whose address, with the note that it was cut, is at most <paramref name="limit"/>
    /// characters: for when the lines that are never left out (a crash line of many frames) are too long on their own.
    /// </summary>
    private static string Cut(ReportTitle title, string text, int limit)
    {
        int fits = 0;
        int tooLong = text.Length;
        while (tooLong - fits > 1)
        {
            int middle = (fits + tooLong) / 2;
            (fits, tooLong) = ProblemReportAddress.Length(title, CutTo(text, middle)) <= limit ? (middle, tooLong) : (fits, middle);
        }

        return CutTo(text, fits);
    }

    private static string CutTo(string text, int length) => TextFit.CutEnd(text, length) + CutNote;

    private static string Join(IEnumerable<ReportLine> lines) => string.Join('\n', lines.Select(line => line.Text));

    private const string CutNote = "\n(cut to fit the page address)";

    private static string LeftOut(int dropped) => dropped == 1 ? "\n(1 line left out to fit the page address)" : $"\n({dropped} lines left out to fit the page address)";
}