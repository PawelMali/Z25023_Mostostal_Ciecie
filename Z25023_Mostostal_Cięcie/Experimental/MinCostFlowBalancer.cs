using Google.OrTools.Graph;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using Z25023_Mostostal_Cięcie.Core;

namespace Z25023_Mostostal_Cięcie.Experimental;

public enum MinCostFlowBalanceStatus
{
    LowerBoundReached,
    Optimal,
    BudgetExceeded,
    SolverError,
    InvalidResult
}

public record MinCostFlowBalanceResult(
    OptimizationResult Result,
    MinCostFlowBalanceStatus Status,
    long InitialCost,
    long FinalCost,
    long? GeometricLowerBound,
    bool FixedPhaseOptimal,
    bool GlobalOptimal,
    double ElapsedSeconds,
    string? Error = null);

public class MinCostFlowBalancer
{
    private readonly MachineConfig _machine;

    private record AssignmentArc(int ArcIndex, int CycleIndex, OperationAssignment Assignment);
    private record CycleNode(int Node, int Capacity);
    private record FlowGraph(int Source, int Sink, List<CycleNode> CycleNodes, List<AssignmentArc> AssignmentArcs);

    public MinCostFlowBalancer(MachineConfig machine)
    {
        _machine = machine;
    }

    public MinCostFlowBalanceResult Balance(DetailConfig detail, OptimizationResult incumbent, IReadOnlyList<RequiredOperation> operations, IReadOnlyList<CycleCandidate> candidates, double maxSeconds = 0.1)
    {
        var watch = Stopwatch.StartNew();

        if (!incumbent.HasSolution || !incumbent.CycleCountOptimal)
            throw new ArgumentException("Balansowanie wymaga harmonogramu z udowodnioną minimalną liczbą taktów.");

        long initialCost = CalculateBalanceCost(incumbent.Cycles);
        long? lowerBound = null;

        bool BudgetExceeded() => watch.Elapsed.TotalSeconds >= maxSeconds;

        MinCostFlowBalanceResult Fallback(MinCostFlowBalanceStatus status, string? error = null)
        {
            return new MinCostFlowBalanceResult(incumbent, status, initialCost, initialCost,
                lowerBound, false, false, watch.Elapsed.TotalSeconds, error);
        }

        if (BudgetExceeded())
            return Fallback(MinCostFlowBalanceStatus.BudgetExceeded);

        try
        {
            // 1. Obliczenie globalnej dolnej granicy kosztu.
            var bounds = BalanceLowerBoundCalculator.Calculate(operations, candidates, incumbent.CycleCount);
            lowerBound = bounds.GeometricLowerBound;

            if (initialCost < lowerBound.Value)
                return Fallback(MinCostFlowBalanceStatus.InvalidResult, "Koszt wejściowy jest niższy od dolnej granicy.");

            if (BudgetExceeded())
                return Fallback(MinCostFlowBalanceStatus.BudgetExceeded);

            // 2. Pominięcie solvera, jeśli plan osiąga globalne optimum.
            if (initialCost == lowerBound.Value)
            {
                return new MinCostFlowBalanceResult(incumbent, MinCostFlowBalanceStatus.LowerBoundReached,
                    initialCost, initialCost, lowerBound, true, true, watch.Elapsed.TotalSeconds);
            }

            // 3. Budowa modelu przepływowego.
            using var solver = new MinCostFlow();

            var graph = BuildGraph(solver, incumbent.Cycles, operations, candidates);
            ConfigureFlow(solver, graph, operations.Count);

            if (BudgetExceeded())
                return Fallback(MinCostFlowBalanceStatus.BudgetExceeded);

            // 4. Rozwiązanie modelu.
            var solution = SolveGraph(solver, graph, incumbent.Cycles);

            if (solution.Status != MinCostFlow.Status.OPTIMAL || solution.Cycles == null || !solution.Cost.HasValue)
                return Fallback(MinCostFlowBalanceStatus.SolverError, $"Status MCF: {solution.Status}");

            if (BudgetExceeded())
                return Fallback(MinCostFlowBalanceStatus.BudgetExceeded);

            // 5. Niezależna kontrola kosztu.
            long finalCost = CalculateBalanceCost(solution.Cycles);

            if (finalCost != solution.Cost.Value || finalCost > initialCost || finalCost < lowerBound.Value)
                return Fallback(MinCostFlowBalanceStatus.InvalidResult, "Nieprawidłowy koszt harmonogramu MCF.");

            // 6. Odtworzenie wyniku z zachowaniem dowodu P1.
            var result = incumbent with
            {
                Cycles = solution.Cycles,
                BalanceOptimal = false,
                FixedPhaseBalanceOptimal = false,
                BalanceScore = null,
                InitialBalanceScore = null,
                FixedPhaseBalanceScore = null,
                TheoreticalMinimumBalance = null,
                GlobalBalanceSolverSeconds = null
            };

            // 7. Kontrola kompletności przypisań.
            var assignedIds = result.Cycles.SelectMany(c => c.Assignments).Select(a => a.OperationId).ToArray();
            var requiredIds = operations.Select(o => o.Id).ToHashSet();

            if (assignedIds.Length != operations.Count || !requiredIds.SetEquals(assignedIds))
                return Fallback(MinCostFlowBalanceStatus.InvalidResult, "Nieprawidłowe pokrycie wymaganych operacji.");

            // 8. Kontrola technologiczna harmonogramu.
            var validator = new OptimizationResultValidator(_machine);
            var errors = validator.ValidateResult(detail, result, out _, out _);

            if (errors.Count > 0)
                return Fallback(MinCostFlowBalanceStatus.InvalidResult, string.Join(" | ", errors));

            if (BudgetExceeded())
                return Fallback(MinCostFlowBalanceStatus.BudgetExceeded);

            // 9. Zwrócenie zweryfikowanego optimum ustalonych faz.
            return new MinCostFlowBalanceResult(result, MinCostFlowBalanceStatus.Optimal,
                initialCost, finalCost, lowerBound, true, finalCost == lowerBound.Value, watch.Elapsed.TotalSeconds);
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or KeyNotFoundException)
        {
            return Fallback(MinCostFlowBalanceStatus.SolverError, ex.Message);
        }
    }

    public static long CalculateBalanceCost(IReadOnlyList<OptimizedCycle> cycles)
    {
        long cost = 0;

        foreach (var cycle in cycles)
        {
            long load = cycle.StandardPunchCount + cycle.SerrationPunchCount;
            cost += load * load;
        }

        return cost;
    }

    private static FlowGraph BuildGraph(MinCostFlow solver, IReadOnlyList<OptimizedCycle> cycles, IReadOnlyList<RequiredOperation> operations, IReadOnlyList<CycleCandidate> candidates)
    {
        const int source = 0;
        const int sink = 1;
        int nextNode = 2;

        var operationNodes = new Dictionary<int, int>();
        var cycleNodes = new List<CycleNode>();
        var assignmentArcs = new List<AssignmentArc>();
        var candidatesByPhase = candidates.ToDictionary(c => c.PhaseTicks);

        // 1. Węzły wymaganych operacji.
        foreach (var operation in operations)
        {
            int node = nextNode++;
            operationNodes.Add(operation.Id, node);

            solver.AddArcWithCapacityAndUnitCost(source, node, 1, 0);
        }

        // 2. Węzły taktów i dostępnych fizycznych stempli.
        for (int i = 0; i < cycles.Count; i++)
        {
            var cycle = cycles[i];
            var candidate = candidatesByPhase[cycle.PhaseTicks];

            int cycleNode = nextNode++;
            var slotNodes = new Dictionary<int, int>();

            foreach (var assignment in candidate.Assignments)
            {
                // Każdy fizyczny stempel ma tylko jeden slot w takcie.
                if (!slotNodes.TryGetValue(assignment.PunchIndex, out int slotNode))
                {
                    slotNode = nextNode++;
                    slotNodes.Add(assignment.PunchIndex, slotNode);

                    solver.AddArcWithCapacityAndUnitCost(slotNode, cycleNode, 1, 0);
                }

                // Legalne przypisanie operacji do fizycznego stempla.
                int operationNode = operationNodes[assignment.OperationId];
                int arcIndex = solver.AddArcWithCapacityAndUnitCost(operationNode, slotNode, 1, 0);

                assignmentArcs.Add(new AssignmentArc(arcIndex, i, assignment));
            }

            cycleNodes.Add(new CycleNode(cycleNode, slotNodes.Count));
        }

        return new FlowGraph(source, sink, cycleNodes, assignmentArcs);
    }

    private static void ConfigureFlow(MinCostFlow solver, FlowGraph graph, int operationCount)
    {
        // Źródło dostarcza po jednej jednostce przepływu na operację.
        solver.SetNodeSupply(graph.Source, operationCount);

        foreach (var cycle in graph.CycleNodes)
        {
            // Każdy takt musi pochłonąć co najmniej jedną operację.
            solver.SetNodeSupply(cycle.Node, -1);

            // Koszt pierwszej operacji jest stały i zostanie doliczony do wyniku.
            // Kolejne operacje mają koszty marginalne 3, 5, 7, ...
            for (int load = 2; load <= cycle.Capacity; load++)
            {
                solver.AddArcWithCapacityAndUnitCost(cycle.Node, graph.Sink, 1, 2L * load - 1);
            }
        }

        // Ujście przyjmuje wszystkie operacje poza obowiązkową jedną na takt.
        solver.SetNodeSupply(graph.Sink, -(operationCount - graph.CycleNodes.Count));
    }

    private static (MinCostFlow.Status Status, List<OptimizedCycle>? Cycles, long? Cost) SolveGraph(MinCostFlow solver, FlowGraph graph, IReadOnlyList<OptimizedCycle> originalCycles)
    {
        // 1. Rozwiązanie modelu przepływowego.
        var status = solver.Solve();

        if (status != MinCostFlow.Status.OPTIMAL)
            return (status, null, null);

        // 2. Przygotowanie list przypisań dla poszczególnych taktów.
        var assignmentsByCycle = originalCycles.Select(_ => new List<OperationAssignment>()).ToArray();

        // 3. Odczyt wybranych przypisań operacji do stempli.
        foreach (var arc in graph.AssignmentArcs)
        {
            if (solver.Flow(arc.ArcIndex) == 1)
                assignmentsByCycle[arc.CycleIndex].Add(arc.Assignment);
        }

        // 4. Odtworzenie harmonogramu z zachowaniem faz i cięcia.
        var balancedCycles = new List<OptimizedCycle>();

        for (int i = 0; i < originalCycles.Count; i++)
        {
            var assignments = assignmentsByCycle[i].OrderBy(a => a.PunchIndex).ToArray();

            balancedCycles.Add(originalCycles[i] with { Assignments = assignments });
        }

        // 5. Uwzględnienie stałego kosztu pierwszej operacji w każdym takcie.
        long cost = solver.OptimalCost() + originalCycles.Count;

        return (status, balancedCycles, cost);
    }
}