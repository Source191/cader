using Source191.Cader.Ports;

namespace Source191.Cader.Application;

/// <summary>The programs pull requests are read through, each found once as Cader starts and neither needed to run it.</summary>
public sealed record PullRequestTools(ProgramLocation GitHub, ProgramLocation Azure);