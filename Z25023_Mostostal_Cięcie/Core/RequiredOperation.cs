namespace Z25023_Mostostal_Cięcie.Core;

/// <summary>
/// Rodzaj wymaganej operacji technologicznej.
/// </summary>
public enum OperationKind
{
    Standard,
    Serration
}

/// <summary>
/// Reprezentuje pojedynczy wymagany punkt obróbki na gotowym detalu. 1 wycięcie
/// </summary>
public record RequiredOperation(
    int Id,
    OperationKind Kind,
    double PhysicalX
);