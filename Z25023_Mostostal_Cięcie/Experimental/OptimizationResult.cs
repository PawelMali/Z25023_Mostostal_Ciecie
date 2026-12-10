using System.Collections.Generic;
using System.Linq;
using Z25023_Mostostal_Cięcie.Core;

namespace Z25023_Mostostal_Cięcie.Experimental;

/// <summary>
/// Status rozwiązania niezależny od użytej biblioteki optymalizacyjnej.
/// </summary>
public enum OptimizationStatus
{
    Optimal,
    Feasible,
    Infeasible,
    Unknown,
    ModelInvalid
}

/// <summary>
/// Kompletny wynik optymalizacji powtarzalnej pętli produkcyjnej.
/// </summary>
public record OptimizationResult(OptimizationStatus Status, long PeriodTicks, long? KnifePositionTicks, IReadOnlyList<OptimizedCycle> Cycles, int RequiredOperationCount, int TheoreticalMinimumCycles, double SolverTimeSeconds)
{
    public double PeriodLength => PositionMath.ToMillimeters(PeriodTicks);

    public double? KnifePosition => KnifePositionTicks.HasValue
            ? PositionMath.ToMillimeters(KnifePositionTicks.Value)
            : null;

    public int CycleCount => Cycles.Count;

    public int CombinedCycleCount => Cycles.Count(c => c.IsCombined);

    public int AssignedOperationCount => Cycles.Sum(c => c.Assignments.Count);

    public int StandardOperationCount => Cycles.Sum(c => c.StandardPunchCount);

    public int SerrationOperationCount => Cycles.Sum(c => c.SerrationPunchCount);

    public bool HasSolution => Status == OptimizationStatus.Optimal || Status == OptimizationStatus.Feasible;

    public bool CycleCountOptimal { get; init; }

    public bool BalanceOptimal { get; init; }

    public long? BalanceScore { get; init; }

    public int? TheoreticalMinimumBalance { get; init; }

    public long? InitialBalanceScore { get; init; }

    public bool FixedPhaseBalanceOptimal { get; init; }

    public long? FixedPhaseBalanceScore { get; init; }

    public double? GlobalBalanceSolverSeconds { get; init; }

    public bool ReferenceFallbackUsed { get; init; }
}
