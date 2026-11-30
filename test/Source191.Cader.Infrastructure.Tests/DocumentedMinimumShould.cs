using Source191.Cader.Domain;
using System.Text.RegularExpressions;

namespace Source191.Cader.Infrastructure.Tests;

/// <summary>The minimum Claude Code version is one constant; the documents that state it must say the same.</summary>
public sealed class DocumentedMinimumShould
{
    [Theory]
    [InlineData("README.md")]
    [InlineData(@"docs\user-guide.md")]
    [InlineData(@"openspec\config.yaml")]
    [InlineData("install.ps1")]
    public void StateTheMinimumClaudeCodeVersion(string document)
    {
        string text = File.ReadAllText(Path.Combine(RepositoryFolder.Root(), document));

        text.ShouldContain($"{ClaudeCodeSupport.Minimum} or later", customMessage: $"{document} should state the minimum in ClaudeCodeSupport");
    }

    [Fact]
    public void BeTheOnlyVersionTheInstallScriptChecksFor()
    {
        string text = File.ReadAllText(Path.Combine(RepositoryFolder.Root(), "install.ps1"));

        text.ShouldContain($"[version]'{ClaudeCodeSupport.Minimum}'");
        Regex.Matches(text, @"\d+\.\d+\.\d+").Select(version => version.Value).Distinct().ShouldBe([ClaudeCodeSupport.Minimum.ToString()]);
    }
}