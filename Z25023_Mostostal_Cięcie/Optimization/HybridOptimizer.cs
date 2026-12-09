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

        OptimizationResult result;

        if (arcResult != null)
        {
            result = arcResult;
        }
        else
        {
            // 2. Kontrola konfliktów fizycznych stempli.
            bool hasPunchConflicts = candidates.Any(c => c.Assignments.GroupBy(a => a.PunchIndex).Any(g => g.Count() > 1));

            if (hasPunchConflicts)
            {
                var referenceOptimizer = new CpSatReferenceOptimizer(_machine);
                result = referenceOptimizer.Optimize(detail, operations, candidates, balance: false, arcMinimumCycles: arcMinimumCycles);
                result = result with { ReferenceFallbackUsed = true };
            }
            else
            {
                // 3. Model fazowy ze wzmocnioną dolną granicą.
                var phaseOptimizer = new CpSatPhaseOptimizer(_machine);
                result = phaseOptimizer.Optimize(detail, operations, candidates, arcMinimumCycles: arcMinimumCycles);
            }
        }

        // 4. Wspólna kontrola fizycznej poprawności wyniku.
        if (result.HasSolution)
        {
            var validator = new ProductionValidator(_machine);
            var errors = validator.ValidateResult(detail, result, out _, out _);

            if (errors.Count > 0)
                throw new InvalidOperationException("Niepoprawny harmonogram produkcyjny: " + string.Join(" | ", errors));
        }

        return result;
    }
}