using Source191.Cader.Domain;

namespace Source191.Cader.Core.Tests.Domain;

public sealed class InheritedEnvironmentShould
{
    private static readonly Func<string, string> NothingSetForTheAccount = _ => string.Empty;

    [Theory]
    [InlineData("NO_COLOR")]
    [InlineData("CLAUDECODE")]
    [InlineData("CLAUDE_PID")]
    [InlineData("CLAUDE_CODE_ENTRYPOINT")]
    [InlineData("CLAUDE_CODE_SESSION_ID")]
    [InlineData("claude_code_child_session")]
    [InlineData("GIT_TERMINAL_PROMPT")]
    public void DropWhatAClaudeCodeSessionLeavesInTheEnvironmentSoChildrenRunAsIfStartedByHand(string name)
    {
        InheritedEnvironment.ShouldDrop(name, "1", NothingSetForTheAccount).ShouldBeTrue();
    }

    [Theory]
    [InlineData("PATH")]
    [InlineData("WT_SESSION")]
    [InlineData("USERPROFILE")]
    [InlineData("CLAUDE_CONFIG_DIR")]
    public void KeepEverythingElseIncludingTheConfigDirectoryThatSelectsAnAccount(string name)
    {
        InheritedEnvironment.ShouldDrop(name, "1", NothingSetForTheAccount).ShouldBeFalse();
    }

    /// <summary>A variable the user set for their account (System Properties or setx), with the value the console sees, is theirs, not a session's.</summary>
    [Theory]
    [InlineData("CLAUDE_CODE_GIT_BASH_PATH", @"C:\Program Files\Git\bin\bash.exe")]
    [InlineData("claude_code_use_bedrock", "1")]
    [InlineData("NO_COLOR", "1")]
    public void KeepClaudeCodeSettingsAUserSetsOnPurpose(string name, string value)
    {
        InheritedEnvironment.ShouldDrop(name, value, asked => string.Equals(asked, name, StringComparison.Ordinal) ? value : string.Empty).ShouldBeFalse();
    }

    [Fact]
    public void DropAVariableASessionGaveAnotherValueThanTheAccountsOwn()
    {
        InheritedEnvironment.ShouldDrop("CLAUDE_CODE_ENTRYPOINT", "cli", _ => "sdk").ShouldBeTrue();
    }
}