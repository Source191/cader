using Source191.Cader.Application.Views;

namespace Source191.Cader.Application;

/// <summary>What the tidy-up dialog opens on: no scan has finished yet, nothing looks finished, or the lines to show.</summary>
public closed record TidyUpBuild
{
    public sealed record NotScannedYet : TidyUpBuild;

    public sealed record NothingToTidy : TidyUpBuild;

    public sealed record Lines(IReadOnlyList<TidyLine> All) : TidyUpBuild;
}