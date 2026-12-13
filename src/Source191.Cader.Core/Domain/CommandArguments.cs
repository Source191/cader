using System.Text;

namespace Source191.Cader.Domain;

/// <summary>
/// A custom editor's arguments as the settings dialog shows them on one line: spaces separate, double quotes keep
/// text with spaces together, and inside quotes two double quotes stand for one. The list is what is stored, so this
/// is the only place a line becomes arguments, and every setting's dialog carries them through it and back.
/// </summary>
public static class CommandArguments
{
    public static IReadOnlyList<string> Split(string line)
    {
        List<string> arguments = [];
        StringBuilder current = new();
        bool quoted = false;
        bool started = false;

        int index = 0;
        while (index < line.Length)
        {
            char character = line[index++];
            switch (character)
            {
                case '"' when quoted && index < line.Length && line[index] == '"':
                    current.Append('"');
                    index++;
                    break;
                case '"':
                    quoted = !quoted;
                    started = true;
                    break;
                case ' ' when !quoted:
                    Finish(arguments, current, ref started);
                    break;
                default:
                    current.Append(character);
                    started = true;
                    break;
            }
        }

        Finish(arguments, current, ref started);

        return arguments;
    }

    /// <summary>Each argument as <see cref="Split"/> reads it back: in quotes when it is empty or holds a space or a quote, a quote inside written as two.</summary>
    public static string Join(IReadOnlyList<string> arguments) => string.Join(' ', arguments.Select(Quoted));

    private static string Quoted(string argument) => argument.Length == 0 || argument.Contains(' ') || argument.Contains('"') ? $"\"{argument.Replace("\"", "\"\"", StringComparison.Ordinal)}\"" : argument;

    private static void Finish(List<string> arguments, StringBuilder current, ref bool started)
    {
        if (started)
        {
            arguments.Add(current.ToString());
        }

        current.Clear();
        started = false;
    }
}