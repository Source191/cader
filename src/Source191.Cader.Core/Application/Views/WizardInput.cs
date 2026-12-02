using Source191.Cader.Domain;

namespace Source191.Cader.Application.Views;

/// <summary>What happened in the wizard: each case is one control event or key, raised by the dialog that binds them.</summary>
public abstract record WizardInput
{
    /// <summary>The repository filter's text changed, typed there or forwarded from a letter typed in the list.</summary>
    public sealed record FilterChanged(string Text) : WizardInput;

    /// <summary>An arrow or page key typed in the filter; the dialog passes the page size as the delta for a page key.</summary>
    public sealed record ListMoved(int Delta) : WizardInput;

    /// <summary>The list's own selection changed, by its own keys or a click.</summary>
    public sealed record ChoiceSelected(int Index) : WizardInput;

    public sealed record NameChanged(string Text) : WizardInput;

    public sealed record DescriptionChanged(string Text) : WizardInput;

    public sealed record ModeChanged(LaunchMode Mode) : WizardInput;

    public sealed record BaseChanged(WorktreeBase Base) : WizardInput;

    public sealed record BeforeBranchingChanged(BeforeBranching Choice) : WizardInput;

    public sealed record PromptChanged(string Text) : WizardInput;

    /// <summary>A field took focus, by Tab, a click or the dialog itself.</summary>
    public sealed record FieldFocused(WizardField Field) : WizardInput;

    /// <summary>Enter in the filter or the list.</summary>
    public sealed record ConfirmRepository : WizardInput;

    /// <summary>Enter in a one-line field.</summary>
    public sealed record NextField : WizardInput;

    /// <summary>F5 or the Start button: start the session and open its tab.</summary>
    public sealed record Start : WizardInput;

    /// <summary>Esc or the Cancel button.</summary>
    public sealed record Cancel : WizardInput;

    /// <summary>F6 or the Next draft button: show the next launch draft.</summary>
    public sealed record NextDraft : WizardInput;

    /// <summary>F8 or the Discard draft button: forget the launch draft shown.</summary>
    public sealed record DiscardDraft : WizardInput;
}