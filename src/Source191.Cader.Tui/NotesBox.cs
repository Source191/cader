using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;
using GuiKey = Terminal.Gui.Input.Key;

namespace Source191.Cader.Tui;

/// <summary>
/// Lines already wrapped to its width, in a read-only box that scrolls by the keys its dialog forwards and by the mouse
/// wheel, with a scroll bar when there is more than fits. It never takes the focus, which stays on the dialog's buttons.
/// </summary>
internal sealed class NotesBox
{
    public NotesBox()
    {
        // TextView is marked obsolete in favour of the separate tui-cs Editor package; a read-only scrolling box does not justify another dependency.
#pragma warning disable CS0618
        View = new TextView { ReadOnly = true, WordWrap = false, CanFocus = false };
#pragma warning restore CS0618
        View.ViewportSettings |= ViewportSettingsFlags.HasVerticalScrollBar;
    }

#pragma warning disable CS0618
    public TextView View { get; }
#pragma warning restore CS0618

    /// <summary>Shows these lines, keeping the top row where it was as far as they reach.</summary>
    public void Show(IReadOnlyList<string> lines)
    {
        int top = View.Viewport.Y;
        View.Text = string.Join('\n', lines);
        ScrollTo(top);
    }

    /// <summary>Scrolls for a key that does; false leaves the key to the dialog.</summary>
    public bool Scroll(GuiKey key)
    {
        int top = View.Viewport.Y;
        int page = Math.Max(View.Viewport.Height - 1, 1);
        int? target = key switch
        {
            _ when key == GuiKey.CursorUp => top - 1,
            _ when key == GuiKey.CursorDown => top + 1,
            _ when key == GuiKey.PageUp => top - page,
            _ when key == GuiKey.PageDown => top + page,
            _ when key == GuiKey.Home => 0,
            _ when key == GuiKey.End => View.Lines,
            _ => null,
        };
        if (target is not int row)
        {
            return false;
        }

        ScrollTo(row);

        return true;
    }

    private void ScrollTo(int row) => View.ScrollTo(new System.Drawing.Point(0, Math.Clamp(row, 0, Math.Max(View.Lines - View.Viewport.Height, 0))));
}