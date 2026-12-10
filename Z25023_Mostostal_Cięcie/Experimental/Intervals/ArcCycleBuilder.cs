using System.Collections.Generic;
using System.Linq;
using Z25023_Mostostal_Cięcie.Core;

namespace Z25023_Mostostal_Cięcie.Experimental;

public static class ArcCycleBuilder
{
    /// <summary>
    /// Odtwarza takty produkcyjne na podstawie minimalnego pokrycia łukowego.
    /// </summary>
    public static List<OptimizedCycle>? TryBuildCycles(ModularPhaseTransform transform, ArcCoverResult cover, IReadOnlyList<RequiredOperation> operations, IReadOnlyList<CycleCandidate> candidates)
    {
        var optimizer = new CircularArcOptimizer();

        // 1. Odtworzenie fizycznych faz.
        var selectedPhases = optimizer.BuildPhysicalPhases(transform, cover.Groups).ToHashSet();

        if (selectedPhases.Count != cover.MinimumCycles)
            return null;

        // 2. Wyszukanie kandydatów odpowiadających wybranym fazom.
        var selectedIndices = Enumerable.Range(0, candidates.Count).Where(i => selectedPhases.Contains(candidates[i].PhaseTicks)).ToArray();

        if (selectedIndices.Length != selectedPhases.Count)
            return null;

        if (!selectedPhases.SetEquals(selectedIndices.Select(i => candidates[i].PhaseTicks)))
            return null;

        // 3. Wyszukanie fazy realizującej cięcie.
        int cutIndex = selectedIndices.FirstOrDefault(i => candidates[i].PhaseTicks == cover.CutPhaseTicks, -1);

        if (cutIndex == -1)
            return null;

        // 4. Kontrola konfliktów fizycznych stempli.
        foreach (int i in selectedIndices)
        {
            if (candidates[i].Assignments.GroupBy(a => a.PunchIndex).Any(g => g.Count() > 1))
                return null;
        }

        // 5. Rekonstrukcja przy użyciu wspólnego algorytmu.
        return PhaseCycleBuilder.TryBuildCycles(operations, candidates, selectedIndices, cutIndex);
    }
}