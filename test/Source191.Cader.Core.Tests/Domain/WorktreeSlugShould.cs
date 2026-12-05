using Source191.Cader.Domain;

namespace Source191.Cader.Core.Tests.Domain;

public sealed class WorktreeSlugShould
{
    [Theory]
    [InlineData("Refund retry policy", "refund-retry-policy")]
    [InlineData("Fix #123: flaky tests!", "fix-123-flaky-tests")]
    [InlineData("--Trim me--", "trim-me")]
    public void DeriveTheSlugFromAName(string text, string expected)
    {
        WorktreeSlug.TryParse(text, out WorktreeSlug? slug).ShouldBeTrue();
        slug.Value.ShouldBe(expected);
        WorktreeSlug.From(text).ShouldBe(slug);
    }

    [Theory]
    [InlineData("Refund retry policy for partially shipped orders in the Northwind inventory", "refund-retry-policy-for-partially")]
    [InlineData("Supercalifragilisticexpialidociousnorthwindinventoryrefunds", "supercalifragilisticexpialidociousnorthw")]
    public void LimitTheSlugsLength(string text, string expected)
    {
        WorktreeSlug.From(text).Value.ShouldBe(expected);
    }

    [Theory]
    [InlineData("con")]
    [InlineData("AUX")]
    [InlineData("Nul")]
    [InlineData("prn")]
    [InlineData("COM1")]
    [InlineData("lpt9")]
    public void NeverGiveAWindowsDeviceNameAsTheBranch(string text)
    {
        WorktreeSlug.From(text).Value.ShouldBe($"{text.ToLowerInvariant()}-session");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("!!!")]
    public void HaveNoSlugForTextWithNoLettersOrDigits(string? text)
    {
        WorktreeSlug.TryParse(text, out WorktreeSlug? slug).ShouldBeFalse();
        slug.ShouldBeNull();
    }

    [Fact]
    public void RefuseToBuildASlugFromTextWithNoLettersOrDigits()
    {
        Should.Throw<ArgumentException>(() => WorktreeSlug.From("!!!"));
    }
}