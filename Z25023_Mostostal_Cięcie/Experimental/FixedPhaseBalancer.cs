using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Google.OrTools.Sat;
using Z25023_Mostostal_Cięcie.Core;

namespace Z25023_Mostostal_Cięcie.Experimental;

public class FixedPhaseBalancer
{
    private readonly MachineConfig _machine;

    public FixedPhaseBalancer(MachineConfig machine)
    {
        _machine = machine;
    }

    private record AssignmentDecision(OperationAssignment Assignment, BoolVar Selected);

    public (List<OptimizedCycle> Cycles, double SolverSeconds, bool Optimal) Balance(
        List<OptimizedCycle> originalCycles, IReadOnlyList<CycleCandidate> candidates,
        Stopwatch watch, double maxTotalSeconds)
    {
        long initialScore = CalculateBalanceScore(originalCycles);

        if (initialScore == 0)
            return (originalCycles, 0, true);

        if (watch.Elapsed.TotalSeconds >= maxTotalSeconds)
            return (originalCycles, 0, false);

        var model = new CpModel();

        var candidatesByPhase = candidates.ToDictionary(c => c.PhaseTicks);

        var decisions = originalCycles.Select((cycle, i) =>
            candidatesByPhase[cycle.PhaseTicks].Assignments.Select((a, j) =>
                new AssignmentDecision(a, model.NewBoolVar($"assignment_{i}_{j}"))).ToList()).ToList();

        // Każda operacja musi zostać wykonana dokładnie raz.
        var operationGroups = decisions.SelectMany(d => d).GroupBy(d => d.Assignment.OperationId);

        foreach (var group in operationGroups)
            model.AddExactlyOne(group.Select(d => (ILiteral)d.Selected));

        int serrationCapacity = _machine.EnableSerration ? _machine.SerrationMaxPunches : 0;
        int standardCapacity = _machine.MaxPunches - serrationCapacity;

        var minStandard = model.NewIntVar(0, standardCapacity, "min_standard");
        var maxStandard = model.NewIntVar(0, standardCapacity, "max_standard");

        var minSerration = model.NewIntVar(0, serrationCapacity, "min_serration");
        var maxSerration = model.NewIntVar(0, serrationCapacity, "max_serration");

        model.Add(maxStandard >= minStandard);
        model.Add(maxSerration >= minSerration);

        var penalties = new List<IntVar>();

        for (int i = 0; i < decisions.Count; i++)
        {
            var assignments = decisions[i];

            // Nie pozwalamy usunąć żadnego wybranego taktu.
            model.AddBoolOr(assignments.Select(a => (ILiteral)a.Selected));

            var standardCount = LinearExpr.Sum(assignments.Where(a => a.Assignment.Kind == OperationKind.Standard).Select(a => a.Selected));
            var serrationCount = LinearExpr.Sum(assignments.Where(a => a.Assignment.Kind == OperationKind.Serration).Select(a => a.Selected));

            var hasStandard = model.NewBoolVar($"has_standard_{i}");
            var hasSerration = model.NewBoolVar($"has_serration_{i}");

            model.Add(standardCount >= 1).OnlyEnforceIf(hasStandard);
            model.Add(standardCount == 0).OnlyEnforceIf(hasStandard.Not());

            model.Add(serrationCount >= 1).OnlyEnforceIf(hasSerration);
            model.Add(serrationCount == 0).OnlyEnforceIf(hasSerration.Not());

            model.Add(standardCount >= minStandard).OnlyEnforceIf(hasStandard);
            model.Add(standardCount <= maxStandard).OnlyEnforceIf(hasStandard);

            model.Add(serrationCount >= minSerration).OnlyEnforceIf(hasSerration);
            model.Add(serrationCount <= maxSerration).OnlyEnforceIf(hasSerration);

            // Kary za małe samodzielne pakiety.
            int standardThreshold = (standardCapacity + 1) / 2;
            int serrationThreshold = (serrationCapacity + 1) / 2;

            var standardPenalty = model.NewIntVar(0, standardThreshold, $"standard_penalty_{i}");
            var serrationPenalty = model.NewIntVar(0, serrationThreshold, $"serration_penalty_{i}");

            model.Add(standardPenalty >= standardThreshold - standardCount)
                .OnlyEnforceIf(new ILiteral[] { hasStandard, hasSerration.Not() });

            model.Add(standardPenalty == 0).OnlyEnforceIf(hasStandard.Not());
            model.Add(standardPenalty == 0).OnlyEnforceIf(hasSerration);

            model.Add(serrationPenalty >= serrationThreshold - serrationCount)
                .OnlyEnforceIf(new ILiteral[] { hasSerration, hasStandard.Not() });

            model.Add(serrationPenalty == 0).OnlyEnforceIf(hasSerration.Not());
            model.Add(serrationPenalty == 0).OnlyEnforceIf(hasStandard);

            penalties.Add(standardPenalty);
            penalties.Add(serrationPenalty);

            // Przekazujemy istniejące przypisania jako rozwiązanie początkowe.
            var originalAssignments = originalCycles[i].Assignments.ToHashSet();

            foreach (var assignment in assignments)
                model.AddHint(assignment.Selected, originalAssignments.Contains(assignment.Assignment) ? 1 : 0);
        }

        // Funkcja celu identyczna jak w solverze referencyjnym.
        var objective = LinearExpr.Sum(penalties) * (_machine.MaxPunches + 1)
            + maxStandard - minStandard + maxSerration - minSerration;

        model.Add(objective <= initialScore);
        model.Minimize(objective);

        string validationError = model.Validate();

        if (!string.IsNullOrEmpty(validationError))
            throw new InvalidOperationException(validationError);

        // Pozostały budżet czasu, z uwzględnieniem budowy modelu.
        double remainingSeconds = maxTotalSeconds - watch.Elapsed.TotalSeconds;

        if (remainingSeconds <= 0)
            return (originalCycles, 0, false);

        var solver = new CpSolver();

        if (!double.IsPositiveInfinity(remainingSeconds))
            solver.StringParameters = FormattableString.Invariant($"max_time_in_seconds:{remainingSeconds}");

        var status = solver.Solve(model);
        double solverSeconds = solver.WallTime();

        if (status != CpSolverStatus.Optimal && status != CpSolverStatus.Feasible)
            return (originalCycles, solverSeconds, false);

        var balancedCycles = new List<OptimizedCycle>();

        for (int i = 0; i < originalCycles.Count; i++)
        {
            var original = originalCycles[i];
            var selected = decisions[i].Where(d => solver.Value(d.Selected) == 1).Select(d => d.Assignment).ToArray();

            balancedCycles.Add(new OptimizedCycle(original.PhaseTicks, selected, original.IsCutActive));
        }

        long finalScore = CalculateBalanceScore(balancedCycles);

        if (finalScore > initialScore)
            return (originalCycles, solverSeconds, false);

        return (balancedCycles, solverSeconds, status == CpSolverStatus.Optimal || finalScore == 0);
    }

    public long CalculateBalanceScore(IReadOnlyList<OptimizedCycle> cycles)
    {
        int serrationCapacity = _machine.EnableSerration ? _machine.SerrationMaxPunches : 0;
        int standardCapacity = _machine.MaxPunches - serrationCapacity;

        int standardThreshold = (standardCapacity + 1) / 2;
        int serrationThreshold = (serrationCapacity + 1) / 2;

        var standardLoads = new List<int>();
        var serrationLoads = new List<int>();

        long penalty = 0;

        foreach (var cycle in cycles)
        {
            int standard = cycle.StandardPunchCount;
            int serration = cycle.SerrationPunchCount;

            if (standard > 0)
                standardLoads.Add(standard);

            if (serration > 0)
                serrationLoads.Add(serration);

            if (standard > 0 && serration == 0)
                penalty += Math.Max(0, standardThreshold - standard);

            if (serration > 0 && standard == 0)
                penalty += Math.Max(0, serrationThreshold - serration);
        }

        int standardSpread = standardLoads.Count > 0 ? standardLoads.Max() - standardLoads.Min() : 0;
        int serrationSpread = serrationLoads.Count > 0 ? serrationLoads.Max() - serrationLoads.Min() : 0;

        return penalty * (_machine.MaxPunches + 1) + standardSpread + serrationSpread;
    }
}