using System.Diagnostics;
using Google.OrTools.Sat;
using Z25023_Mostostal_Cięcie.Core;
using Z25023_Mostostal_Cięcie.Core.Optimization;

namespace Z25023_Mostostal_Cięcie.Optimization.Reference;

public enum CpSatFixedPhaseBalanceStatus
{
    LowerBoundReached,
    Optimal,
    BudgetExceeded,
    SolverError,
    InvalidResult
}

public record CpSatFixedPhaseBalanceResult(
    OptimizationResult Result,
    CpSatFixedPhaseBalanceStatus Status,
    long InitialCost,
    long FinalCost,
    long? GeometricLowerBound,
    bool FixedPhaseOptimal,
    bool GlobalOptimal,
    double ElapsedSeconds,
    CpSolverStatus? SolverStatus = null,
    string? Error = null);

public class CpSatFixedPhaseBalancer
{
    private readonly MachineConfig _machine;

    private record AssignmentDecision(OperationAssignment Assignment, BoolVar Selected);

    public CpSatFixedPhaseBalancer(MachineConfig machine)
    {
        _machine = machine;
    }

    public CpSatFixedPhaseBalanceResult Balance(DetailConfig detail, OptimizationResult incumbent,
        IReadOnlyList<RequiredOperation> operations, IReadOnlyList<CycleCandidate> candidates,
        double maxSeconds = 0.1)
    {
        var watch = Stopwatch.StartNew();

        if (!incumbent.HasSolution || !incumbent.CycleCountOptimal)
            throw new ArgumentException("Balansowanie wymaga udowodnionej minimalnej liczby taktów.");

        long initialCost = MinCostFlowBalancer.CalculateBalanceCost(incumbent.Cycles);
        long? lowerBound = null;
        CpSolverStatus? solverStatus = null;

        bool BudgetExceeded() => watch.Elapsed.TotalSeconds >= maxSeconds;

        CpSatFixedPhaseBalanceResult Fallback(CpSatFixedPhaseBalanceStatus status, string? error = null)
        {
            return new CpSatFixedPhaseBalanceResult(incumbent, status, initialCost, initialCost,
                lowerBound, false, false, watch.Elapsed.TotalSeconds, solverStatus, error);
        }

        if (BudgetExceeded())
            return Fallback(CpSatFixedPhaseBalanceStatus.BudgetExceeded);

        try
        {
            // 1. Globalna dolna granica kosztu.
            lowerBound = BalanceLowerBoundCalculator.Calculate(operations, candidates, incumbent.CycleCount).GeometricLowerBound;

            if (initialCost < lowerBound.Value)
                return Fallback(CpSatFixedPhaseBalanceStatus.InvalidResult, "Koszt wejściowy poniżej dolnej granicy.");

            if (BudgetExceeded())
                return Fallback(CpSatFixedPhaseBalanceStatus.BudgetExceeded);

            if (initialCost == lowerBound.Value)
            {
                return new CpSatFixedPhaseBalanceResult(incumbent, CpSatFixedPhaseBalanceStatus.LowerBoundReached,
                    initialCost, initialCost, lowerBound, true, true, watch.Elapsed.TotalSeconds);
            }

            // 2. Zmienne decyzyjne dla ustalonych faz.
            var model = new CpModel();
            var candidatesByPhase = candidates.ToDictionary(c => c.PhaseTicks);

            var decisions = incumbent.Cycles.Select((cycle, i) =>
                candidatesByPhase[cycle.PhaseTicks].Assignments.Select((a, j) =>
                    new AssignmentDecision(a, model.NewBoolVar($"a_{i}_{j}"))).ToArray()).ToArray();

            var decisionsByOperation = decisions.SelectMany(d => d).ToLookup(d => d.Assignment.OperationId);

            // 3. Każda wymagana operacja dokładnie raz.
            foreach (var operation in operations)
                model.AddExactlyOne(decisionsByOperation[operation.Id].Select(d => (ILiteral)d.Selected));

            var squaredLoads = new List<IntVar>();

            for (int i = 0; i < decisions.Length; i++)
            {
                var assignments = decisions[i];

                // 4. Pojemność fizycznego slotu.
                var slots = assignments.GroupBy(a => a.Assignment.PunchIndex).ToArray();

                foreach (var slot in slots)
                    model.AddAtMostOne(slot.Select(a => (ILiteral)a.Selected));

                int capacity = slots.Length;

                // 5. Niepustość taktu i kwadrat jego obciążenia.
                var load = model.NewIntVar(1, capacity, $"load_{i}");
                var squaredLoad = model.NewIntVar(1, (long)capacity * capacity, $"square_{i}");

                model.Add(load == LinearExpr.Sum(assignments.Select(a => a.Selected)));
                model.AddMultiplicationEquality(squaredLoad, load, load);

                squaredLoads.Add(squaredLoad);

                // 6. Harmonogram wejściowy jako podpowiedź dla solvera.
                var originalAssignments = incumbent.Cycles[i].Assignments.ToHashSet();

                foreach (var assignment in assignments)
                    model.AddHint(assignment.Selected, originalAssignments.Contains(assignment.Assignment) ? 1 : 0);

                long originalLoad = incumbent.Cycles[i].Assignments.Count;

                model.AddHint(load, originalLoad);
                model.AddHint(squaredLoad, originalLoad * originalLoad);
            }

            // 7. Minimalizacja sumy kwadratów obciążeń.
            model.Minimize(LinearExpr.Sum(squaredLoads));

            string validationError = model.Validate();

            if (!string.IsNullOrEmpty(validationError))
                return Fallback(CpSatFixedPhaseBalanceStatus.SolverError, validationError);

            double remainingSeconds = maxSeconds - watch.Elapsed.TotalSeconds;

            if (remainingSeconds <= 0)
                return Fallback(CpSatFixedPhaseBalanceStatus.BudgetExceeded);

            // 8. Rozwiązanie modelu na jednym wątku.
            var solver = new CpSolver();

            solver.StringParameters = double.IsPositiveInfinity(remainingSeconds)
                ? "num_search_workers:1"
                : FormattableString.Invariant($"num_search_workers:1 max_time_in_seconds:{remainingSeconds}");

            solverStatus = solver.Solve(model);

            if (solverStatus == CpSolverStatus.Feasible || solverStatus == CpSolverStatus.Unknown)
            {
                return Fallback(CpSatFixedPhaseBalanceStatus.BudgetExceeded,
                    $"CP-SAT nie udowodnił optimum: {solverStatus}");
            }

            if (solverStatus != CpSolverStatus.Optimal)
                return Fallback(CpSatFixedPhaseBalanceStatus.SolverError, $"Status CP-SAT: {solverStatus}");

            if (BudgetExceeded())
                return Fallback(CpSatFixedPhaseBalanceStatus.BudgetExceeded);

            // 9. Odtworzenie harmonogramu.
            var balancedCycles = incumbent.Cycles.Select((cycle, i) => cycle with
            {
                Assignments = decisions[i].Where(d => solver.Value(d.Selected) == 1)
                    .Select(d => d.Assignment).OrderBy(a => a.PunchIndex).ToArray()
            }).ToArray();

            long finalCost = MinCostFlowBalancer.CalculateBalanceCost(balancedCycles);
            long solverCost = squaredLoads.Sum(v => solver.Value(v));

            if (finalCost != solverCost || finalCost > initialCost || finalCost < lowerBound.Value)
                return Fallback(CpSatFixedPhaseBalanceStatus.InvalidResult, "Nieprawidłowy koszt CP-SAT.");

            var result = incumbent with
            {
                Cycles = balancedCycles,
                BalanceOptimal = false,
                FixedPhaseBalanceOptimal = false,
                BalanceScore = null,
                InitialBalanceScore = null,
                FixedPhaseBalanceScore = null,
                TheoreticalMinimumBalance = null,
                GlobalBalanceSolverSeconds = null
            };

            // 10. Kontrola pokrycia operacji i poprawności technologicznej.
            var assignedIds = result.Cycles.SelectMany(c => c.Assignments).Select(a => a.OperationId).ToArray();
            var requiredIds = operations.Select(o => o.Id).ToHashSet();

            if (assignedIds.Length != operations.Count || !requiredIds.SetEquals(assignedIds))
                return Fallback(CpSatFixedPhaseBalanceStatus.InvalidResult, "Nieprawidłowe pokrycie operacji.");

            var validator = new ProductionValidator(_machine);
            var errors = validator.ValidateResult(detail, result, out _, out _);

            if (errors.Count > 0)
                return Fallback(CpSatFixedPhaseBalanceStatus.InvalidResult, string.Join(" | ", errors));

            if (BudgetExceeded())
                return Fallback(CpSatFixedPhaseBalanceStatus.BudgetExceeded);

            return new CpSatFixedPhaseBalanceResult(result, CpSatFixedPhaseBalanceStatus.Optimal,
                initialCost, finalCost, lowerBound, true, finalCost == lowerBound.Value,
                watch.Elapsed.TotalSeconds, solverStatus);
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or KeyNotFoundException)
        {
            return Fallback(CpSatFixedPhaseBalanceStatus.SolverError, ex.Message);
        }
    }
}