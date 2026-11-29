namespace Source191.Cader.Application.Detail;

/// <summary>
/// The order of one tab's detail requests and which answers the pane shows: moving the selection or refreshing the rows
/// asks again, and an answer is shown only while its row is still selected and no newer answer has been shown. Used on
/// the UI thread only.
/// </summary>
public sealed class DetailRequests
{
    /// <summary>How long the selection rests on a row before its detail is read, so rows it only passes are never read.</summary>
    public static readonly TimeSpan RestBeforeReading = TimeSpan.FromMilliseconds(150);

    /// <summary>The selection while no row is selected: no row's key equals it.</summary>
    private static readonly object NoRow = new();

    private int asked;
    private int shown;
    private object selected = NoRow;
    private int rests;

    /// <summary>The ticket of the rest still waiting, or none (0).</summary>
    private int resting;

    /// <summary>The selection moved to this row: its detail is read once the selection has rested on it, and a rest still waiting reads nothing.</summary>
    public DetailStep Moved(object key)
    {
        Select(key);
        resting = ++rests;

        return new DetailStep.Rest(resting);
    }

    /// <summary>The selection has rested for the rest's time: its row is read unless a newer move, a refresh, a hidden tab or a cleared selection replaced it.</summary>
    public DetailStep Rested(int ticket) => ticket == resting ? Ask(selected) : new DetailStep.Wait();

    /// <summary>The rows were refreshed or the tab was shown again: the row is read at once, in place of a rest still waiting.</summary>
    public DetailStep Ask(object key)
    {
        Select(key);
        resting = 0;

        return new DetailStep.Start(new DetailRequest(++asked, key));
    }

    /// <summary>The read started last has ended, answered or not: the request held meanwhile starts, if its row is still selected.</summary>
    public DetailStep Ended() => Ask(selected);

    /// <summary>The tab was hidden: a rest still waiting reads nothing.</summary>
    public void Hidden() => resting = 0;

    /// <summary>No row is selected: every answer still on its way is dropped, and a rest still waiting reads nothing.</summary>
    public void Cleared()
    {
        selected = NoRow;
        resting = 0;
    }

    /// <summary>What the pane does once this answer arrives: shows it, or drops it.</summary>
    public DetailAnswer Accept(DetailRequest request, DetailContent content)
    {
        if (!Equals(request.Key, selected) || request.Number <= shown)
        {
            return new DetailAnswer.Dropped();
        }

        shown = request.Number;

        return new DetailAnswer.Show(content);
    }

    private void Select(object key)
    {
        if (!Equals(key, selected))
        {
            selected = key;
            shown = 0;
        }
    }
}