using Source191.Cader.Adapters.Terminal;

namespace Source191.Cader.Infrastructure.Tests;

public sealed class ConsoleRecoveryShould
{
    [Fact]
    public void TurnOffEveryModeAChildCanLeaveBehindAndShowTheCursor()
    {
        using StringWriter console = new();

        ConsoleRecovery.AfterChildProcess(console);

        string written = console.ToString();
        written.ShouldStartWith("\u001b[<u");
        written.ShouldContain("\u001b[?1004l");
        written.ShouldContain("\u001b[?2004l");
        written.ShouldContain("\u001b[?1000l");
        written.ShouldContain("\u001b[?1002l");
        written.ShouldContain("\u001b[?1003l");
        written.ShouldContain("\u001b[?1006l");
        written.ShouldContain("\u001b[?2031l");
        written.ShouldEndWith("\u001b[?25h");
    }
}