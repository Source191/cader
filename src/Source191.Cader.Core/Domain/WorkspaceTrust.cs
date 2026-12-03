namespace Source191.Cader.Domain;

/// <summary>
/// The folders Claude Code trusts, as its own records say, or <see cref="Unknown"/> when they could not be read. A folder
/// is covered by its own record or by any folder above it, matched as <see cref="FolderPath"/> matches, ignoring case and
/// slashes. Only ever a hint: Claude Code's answer to a start is the authority, so unknown marks nothing.
/// </summary>
public closed record WorkspaceTrust
{
    /// <summary>True when the records were read and nothing in them covers the folder.</summary>
    public abstract bool Marks(FolderPath folder);

    public sealed record Unknown : WorkspaceTrust
    {
        public override bool Marks(FolderPath folder) => false;
    }

    public sealed record Known(IReadOnlyList<FolderPath> Trusted) : WorkspaceTrust
    {
        public override bool Marks(FolderPath folder) => !Trusted.Any(folder.IsUnder);
    }
}