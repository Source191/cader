using Source191.Cader.Domain;

namespace Source191.Cader.Application.Actions;

/// <summary>Why a ticked line was kept: the removal rules refused it, a tab or program holds its folder, or git or Claude Code failed.</summary>
public closed record KeptBecause
{
    public sealed record Refused(RemovalReason Reason) : KeptBecause;

    public sealed record InUse : KeptBecause;

    public sealed record Failed : KeptBecause;
}