using System.Collections.Generic;
using System.Linq;
using Z25023_Mostostal_Cięcie.Optimization.Reference;

namespace Z25023_Mostostal_Cięcie.Core.Optimization;

public class HybridOptimizer
{
    private readonly MachineConfig _machine;

    public HybridOptimizer(MachineConfig machine)
    {
        _machine = machine;
    }

    /// <summary>
    /// Wyznacza minimalną liczbę taktów, preferując algorytm przedziałowy.
    /// </summary>
    public OptimizationResult Optimize(DetailConfig detail, IReadOnlyList<RequiredOperation> operations, IReadOnlyList<CycleCandidate> candidates, out int? arcMinimumCycles, out bool arcSolutionUsed)
    {
        // 1. Próba rozwiązania matematycznego.
        var arcOptimizer = new ArcOptimizer(_machine);
        var arcResult = arcOptimizer.TryOptimize(detail, operations, candidates, out arcMinimumCycles);

        arcSolutionUsed = arcResult != null;

        if (arcResult != null)
            return arcResult;

        // 2. Model fazowy wymaga braku konfliktów fizycznych stempli.
        bool hasPunchConflicts = candidates.Any(c => c.Assignments.GroupBy(a => a.PunchIndex).Any(g => g.Count() > 1));

        if (hasPunchConflicts)
        {
            var referenceOptimizer = new CpSatReferenceOptimizer(_machine);
            var referenceResult = referenceOptimizer.Optimize(detail, operations, candidates, balance: false, arcMinimumCycles: arcMinimumCycles);

            return referenceResult with { ReferenceFallbackUsed = true };
        }

        // 3. Model fazowy ze wzmocnioną dolną granicą.
        var phaseOptimizer = new CpSatPhaseOptimizer(_machine);

        return phaseOptimizer.Optimize(detail, operations, candidates, arcMinimumCycles: arcMinimumCycles);
    }
}