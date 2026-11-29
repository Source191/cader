namespace Source191.Cader.Application.Detail;

/// <summary>What the pane does with a read: show it, or drop it because the read was cancelled or failed, or its row is no longer selected.</summary>
public abstract record DetailAnswer
{
    public sealed record Show(DetailContent Content) : DetailAnswer;

    public sealed record Dropped : DetailAnswer;
}