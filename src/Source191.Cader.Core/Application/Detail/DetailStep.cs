namespace Source191.Cader.Application.Detail;

/// <summary>What the pane does next for a request: start reading it, wait for the selection to rest, or nothing yet.</summary>
public abstract record DetailStep
{
    /// <summary>Reads this request's detail now.</summary>
    public sealed record Start(DetailRequest Request) : DetailStep;

    /// <summary>Waits <see cref="DetailRequests.RestBeforeReading"/>, then hands this rest back to <see cref="DetailRequests.Rested"/>.</summary>
    public sealed record Rest(int Ticket) : DetailStep;

    /// <summary>Nothing to start: a read runs, a newer move replaced this one, or no row is selected.</summary>
    public sealed record Wait : DetailStep;
}
