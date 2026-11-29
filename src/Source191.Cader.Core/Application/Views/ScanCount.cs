namespace Source191.Cader.Application.Views;

/// <summary>How many of a scan's repositories have been read, in any order, out of how many; <see cref="None"/> while no scan is counting.</summary>
public sealed record ScanCount(int Read, int ToRead)
{
    public static readonly ScanCount None = new(0, 0);
}
