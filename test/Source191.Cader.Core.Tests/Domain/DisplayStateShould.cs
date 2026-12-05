using Source191.Cader.Domain;

namespace Source191.Cader.Core.Tests.Domain;

/// <summary>The six known display states, the starting state and Unknown, by kind; their words are <c>WordingOfScreensShould</c>'s and mapping the CLI's words to them is <c>ClaudeStatesShould</c>'s.</summary>
public sealed class DisplayStateShould
{
    [Fact]
    public void DistinguishStartingFromWorkingWhileSharingItsKind()
    {
        DisplayState starting = new DisplayState.Starting();

        starting.Kind.ShouldBe(DisplayStateKind.Working);
        starting.ShouldNotBe(DisplayState.Working);
    }
}
