using Source191.Cader.Application;
using Source191.Cader.Application.Views;
using Source191.Cader.Domain;
using Terminal.Gui.Drawing;
using Terminal.Gui.ViewBase;
using Terminal.Gui.Views;
using GuiKey = Terminal.Gui.Input.Key;

namespace Source191.Cader.Tui;

/// <summary>
/// The new-session wizard's controls and where they sit, in one column read top to bottom, which Tab visits in order:
/// the repository filter with the list under it, taking the rows the form leaves, then the form anchored to the bottom
/// (the name and the description, Where, the base, Before branching, the preview, the prompt, the problem and the hint). A fixed folder has no chooser, so its
/// form (the directory, the name and the description, the preview and the prompt) starts at the top and closes up. <see cref="LaunchWizardDialog"/>
/// binds them to the reducer.
/// </summary>
internal sealed class WizardControls
{
    private const int LeftColumn = 1;
    private const int ColumnWidth = 76;

    /// <summary>The name and the description share a row, so the form keeps its rows; both scroll sideways.</summary>
    private const int NameWidth = 36;
    private const int DescriptionColumn = LeftColumn + NameWidth + 2;
    private const int DescriptionWidth = ColumnWidth - NameWidth - 2;

    /// <summary>The rows the one-column form takes under the repository list, counted up from the dialog's bottom.</summary>
    private const int FormRows = 21;

    public WizardControls(WizardState state)
    {
        Mode.Value = OptionSelectors.Index(state.Mode);
        BaseRef.Value = OptionSelectors.Index(state.Base);
        Before.Value = OptionSelectors.Index(state.BeforeBranching);
        Hint.Text = Wording.WizardHint(state);
        Fields = new Dictionary<WizardField, View>
        {
            [WizardField.RepositoryFilter] = Filter,
            [WizardField.RepositoryList] = Repositories,
            [WizardField.Name] = Name,
            [WizardField.Description] = Description,
            [WizardField.Mode] = Mode,
            [WizardField.Base] = BaseRef,
            [WizardField.BeforeBranching] = Before,
            [WizardField.Prompt] = Prompt,
        };
        All = state.ShowsChooser ? OneColumn() : FixedFolder(state);
    }

    /// <summary>The texts and choices a launch draft fills in, from the state; the dialog calls it under its binding guard.</summary>
    public void Fill(WizardState state)
    {
        Filter.Text = state.Filter;
        Name.Text = state.Name;
        Description.Text = state.Description;
        Prompt.Text = state.Prompt;
        Mode.Value = OptionSelectors.Index(state.Mode);
        BaseRef.Value = OptionSelectors.Index(state.Base);
        Before.Value = OptionSelectors.Index(state.BeforeBranching);
    }

    public TextField Filter { get; } = new() { X = LeftColumn, Y = 1, Width = ColumnWidth };

    /// <summary>The repositories and folders under their headings, taking every row between the filter and the form; WizardFit sizes the dialog so there is at least one.</summary>
    public ListView Repositories { get; } = new() { X = LeftColumn, Y = 2, Width = ColumnWidth, Height = Dim.Fill(FormRows) };

    public Label Chosen { get; } = Text(LeftColumn, 1, Palette.Cyan, ColumnWidth);

    public TextField Name { get; } = new() { X = LeftColumn, Y = 4, Width = NameWidth };

    public TextField Description { get; } = new() { X = DescriptionColumn, Y = 4, Width = DescriptionWidth };

    public OptionSelector Mode { get; } = OptionSelectors.For<LaunchMode>(LeftColumn, 0, Wording.Describe);

    public OptionSelector BaseRef { get; } = OptionSelectors.For<WorktreeBase>(LeftColumn, 0, Wording.Describe);

    public OptionSelector Before { get; } = OptionSelectors.For<BeforeBranching>(LeftColumn, 0, Wording.Describe);

    public Label Preview { get; } = Text(LeftColumn, 6, Palette.Cyan, Dim.Fill(1));

    // TextView is marked obsolete in favour of the separate tui-cs Editor package; a wrapping prompt box does not justify another dependency.
#pragma warning disable CS0618
    public TextView Prompt { get; } = new() { X = LeftColumn, Y = 9, Width = Dim.Fill(2), Height = 5, WordWrap = true, TabKeyAddsTab = false };
#pragma warning restore CS0618

    public Label Problem { get; } = Text(LeftColumn, Pos.AnchorEnd(3), Palette.Red, Dim.Fill(1));

    public Label Hint { get; } = Text(LeftColumn, Pos.AnchorEnd(2), Palette.Blue, Dim.Fill(1));

    /// <summary>The control that shows each field, so the dialog can follow focus both ways.</summary>
    public IReadOnlyDictionary<WizardField, View> Fields { get; }

    /// <summary>Every control in the order Tab visits them, the chooser hidden for a fixed directory.</summary>
    public View[] All { get; }

    private const string PromptCaption = "Opening prompt (wraps; blank leaves the session waiting at its prompt)";

    /// <summary>
    /// The full wizard, top to bottom: the repository caption, the filter and the list, then the form anchored to the
    /// bottom so the list takes what is left. The chosen repository is the list's selection, so it has no label of its own.
    /// </summary>
    private View[] OneColumn()
    {
        Name.Y = Pos.AnchorEnd(20);
        Description.Y = Pos.AnchorEnd(20);
        Mode.Y = Pos.AnchorEnd(18);
        BaseRef.Y = Pos.AnchorEnd(15);
        Before.Y = Pos.AnchorEnd(12);
        Preview.Y = Pos.AnchorEnd(9);
        Preview.Height = 2;
        Prompt.Y = Pos.AnchorEnd(6);
        Prompt.Height = 3;

        return
        [
            Caption(LeftColumn, 0, "Repository or folder (type to filter, ↑↓ to choose)"),
            Filter,
            Repositories,
            Caption(LeftColumn, Pos.AnchorEnd(FormRows), "Session name (required)"),
            Caption(DescriptionColumn, Pos.AnchorEnd(FormRows), Wording.DescriptionCaption),
            Name,
            Description,
            Caption(LeftColumn, Pos.AnchorEnd(19), "Where (↑↓ to change)"),
            Mode,
            Caption(LeftColumn, Pos.AnchorEnd(16), "Worktree base (↑↓ to change)"),
            BaseRef,
            Caption(LeftColumn, Pos.AnchorEnd(13), Wording.WizardBeforeBranchingCaption),
            Before,
            Preview,
            Caption(LeftColumn, Pos.AnchorEnd(7), PromptCaption),
            Prompt,
            Problem,
            Hint,
        ];
    }

    /// <summary>A fixed folder: the directory, the name, a two-line preview and the prompt from the top, with no chooser or Where.</summary>
    private View[] FixedFolder(WizardState state) =>
    [
        Caption(LeftColumn, 0, Wording.WizardChosenCaption(state)),
        Chosen,
        Caption(LeftColumn, 3, "Session name (required)"),
        Caption(DescriptionColumn, 3, Wording.DescriptionCaption),
        Name,
        Description,
        Preview,
        Caption(LeftColumn, 8, PromptCaption),
        Prompt,
        Problem,
        Hint,
    ];

    /// <summary>How far an arrow or page key typed in the filter moves the list; null for any other key.</summary>
    public int? ListDelta(GuiKey key)
    {
        int page = Repositories.Viewport.Height;
        (GuiKey Key, int Delta)[] moves = [(GuiKey.CursorDown, 1), (GuiKey.CursorUp, -1), (GuiKey.PageDown, page), (GuiKey.PageUp, -page)];

        return moves.Where(move => move.Key == key).Select(move => (int?)move.Delta).FirstOrDefault();
    }

    /// <summary>Tells the dialog which field took focus, by Tab, a click or the dialog itself.</summary>
    public void WhenFocused(Action<WizardField> focused)
    {
        foreach ((WizardField field, View view) in Fields)
        {
            view.HasFocusChanged += (_, _) =>
            {
                if (view.HasFocus)
                {
                    focused(field);
                }
            };
        }
    }

    /// <summary>Runs the action for Enter on any option of the Where, base and Before branching selectors, instead of the option taking it.</summary>
    public void WhenEnterInSelectors(Action next)
    {
        foreach (View option in Mode.SubViews.Concat(BaseRef.SubViews).Concat(Before.SubViews).Append(Mode).Append(BaseRef).Append(Before))
        {
            option.KeyDown += (_, key) => key.Handled = key == GuiKey.Enter && DialogButtons.Handled(next);
        }
    }

    private static Label Text(int x, Pos y, Color colour, Dim width)
    {
        Label label = new() { X = x, Y = y, Width = width, Text = string.Empty };
        label.SetScheme(Palette.Plain(colour));

        return label;
    }

    private static Label Caption(int x, Pos y, string text)
    {
        Label label = new() { X = x, Y = y, Text = text };
        label.SetScheme(Palette.Plain(Palette.Orange));

        return label;
    }
}