namespace Source191.Cader.Domain;

/// <summary>Why a typed description is refused.</summary>
public enum SessionDescriptionProblem
{
    Blank,
    TooLong,
    ControlCharacter,
}