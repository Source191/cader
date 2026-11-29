namespace Source191.Cader.Application;

/// <summary>
/// Numbers the loads a tab starts, on the UI thread, and drops the result of any load older than the last one
/// applied, so rows arrive in the order their loads began whatever order they finished in; a load's partial results are
/// shown only while it is the newest.
/// </summary>
public sealed class LoadSequence
{
    private int lastBegun;
    private int lastApplied;

    /// <summary>Hands out the number of a load that is about to start.</summary>
    public int Begin() => ++lastBegun;

    /// <summary>Answers true and remembers the ticket when no later load has been applied; otherwise answers false.</summary>
    public bool Accept(int ticket)
    {
        if (ticket <= lastApplied)
        {
            return false;
        }

        lastApplied = ticket;

        return true;
    }

    /// <summary>
    /// Whether a load still running may show what it has read so far: only the newest load, and only until its own final
    /// result is applied; nothing is remembered, so the final result is still accepted.
    /// </summary>
    public bool AcceptPartial(int ticket) => ticket == lastBegun && ticket > lastApplied;
}