using Source191.Cader.Ports;

namespace Source191.Cader.TestDoubles;

/// <summary>An in-memory fragment: writing sets it, removing clears it, and a failure can be queued for the next write.</summary>
public sealed class FakeTerminalFragment : ITerminalFragment
{
    private readonly List<TerminalProfiles> written = [];

    public string Location => @"C:\Users\me\AppData\Local\Microsoft\Windows Terminal\Fragments\Cader\cader.json";

    public bool Exists { get; private set; }

    public ConsoleProfileProgram ConsoleProgram { get; private set; } = new ConsoleProfileProgram.NotKnown();

    /// <summary>The Cader profile starts this program, as a setup run by that copy leaves it.</summary>
    public FakeTerminalFragment Starting(string executable)
    {
        ConsoleProgram = new ConsoleProfileProgram.Starts(executable);

        return Installed();
    }

    /// <summary>Every write, oldest first.</summary>
    public IReadOnlyList<TerminalProfiles> Written => written;

    public int Removals { get; private set; }

    /// <summary>When set, the next write throws it.</summary>
    public IOException? FailTheWriteWith { get; set; }

    /// <summary>When set, removing throws it.</summary>
    public IOException? FailTheRemovalWith { get; set; }

    public FakeTerminalFragment Installed()
    {
        Exists = true;

        return this;
    }

    public Task WriteAsync(TerminalProfiles profiles, CancellationToken cancellationToken)
    {
        if (FailTheWriteWith is not null)
        {
            throw FailTheWriteWith;
        }

        written.Add(profiles);
        Exists = true;

        return Task.CompletedTask;
    }

    public Task<bool> RemoveAsync(CancellationToken cancellationToken)
    {
        if (FailTheRemovalWith is not null)
        {
            throw FailTheRemovalWith;
        }

        bool removed = Exists;
        Exists = false;
        Removals++;

        return Task.FromResult(removed);
    }
}