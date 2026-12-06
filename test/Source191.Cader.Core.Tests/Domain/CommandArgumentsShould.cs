using Source191.Cader.Domain;

namespace Source191.Cader.Core.Tests.Domain;

public sealed class CommandArgumentsShould
{
    [Fact]
    public void SplitOnSpaces()
    {
        CommandArguments.Split("-n  --wait {folder}").ShouldBe(["-n", "--wait", "{folder}"]);
    }

    [Fact]
    public void KeepDoubleQuotedTextTogether()
    {
        CommandArguments.Split("--title \"My Project\" {folder}").ShouldBe(["--title", "My Project", "{folder}"]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void KeepAnEmptyLineEmpty(string line)
    {
        CommandArguments.Split(line).ShouldBeEmpty();
    }

    [Fact]
    public void JoinQuotingAnArgumentWithASpace()
    {
        CommandArguments.Join(["--title", "My Project", "{folder}"]).ShouldBe("--title \"My Project\" {folder}");
    }

    [Fact]
    public void SplitWhatItJoined()
    {
        IReadOnlyList<string> arguments = ["-n", "a b", "{folder}"];

        CommandArguments.Split(CommandArguments.Join(arguments)).ShouldBe(arguments);
    }

    [Theory]
    [InlineData("say \"hi\"")]
    [InlineData("a\"b")]
    [InlineData("")]
    [InlineData("\"")]
    [InlineData("\"quoted path\"")]
    public void SplitWhatItJoinedForAnArgumentWithAQuoteOrNothingInIt(string argument)
    {
        IReadOnlyList<string> arguments = ["-n", argument, "{folder}"];

        CommandArguments.Split(CommandArguments.Join(arguments)).ShouldBe(arguments);
    }

    [Theory]
    [InlineData("", "\"\"")]
    [InlineData("a\"b", "\"a\"\"b\"")]
    [InlineData("say \"hi\"", "\"say \"\"hi\"\"\"")]
    public void JoinAnEmptyArgumentOrOneWithAQuoteInQuotes(string argument, string line)
    {
        CommandArguments.Join([argument]).ShouldBe(line);
    }

    [Theory]
    [InlineData("--title \"My Project\"", new[] { "--title", "My Project" })]
    [InlineData("--title \"say \"\"hi\"\"\"", new[] { "--title", "say \"hi\"" })]
    public void ReadAClosingQuoteThatEndsTheLine(string line, string[] arguments)
    {
        CommandArguments.Split(line).ShouldBe(arguments);
    }

    [Fact]
    public void ReadTwoQuotesOutsideQuotesAsAnEmptyArgument()
    {
        CommandArguments.Split("-n \"\" {folder}").ShouldBe(["-n", "", "{folder}"]);
    }
}