using Source191.Cader.Domain;

namespace Source191.Cader.Application;

/// <summary>
/// The console's settings row above the tabs: its version, the update status and the console's own memory (zero when
/// the process cannot be measured), then Claude Code's version as it arrives, each read at every call.
/// </summary>
public sealed class HeaderSettingsRow(ToolVersion tool, ClaudeVersionWatch claude, UpdateCheck updates, IProcessRegistry processes, int processId)
{
    /// <summary>One row; the width left after the icon is accepted for <c>ScreenContext.SettingsRows</c> and not needed.</summary>
    public IReadOnlyList<IReadOnlyList<TextPart>> Rows(int width) =>
        [Wording.SettingsRow(tool, claude.Current, updates.Status, processes.UsageOf(processId)?.PrivateMemory ?? MemorySize.Zero)];
}