using Source191.Cader.Adapters.Processes;
using Source191.Cader.Adapters.Terminal;
using Source191.Cader.Application;
using Source191.Cader.Ports;
using Source191.Cader.TestDoubles;

namespace Source191.Cader.Infrastructure.Tests;

/// <summary>
/// Hands quoted text to real PowerShell 7, encoded exactly as a tab's script is, so the quoting is checked against
/// PowerShell's own tokenizer rather than against a reading of
/// <see href="https://learn.microsoft.com/powershell/module/microsoft.powershell.core/about/about_quoting_rules">its
/// rules</see>.
/// </summary>
[Trait("Category", "Integration")]
public sealed class PowerShellQuotingShould
{
    /// <summary>Every single-quote character, a backtick, a variable and a quote followed by a command.</summary>
    private const string Text = "O'Neill \u2018a\u2019 \u201Ab\u201B `n $name x'; Remove-Item C:\\nowhere; '";

    [Theory]
    [InlineData(Text)]
    [InlineData("Northwind'’‘'‚‛Orders")]
    [InlineData("ends with a quote'")]
    [InlineData("ends with a curly quote’")]
    public async Task PrintQuotedTextBackUnchanged(string text)
    {
        string script = $"[Console]::OutputEncoding = [System.Text.Encoding]::UTF8\nWrite-Output {PowerShellScript.Quote(text)}";
        ProcessRequest request = new("pwsh.exe", ["-NoProfile", "-NonInteractive", "-EncodedCommand", EncodedCommand.Encode(script)], WorkingFolder.Inherit);

        ProcessResult result = await new ProcessRunner(TimeSpan.FromMinutes(1)).RunAsync(request, TestContext.Current.CancellationToken);

        result.ExitCode.ShouldBe(0, result.StandardError);
        result.StandardError.ShouldBeEmpty("nothing in the text may run as a command");
        result.StandardOutput.TrimEnd('\r', '\n').ShouldBe(text);
    }

    /// <summary>The update tab's script is only parsed, never run: running it would update the installed tool.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ParseTheUpdateTabScriptWithoutErrors(bool fragmentInstalled)
    {
        FakeTerminalFragment fragment = fragmentInstalled ? new FakeTerminalFragment().Installed() : new FakeTerminalFragment();
        WindowsTerminal terminal = new(new FakeProcessRunner(), fragment, new ProgramLocation.Found(@"C:\Users\O'Neill\AppData\Local\Microsoft\WindowsApps\wt.exe"), new ProgramLocation.Found(@"C:\Program Files\PowerShell\7\pwsh.exe"));
        string update = new TabScripts(@"C:\Users\O'Neill\.local\bin\claude.exe", @"C:\Users\O'Neill;s\.dotnet\tools\cader.exe", TestSettings.Current())
            .Update(4242, Domain.ReleaseVersion.From("0.24.3"), Domain.ReleaseVersion.From("0.25.0"), Domain.FolderPath.From(@"C:\Users\O'Neill;s"), @"C:\Users\O'Neill\AppData\Local\Microsoft\WindowsApps\winget.exe", terminal).Script;
        string script = $"$errors = $null\n[void][System.Management.Automation.Language.Parser]::ParseInput({PowerShellScript.Quote(update)}, [ref]$null, [ref]$errors)\nWrite-Output $errors.Count";
        ProcessRequest request = new("pwsh.exe", ["-NoProfile", "-NonInteractive", "-EncodedCommand", EncodedCommand.Encode(script)], WorkingFolder.Inherit);

        ProcessResult result = await new ProcessRunner(TimeSpan.FromMinutes(1)).RunAsync(request, TestContext.Current.CancellationToken);

        result.ExitCode.ShouldBe(0, result.StandardError);
        result.StandardOutput.Trim().ShouldBe("0");
    }
}