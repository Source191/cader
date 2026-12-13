namespace Source191.Cader.Application.Views;

/// <summary>The keys the tidy-up dialog answers; PageUp and PageDown carry the rows the list shows.</summary>
public closed record TidyUpInput
{
    public sealed record Up : TidyUpInput;

    public sealed record Down : TidyUpInput;

    public sealed record PageUp(int Rows) : TidyUpInput;

    public sealed record PageDown(int Rows) : TidyUpInput;

    public sealed record Toggle : TidyUpInput;

    public sealed record Confirm : TidyUpInput;

    public sealed record Cancel : TidyUpInput;
}