using System.Collections.Generic;
using Z25023_Mostostal_Cięcie.Core;

namespace Z25023_Mostostal_Cięcie.Experimental;

/// <summary>
/// Reprezentuje wszystkie dopuszczalne fazy jednej operacji.
/// </summary>
public record OperationArc(RequiredOperation Operation, long Residue, long StartIndex, long PointCount, int FirstPunchIndex, int PunchCount, long FirstRawDeltaTicks)
{
    /// <summary>
    /// Zwraca unikalne indeksy należące do łuku.
    /// </summary>
    public IEnumerable<long> GetIndices(ModularPhaseTransform transform)
    {
        for (long j = 0; j < PointCount; j++)
        {
            yield return PositionMath.PositiveModulo(StartIndex + j, transform.RingSize);
        }
    }

    /// <summary>
    /// Sprawdza przynależność indeksu do łuku.
    /// </summary>
    public bool ContainsIndex(long index, ModularPhaseTransform transform)
    {
        long distance = PositionMath.PositiveModulo(index - StartIndex, transform.RingSize);
        return distance < PointCount;
    }

    /// <summary>
    /// Odtwarza wszystkie fizyczne przypisania, również alternatywne.
    /// </summary>
    public IEnumerable<(long PhaseTicks, OperationAssignment Assignment)> GetAssignments(ModularPhaseTransform transform)
    {
        for (int j = 0; j < PunchCount; j++)
        {
            long phase = transform.ToPhase(Residue, StartIndex + j);
            long rawDelta = checked(FirstRawDeltaTicks + j * transform.PitchTicks);
            long cycleOffset = (rawDelta - phase) / transform.PeriodTicks;

            var assignment = new OperationAssignment(Operation.Id, Operation.Kind, FirstPunchIndex + j, cycleOffset);

            yield return (phase, assignment);
        }
    }
}