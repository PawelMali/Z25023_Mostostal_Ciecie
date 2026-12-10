using System.Collections.Generic;
using System.Linq;
using Z25023_Mostostal_Cięcie.Core;

namespace Z25023_Mostostal_Cięcie.Experimental;

/// <summary>
/// Reprezentuje wybrany przez optymalizator takt prasy w powtarzalnej pętli produkcyjnej.
/// </summary>
public record OptimizedCycle(long PhaseTicks, IReadOnlyList<OperationAssignment> Assignments, bool IsCutActive)
{
    public double PhaseX => PositionMath.ToMillimeters(PhaseTicks);

    public uint PunchesMask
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

    public int StandardPunchCount => Assignments.Count(a => a.Kind == OperationKind.Standard);

    public int SerrationPunchCount => Assignments.Count(a => a.Kind == OperationKind.Serration);

    public int TotalPunchCount => System.Numerics.BitOperations.PopCount(PunchesMask);

    public bool IsCombined => StandardPunchCount > 0 && SerrationPunchCount > 0;
}