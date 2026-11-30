namespace Source191.Cader.Ports;

/// <summary>The program the Cader profile starts, as <c>cader setup-terminal</c> wrote it.</summary>
public closed record ConsoleProfileProgram
{
    public sealed record Starts(string Executable) : ConsoleProfileProgram;

    /// <summary>No fragment, or one that cannot be read or names no program.</summary>
    public sealed record NotKnown : ConsoleProfileProgram;
}