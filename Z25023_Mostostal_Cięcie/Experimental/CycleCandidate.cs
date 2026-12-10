using System.Collections.Generic;
using Z25023_Mostostal_Cięcie.Core;

namespace Z25023_Mostostal_Cięcie.Experimental;

/// <summary>
/// Możliwe przypisanie wymaganej operacji do konkretnego stempla.
/// </summary>
public record OperationAssignment(int OperationId, OperationKind Kind, int PunchIndex, long CycleOffset);

/// <summary>
/// Reprezentuje wszystkie dostępne operacje w określonej fazie cyklu produkcyjnego.
/// </summary>
public record CycleCandidate(long PhaseTicks, IReadOnlyList<OperationAssignment> Assignments)
{
    public double PhaseX => PositionMath.ToMillimeters(PhaseTicks);

    public uint AvailableMask
    {
        get
        {
            uint mask = 0u;

            foreach (var assignment in Assignments)
            {
                mask |= 1u << assignment.PunchIndex;
            }

            return mask;
        }
    }
}
