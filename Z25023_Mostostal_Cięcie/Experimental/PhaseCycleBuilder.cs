using System.Collections.Generic;
using System.Linq;
using Z25023_Mostostal_Cięcie.Core;

namespace Z25023_Mostostal_Cięcie.Experimental;

public static class PhaseCycleBuilder
{
    /// <summary>
    /// Odtwarza przypisania operacji, gwarantując niepustość każdej wybranej fazy.
    /// Wymaga kandydatów bez konfliktów fizycznych stempli.
    /// </summary>
    public static List<OptimizedCycle>? TryBuildCycles(IReadOnlyList<RequiredOperation> operations, IReadOnlyList<CycleCandidate> candidates, IReadOnlyList<int> selectedIndices, int cutIndex)
    {
        // Skojarzenie: identyfikator operacji -> indeks fazy.
        var phaseByOperation = new Dictionary<int, int>();

        // Szukanie ścieżki powiększającej skojarzenie.
        bool TryAssign(int phaseIndex, HashSet<int> visited)
        {
            foreach (var assignment in candidates[phaseIndex].Assignments)
            {
                int operationId = assignment.OperationId;

                if (!visited.Add(operationId))
                    continue;

                if (!phaseByOperation.TryGetValue(operationId, out int previousPhase) || TryAssign(previousPhase, visited))
                {
                    phaseByOperation[operationId] = phaseIndex;
                    return true;
                }
            }

            return false;
        }

        // 1. Każda wybrana faza otrzymuje odrębną operację.
        foreach (int i in selectedIndices)
        {
            if (!TryAssign(i, new HashSet<int>()))
                return null;
        }

        // 2. Odtworzenie przypisań wynikających ze skojarzenia.
        var assignmentsByPhase = selectedIndices.ToDictionary(i => i, i => new List<OperationAssignment>());

        foreach (var pair in phaseByOperation)
        {
            var assignment = candidates[pair.Value].Assignments.First(a => a.OperationId == pair.Key);
            assignmentsByPhase[pair.Value].Add(assignment);
        }

        // 3. Przypisanie pozostałych operacji.
        var assignedOperations = phaseByOperation.Keys.ToHashSet();

        foreach (int i in selectedIndices)
        {
            foreach (var assignment in candidates[i].Assignments)
            {
                if (assignedOperations.Add(assignment.OperationId))
                    assignmentsByPhase[i].Add(assignment);
            }
        }

        if (assignedOperations.Count != operations.Count || operations.Any(o => !assignedOperations.Contains(o.Id)))
            return null;

        // 4. Budowa wszystkich wybranych taktów bez pomijania faz.
        return selectedIndices.Select(i => new OptimizedCycle(candidates[i].PhaseTicks, assignmentsByPhase[i].OrderBy(a => a.PunchIndex).ToArray(), i == cutIndex)).OrderBy(c => c.PhaseTicks).ToList();
    }
}