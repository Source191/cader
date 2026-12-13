namespace Source191.Cader.Domain;

/// <summary>
/// What a child of the console must not inherit. A console started from inside a Claude Code session carries that
/// session's markers (CLAUDECODE, CLAUDE_CODE_*, CLAUDE_PID), its NO_COLOR and its GIT_TERMINAL_PROMPT, and Windows
/// Terminal hands the caller's environment to a new tab, so without this every tab and session the console opened ran
/// colourless, thought it was nested and had git refuse to ask for credentials. CLAUDE_CONFIG_DIR stays: it is how a
/// second account is chosen. So does any of these the user set for their account with the same value, such as
/// CLAUDE_CODE_GIT_BASH_PATH: that one is the user's choice, not a session's marker.
/// </summary>
public static class InheritedEnvironment
{
    private static readonly string[] Exact = ["NO_COLOR", "CLAUDECODE", "CLAUDE_PID", "GIT_TERMINAL_PROMPT"];

    /// <summary>Whether to drop a variable the console holds with this value; <paramref name="setForTheAccount"/> gives the value the user's, or else the machine's, own environment holds for a name, empty when neither sets it (Windows holds no empty variable).</summary>
    public static bool ShouldDrop(string name, string value, Func<string, string> setForTheAccount)
    {
        bool marker = Exact.Contains(name, StringComparer.OrdinalIgnoreCase) || name.StartsWith("CLAUDE_CODE_", StringComparison.OrdinalIgnoreCase);

        return marker && !string.Equals(setForTheAccount(name), value, StringComparison.Ordinal);
    }
}