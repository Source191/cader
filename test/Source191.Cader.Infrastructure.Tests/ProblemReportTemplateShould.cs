using Source191.Cader.Application.Reporting;

namespace Source191.Cader.Infrastructure.Tests;

/// <summary>The issue form and the address the console opens it with are two halves of one fact; they must name the same file and field.</summary>
public sealed class ProblemReportTemplateShould
{
    private static string Template => Path.Combine(RepositoryFolder.Root(), ".github", "ISSUE_TEMPLATE", ProblemReportAddress.TemplateFile);

    [Fact]
    public void BeTheFileTheAddressNames()
    {
        File.Exists(Template).ShouldBeTrue();
    }

    [Fact]
    public void DeclareTheFieldTheAddressFills()
    {
        File.ReadAllLines(Template).Select(line => line.Trim()).ShouldContain($"id: {ProblemReportAddress.DiagnosticsField}");
    }

    [Fact]
    public void RequireTheUsersOwnDescription()
    {
        string[] lines = [.. File.ReadAllLines(Template).Select(line => line.Trim())];
        int field = Array.IndexOf(lines, "id: what-happened");
        string[] block = [.. lines.Skip(field + 1).TakeWhile(line => !line.StartsWith("- type:", StringComparison.Ordinal))];

        field.ShouldBeGreaterThanOrEqualTo(0);
        block.ShouldContain("required: true");
    }
}