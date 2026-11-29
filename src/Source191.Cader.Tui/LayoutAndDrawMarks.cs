using Source191.Cader.Application.Diagnostics;
using Terminal.Gui.ViewBase;

namespace Source191.Cader.Tui;

/// <summary>
/// Marks the console's layout and drawing for the heartbeat, which Terminal.Gui runs in its own loop where no
/// <see cref="Heartbeat.Mark"/> can wrap them, and counts each draw.
/// </summary>
public sealed class LayoutAndDrawMarks(Heartbeat heartbeat, DurationSample draws)
{
    public static readonly CodeName LayoutWork = CodeName.For(typeof(View).GetMethods().First(method => method.Name == nameof(View.Layout)));

    public static readonly CodeName DrawWork = CodeName.For(typeof(View).GetMethods().First(method => method.Name == nameof(View.Draw)));

    public void LayoutBegun() => heartbeat.Begin(LayoutWork);

    public void LayoutEnded() => heartbeat.End();

    public void DrawBegun() => heartbeat.Begin(DrawWork);

    public void PassEnded() => draws.Add(heartbeat.End());
}
