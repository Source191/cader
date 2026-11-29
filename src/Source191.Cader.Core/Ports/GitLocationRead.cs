namespace Source191.Cader.Ports;

/// <summary>What asking git where a folder sits came to: the location, git saying the folder is outside a repository, or the read failing (git ending with another error, or the folder gone before git started).</summary>
public abstract record GitLocationRead
{
    public sealed record Located(GitLocation Location) : GitLocationRead;

    public sealed record NotARepository : GitLocationRead;

    public sealed record Failed : GitLocationRead;
}
