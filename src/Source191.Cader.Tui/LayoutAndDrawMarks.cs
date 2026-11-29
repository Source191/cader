using Source191.Cader.Application.Diagnostics;
using Terminal.Gui.ViewBase;

namespace Source191.Cader.Tui;

/// <summary>
/// Marks the console's layout and drawing for the heartbeat, which Terminal.Gui runs in its own loop where no
/// <see cref="Heartbeat.Mark"/> can wrap them, and counts each draw. Layout is the window's <c>SubViewLayout</c> to its
/// <c>SubViewsLaidOut</c>; a draw starts at the window's <c>ClearingViewport</c> or <c>DrawingSubViews</c>, whichever comes
/// first, and ends at the application's <c>LayoutAndDrawComplete</c>, after the screen is written, which a pass that only
/// laid out also raises (<c>terminal-gui.md</c>). Called on the UI thread only.
/// </summary>
public sealed class LayoutAndDrawMarks(Heartbeat heartbeat, DurationSample draws)
{
    public static readonly CodeName LayoutWork = CodeName.For(typeof(View).GetMethods().First(method => method.Name == nameof(View.Layout)));

    public static readonly CodeName DrawWork = CodeName.For(typeof(View).GetMethods().First(method => method.Name == nameof(View.Draw)));

    private bool drawing;

    public void LayoutBegun() => heartbeat.Begin(LayoutWork);

    public void LayoutEnded() => heartbeat.End();

    public void DrawBegun()
    {
        if (drawing)
        {
            return;
        }

        drawing = true;
        heartbeat.Begin(DrawWork);
    }

    public void PassEnded()
    {
        if (!drawing)
        {
            return;
        }

        drawing = false;
        draws.Add(heartbeat.End());
    }
}
