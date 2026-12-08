using System;
using System.Collections.Generic;
using System.Linq;
using Google.OrTools.Sat;
using System.Diagnostics;
using Z25023_Mostostal_Cięcie.Optimization.Reference;

namespace Z25023_Mostostal_Cięcie.Core.Optimization;

public class CpSatPhaseOptimizer
{
    private readonly MachineConfig _machine;

    public CpSatPhaseOptimizer(MachineConfig machine)
    {
        _machine = machine;
    }

    public OptimizationResult Optimize(DetailConfig detail, IReadOnlyList<RequiredOperation> operations, IReadOnlyList<CycleCandidate> candidates, double maxSeconds = 1.5, bool balanceFixedPhases = false, bool refineGlobalBalance = false, bool unlimited = false)
    {
        var watch = Stopwatch.StartNew();
        double maxTotalSeconds = unlimited ? double.PositiveInfinity : 1.8;

        long periodTicks = PositionMath.ToTicks(detail.Length) + PositionMath.ToTicks(_machine.BladeWidth);

        long maxDisplacementTicks = PositionMath.ToTicks(_machine.MaxDisplacement);

        if (periodTicks <= 0)
            throw new ArgumentException("Nieprawidłowa długość okresu produkcyjnego.");

        if (maxDisplacementTicks <= 0)
            throw new ArgumentException("Maksymalny przesuw materiału musi być dodatni.");

        // Kontrola założeń modelu geometrycznego.
        foreach (var candidate in candidates)
        {
            if (candidate.Assignments.GroupBy(a => a.PunchIndex).Any(g => g.Count() > 1))
            {
                throw new InvalidOperationException("Konflikt przypisań stempli w fazie produkcyjnej.");
            }
        }

        // 1. Budowa uproszczonego modelu.
        var model = new CpModel();

        var active = candidates.Select((c, i) => model.NewBoolVar($"phase_{i}")).ToArray();

        // 2. Przypisanie dostępnych faz do wymaganych operacji.
        var phasesByOperation = candidates
            .SelectMany((c, i) => c.Assignments.Select(a => (a.OperationId, PhaseIndex: i)))
            .ToLookup(a => a.OperationId, a => a.PhaseIndex);

        // Każda operacja musi być dostępna w przynajmniej jednej aktywnej fazie.
        foreach (var operation in operations)
        {
            var indices = phasesByOperation[operation.Id].Distinct().ToArray();

            if (indices.Length == 0)
                throw new InvalidOperationException($"Brak faz dla operacji {operation.Id}.");

            model.AddBoolOr(indices.Select(i => (ILiteral)active[i]));
        }

        // 3. Synchronizacja gilotyny.
        var knifePositions = candidates.Select(c => FindKnifePosition(c.PhaseTicks, periodTicks)).ToArray();

        var cutIndices = Enumerable.Range(0, candidates.Count).Where(i => knifePositions[i].HasValue).ToArray();

        // Przynajmniej jedna aktywna faza musi umożliwiać cięcie.
        model.AddBoolOr(cutIndices.Select(i => (ILiteral)active[i]));

        CpSatReferenceOptimizer.AddDisplacementConstraints(model, candidates, active, periodTicks, maxDisplacementTicks);

        // 4. Minimalizacja liczby taktów.
        var totalCycles = LinearExpr.Sum(active);

        var referenceOptimizer = new CpSatReferenceOptimizer(_machine);

        int displacementMinimum = checked((int)(1 + (periodTicks - 1) / maxDisplacementTicks));
        int theoreticalMinimum = Math.Max(referenceOptimizer.CalculateTheoreticalMinimumCycles(operations, candidates), displacementMinimum);

        OptimizationResult SolveReference(double previousSolverSeconds)
        {
            Debug.WriteLine("FALLBACK: uruchomienie pełnego modelu referencyjnego.");

            double referenceLimit = unlimited ? double.PositiveInfinity : 10.0;

            var referenceResult = referenceOptimizer.Optimize(detail, operations, candidates, balance: false, maxCycleSeconds: referenceLimit);

            return referenceResult with
            {
                SolverTimeSeconds = previousSolverSeconds + referenceResult.SolverTimeSeconds,
                ReferenceFallbackUsed = true
            };
        }

        model.Add(totalCycles >= theoreticalMinimum);
        model.Add(totalCycles <= operations.Count);
        model.Minimize(totalCycles);

        string validationError = model.Validate();

        if (!string.IsNullOrEmpty(validationError))
            throw new InvalidOperationException(validationError);

        // 5. Uruchomienie solvera.
        var solver = new CpSolver();

        if (!unlimited)
            solver.StringParameters = FormattableString.Invariant($"max_time_in_seconds:{maxSeconds}");

        var status = solver.Solve(model);

        double solverTime = solver.WallTime();

        if (status == CpSolverStatus.Unknown)
            return SolveReference(solverTime);

        if (status != CpSolverStatus.Optimal && status != CpSolverStatus.Feasible)
        {
            return new OptimizationResult(
                Status: status switch
                {
                    CpSolverStatus.Infeasible => OptimizationStatus.Infeasible,
                    CpSolverStatus.ModelInvalid => OptimizationStatus.ModelInvalid,
                    _ => OptimizationStatus.Unknown
                },
                PeriodTicks: periodTicks,
                KnifePositionTicks: null,
                Cycles: Array.Empty<OptimizedCycle>(),
                RequiredOperationCount: operations.Count,
                TheoreticalMinimumCycles: theoreticalMinimum,
                SolverTimeSeconds: solverTime);
        }

        // 6. Odczyt wybranych faz.
        var selectedIndices = Enumerable.Range(0, candidates.Count).Where(i => solver.Value(active[i]) == 1).ToList();

        int cutIndex = selectedIndices.First(i => knifePositions[i].HasValue);

        // 7. Odtworzenie przypisań z zachowaniem wszystkich wybranych faz.
        var cycles = TryBuildCycles(operations, candidates, selectedIndices, cutIndex);

        if (cycles == null)
        {
            Debug.WriteLine("Nie znaleziono skojarzenia dla wybranych faz.");
            return SolveReference(solverTime);
        }

        // Równoważenie przypisań w ustalonych fazach.
        var balancer = new FixedPhaseBalancer(_machine);

        long initialBalanceScore = balancer.CalculateBalanceScore(cycles);
        bool fixedPhaseBalanceOptimal = false;

        if (balanceFixedPhases)
        {
            var balanced = balancer.Balance(cycles, candidates, watch, maxTotalSeconds);

            cycles = balanced.Cycles;
            solverTime += balanced.SolverSeconds;
            fixedPhaseBalanceOptimal = balanced.Optimal;
        }

        long finalBalanceScore = balancer.CalculateBalanceScore(cycles);

        Debug.WriteLine($"BALANS: {initialBalanceScore} -> {finalBalanceScore} | Czas: {watch.Elapsed.TotalMilliseconds:F2} ms");

        // 8. Zwrócenie wyniku.
        var result = new OptimizationResult(
            Status: OptimizationStatus.Feasible,
            PeriodTicks: periodTicks,
            KnifePositionTicks: knifePositions[cutIndex],
            Cycles: cycles,
            RequiredOperationCount: operations.Count,
            TheoreticalMinimumCycles: theoreticalMinimum,
            SolverTimeSeconds: solverTime)
        {
            CycleCountOptimal = false,
            BalanceOptimal = finalBalanceScore == 0,
            BalanceScore = finalBalanceScore,
            InitialBalanceScore = initialBalanceScore,
            FixedPhaseBalanceScore = balanceFixedPhases ? finalBalanceScore : null,
            FixedPhaseBalanceOptimal = fixedPhaseBalanceOptimal
        };

        // Sprawdzamy P0 przed potwierdzeniem dowodu minimalnej liczby taktów.
        if (cycles.Count != selectedIndices.Count || !referenceOptimizer.IsValidIncumbent(result, operations, candidates, maxDisplacementTicks))
        {
            Debug.WriteLine("Niepoprawny harmonogram po rekonstrukcji.");
            return SolveReference(solverTime);
        }

        // Dopiero poprawna rekonstrukcja pozwala przenieść dowód optimum.
        result = result with
        {
            CycleCountOptimal = status == CpSolverStatus.Optimal || result.CycleCount == theoreticalMinimum
        };

        // Jeżeli szybki model nie uzyskał dowodu, próbujemy pełnego modelu.
        if (!result.CycleCountOptimal)
        {
            var referenceResult = SolveReference(result.SolverTimeSeconds);

            if (referenceResult.Status == OptimizationStatus.Infeasible)
                throw new InvalidOperationException("Model referencyjny odrzucił poprawny harmonogram fazowy.");

            if (referenceResult.HasSolution && (referenceResult.CycleCount < result.CycleCount ||
                (referenceResult.CycleCount == result.CycleCount && referenceResult.CycleCountOptimal)))
            {
                result = referenceResult;
            }
            else
            {
                result = result with
                {
                    SolverTimeSeconds = referenceResult.SolverTimeSeconds,
                    ReferenceFallbackUsed = true
                };
            }
        }

        // 9. Opcjonalne globalne równoważenie.
        if (refineGlobalBalance && result.CycleCountOptimal && !result.BalanceOptimal)
        {
            var globalOptimizer = new CpSatReferenceOptimizer(_machine);
            result = globalOptimizer.RefineBalance(result, operations, candidates, watch, maxTotalSeconds);
        }

        Debug.WriteLine($"FINAL BALANCE: {result.BalanceScore} | Łączny czas: {watch.Elapsed.TotalMilliseconds:F2} ms");

        if (result.CycleCountOptimal && result.BalanceOptimal)
            result = result with { Status = OptimizationStatus.Optimal };

        return result;
    }

    /// <summary>
    /// Odtwarza przypisania operacji, gwarantując niepustość każdej wybranej fazy.
    /// </summary>
    private List<OptimizedCycle>? TryBuildCycles(IReadOnlyList<RequiredOperation> operations, IReadOnlyList<CycleCandidate> candidates, IReadOnlyList<int> selectedIndices, int cutIndex)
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
        return selectedIndices.Select(i => new OptimizedCycle(
            candidates[i].PhaseTicks,
            assignmentsByPhase[i].OrderBy(a => a.PunchIndex).ToArray(),
            i == cutIndex)).OrderBy(c => c.PhaseTicks).ToList();
    }

    private long? FindKnifePosition(long phaseTicks, long periodTicks)
    {
        long shearMin = PositionMath.ToTicks(_machine.ShearMin);
        long shearMax = PositionMath.ToTicks(_machine.ShearMax);
        long halfBlade = PositionMath.ToTicks(_machine.BladeWidth / 2.0);

        long knifePosition = shearMin + PositionMath.PositiveModulo(phaseTicks + halfBlade - shearMin, periodTicks);

        return knifePosition <= shearMax ? knifePosition : null;
    }
}