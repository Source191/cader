using Source191.Cader.Domain;

namespace Source191.Cader.Application.Views;

/// <summary>What a tidy-up line removes: a worktree (with the stopped sessions in it), a branch checked out nowhere, a leftover folder, or a session whose folder has gone.</summary>
public closed record TidyTarget
{
    public sealed record Worktree(WorktreeRow Row, IReadOnlyList<Session.Background> Stopped) : TidyTarget;

    public sealed record Branch(WorktreeRow Row) : TidyTarget;

    public sealed record Leftover(WorktreeRow Row) : TidyTarget;

    public sealed record StaleSession(Session.Background Session) : TidyTarget;
}