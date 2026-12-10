using System.Collections.Generic;

namespace Z25023_Mostostal_Cięcie.Experimental;

/// <summary>
/// Minimalne pokrycie operacji jednej klasy reszty.
/// </summary>
public record ArcGroupResult(long Residue, IReadOnlyList<long> SelectedIndices)
{
    public int MinimumCycles => SelectedIndices.Count;
}