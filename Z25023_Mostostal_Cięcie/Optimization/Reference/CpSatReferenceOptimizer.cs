using System;
using System.Collections.Generic;
using System.Linq;
using Google.OrTools.Sat;
using Z25023_Mostostal_Cięcie.Core;
using Z25023_Mostostal_Cięcie.Core.Optimization;
using System.Diagnostics;

namespace Z25023_Mostostal_Cięcie.Optimization.Reference;

/// <summary>
/// Wspólny optymalizator taktów wykrawania i seratacji. Wykorzystuje solver CP-SAT.
/// </summary>
public class CpSatReferenceOptimizer
{
    private readonly MachineConfig _machine;

    public CpSatReferenceOptimizer(MachineConfig machine)
    {
        _machine = machine;
    }

    /// <summary>
    /// Zmienna decyzyjna pojedynczego przypisania operacji do stempla.
    /// </summary>
    private sealed record AssignmentDecision(OperationAssignment Assignment, BoolVar Selected);

    /// <summary>
    /// Zmienne decyzyjne pojedynczego kandydata na takt prasy.
    /// </summary>
    private sealed record CycleDecision(CycleCandidate Candidate, BoolVar Active, BoolVar Cut, IReadOnlyList<AssignmentDecision> Assignments);

    /// <summary>
    /// Tworzy zmienne decyzyjne dla wszystkich kandydatów i dostępnych przypisań.
    /// </summary>
    private List<CycleDecision> BuildDecisions(CpModel model, IReadOnlyList<CycleCandidate> candidates)
    {
        var decisions = new List<CycleDecision>();

        for (int c = 0; c < candidates.Count; c++)
        {
            var candidate = candidates[c];

            // Decyzja o wykorzystaniu danego taktu.
            BoolVar active = model.NewBoolVar($"cycle_{c}");
            
            // Decyzja o aktywacji cięcia w danym takcie.
            BoolVar cut = model.NewBoolVar($"cycle_{c}_cut");

            var assignments = new List<AssignmentDecision>();

            for (int a = 0; a < candidate.Assignments.Count; a++)
            {
                var assignment = candidate.Assignments[a];

                // Decyzja o wykorzystaniu danego stempla do wykonania konkretnej operacji.
                BoolVar selected = model.NewBoolVar($"cycle_{c}_assignment_{a}");

                assignments.Add(new AssignmentDecision(
                    Assignment: assignment,
                    Selected: selected));
            }

            decisions.Add(new CycleDecision(
                Candidate: candidate,
                Active: active,
                Cut: cut,
                Assignments: assignments));
        }

        return decisions;
    }

    /// <summary>
    /// Wiąże aktywność taktów z przypisaniami stempli.
    /// </summary>
    private void AddCycleActivationConstraints(CpModel model, IReadOnlyList<CycleDecision> decisions, bool allowCutOnly)
    {
        foreach (var cycle in decisions)
        {
            foreach (var assignment in cycle.Assignments)
            {
                // Stempel wymaga aktywnego taktu.
                model.AddImplication(assignment.Selected, cycle.Active);
            }

            // Cięcie również wymaga aktywnego taktu.
            model.AddImplication(cycle.Cut, cycle.Active);

            var actions = cycle.Assignments.Select(a => (ILiteral)a.Selected).ToList();

            if (allowCutOnly)
            {
                actions.Add(cycle.Cut);
            }

            // Aktywny takt musi wykonywać
            // przynajmniej jedną dozwoloną operację.
            model.AddBoolOr(actions).OnlyEnforceIf(cycle.Active);
        }
    }

    /// <summary>
    /// Zapewnia dopuszczalny przesuw pomiędzy aktywnymi taktami,
    /// również na granicy okresu produkcyjnego.
    /// </summary>
    internal static void AddDisplacementConstraints(CpModel model, IReadOnlyList<CycleCandidate> candidates, IReadOnlyList<BoolVar> active, long periodTicks, long maxDisplacementTicks)
    {
        if (periodTicks <= 0)
            throw new ArgumentOutOfRangeException(nameof(periodTicks));

        if (maxDisplacementTicks <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxDisplacementTicks));

        // Jeżeli cały okres mieści się w limicie, każdy niepusty harmonogram spełnia warunek przesuwu.
        if (periodTicks <= maxDisplacementTicks)
            return;

        var sorted = Enumerable.Range(0, candidates.Count).OrderBy(i => candidates[i].PhaseTicks).ToArray();

        for (int i = 0; i < sorted.Length; i++)
        {
            int current = sorted[i];
            var literals = new List<ILiteral> { active[current].Not() };

            for (int offset = 1; offset < sorted.Length; offset++)
            {
                int next = sorted[(i + offset) % sorted.Length];
                long distance = candidates[next].PhaseTicks - candidates[current].PhaseTicks;

                if (distance < 0)
                    distance += periodTicks;

                if (distance > maxDisplacementTicks)
                    break;

                literals.Add(active[next]);
            }

            // Aktywny takt wymaga co najmniej jednego dopuszczalnego następnika.
            model.AddBoolOr(literals);
        }
    }

    /// <summary>
    /// Zapewnia, że każdy fizyczny stempel może wykonać maksymalnie jedną operację w danym takcie.
    /// </summary>
    private void AddPunchCapacityConstraints( CpModel model, IReadOnlyList<CycleDecision> decisions)
    {
        foreach (var cycle in decisions)
        {
            var punchGroups = cycle.Assignments.GroupBy(a => a.Assignment.PunchIndex);

            foreach (var group in punchGroups)
            {
                if (group.Count() > 1)
                {
                    model.AddAtMostOne( group.Select(a => (ILiteral)a.Selected));
                }
            }
        }
    }

    /// <summary>
    /// Zapewnia wykonanie każdej wymaganej operacji dokładnie jeden raz w okresie produkcyjnym.
    /// </summary>
    private void AddOperationCoverageConstraints(CpModel model, IReadOnlyList<RequiredOperation> operations, IReadOnlyList<CycleDecision> decisions)
    {
        // Grupowanie wszystkich możliwych przypisań według identyfikatora wymaganej operacji.
        var assignmentsByOperation = decisions.SelectMany(c => c.Assignments).ToLookup(a => a.Assignment.OperationId);

        foreach (var operation in operations)
        {
            var assignments = assignmentsByOperation[operation.Id].ToList();

            // Każda wymagana operacja musi mieć przynajmniej jedno możliwe przypisanie.
            if (assignments.Count == 0)
            {
                throw new InvalidOperationException(
                    $"Brak dostępnego stempla dla operacji {operation.Id}, {operation.Kind}, X = {operation.PhysicalX:F2} mm.");
            }

            // Dokładnie jedno przypisanie musi zostać wybrane.
            model.AddExactlyOne(assignments.Select(a => (ILiteral)a.Selected));
        }
    }

    internal int CalculateTheoreticalMinimumCycles(IReadOnlyList<RequiredOperation> operations, IReadOnlyList<CycleCandidate> candidates)
    {
        int serrationCapacity = _machine.EnableSerration ? _machine.SerrationMaxPunches : 0;
        int standardCapacity = _machine.MaxPunches - serrationCapacity;

        var components = BuildOperationComponents(operations, candidates);

        int MinimumCycles(int count, int capacity)
        {
            if (count == 0)
                return 0;

            if (capacity <= 0)
                throw new InvalidOperationException("Brak dostępnych stempli.");

            return 1 + (count - 1) / capacity;
        }

        // Operacji z niezależnych grup nie można wykonać we wspólnym takcie.
        return components.Sum(component =>
        {
            int standardMinimum = MinimumCycles(component.Standard, standardCapacity);
            int serrationMinimum = MinimumCycles(component.Serration, serrationCapacity);
            int totalMinimum = MinimumCycles(component.Standard + component.Serration, _machine.MaxPunches);

            return Math.Max(totalMinimum, Math.Max(standardMinimum, serrationMinimum));
        });
    }

    /// <summary>
    /// Wyznacza najniższą dopuszczalną pozycję gilotyny dla podanej fazy produkcyjnej.
    /// </summary>
    private long? FindKnifePosition(long phaseTicks, long periodTicks)
    {
        long shearMin = PositionMath.ToTicks(_machine.ShearMin);

        long shearMax = PositionMath.ToTicks(_machine.ShearMax);

        long halfBladeWidth = PositionMath.ToTicks(_machine.BladeWidth / 2.0);

        if (shearMin > shearMax)
        {
            throw new InvalidOperationException( "Nieprawidłowy zakres pozycji gilotyny.");
        }

        long remainder = PositionMath.PositiveModulo(phaseTicks + halfBladeWidth - shearMin, periodTicks);

        long knifePosition = shearMin + remainder;

        if (knifePosition > shearMax)
        {
            return null;
        }

        return knifePosition;
    }

    /// <summary>
    /// Zapewnia dokładnie jedno cięcie na okres oraz dopuszczalną, stałą pozycję gilotyny.
    /// </summary>
    private Dictionary<long, long> AddKnifeConstraints(CpModel model, IReadOnlyList<CycleDecision> decisions, long periodTicks)
    {
        var knifePositions = new Dictionary<long, long>();

        var availableCuts = new List<ILiteral>();

        foreach (var cycle in decisions)
        {
            long? knifePosition = FindKnifePosition(cycle.Candidate.PhaseTicks, periodTicks);

            if (knifePosition.HasValue)
            {
                // W tej fazie można wykonać cięcie.
                knifePositions.Add(cycle.Candidate.PhaseTicks, knifePosition.Value);
                availableCuts.Add(cycle.Cut);
            }
            else
            {
                // W tej fazie cięcie jest niemożliwe.
                model.Add(cycle.Cut == 0);
            }
        }

        // Dokładnie jedno cięcie w okresie produkcyjnym.
        if (availableCuts.Count == 0)
        {
            // Model bez dopuszczalnej fazy cięcia nie ma rozwiązania.
            model.AddBoolOr(Array.Empty<ILiteral>());
        }
        else
        {
            model.AddExactlyOne(availableCuts);
        }

        return knifePositions;
    }

    private IReadOnlyList<CycleCandidate> PrepareCandidatesForCut(IReadOnlyList<CycleCandidate> candidates, long periodTicks, bool allowCutOnly)
    {
        if (!allowCutOnly)
        {
            return candidates;
        }

        long shearMin = PositionMath.ToTicks(_machine.ShearMin);

        long halfBladeWidth = PositionMath.ToTicks(_machine.BladeWidth / 2.0);

        long cutPhase = PositionMath.PositiveModulo(shearMin - halfBladeWidth, periodTicks);

        // Jeżeli taka faza już istnieje,
        // można wykorzystać istniejącego kandydata.
        if (candidates.Any(c => c.PhaseTicks == cutPhase))
        {
            return candidates;
        }

        var extendedCandidates = candidates.ToList();

        // Dodatkowy kandydat bez operacji wykrawania.
        extendedCandidates.Add(new CycleCandidate(PhaseTicks: cutPhase, Assignments: Array.Empty<OperationAssignment>()));

        return extendedCandidates.OrderBy(c => c.PhaseTicks).ToList();
    }

    /// <summary>
    /// Buduje dodatkową funkcję celu:
    /// 1. Eliminacja małych samodzielnych pakietów.
    /// 2. Równoważenie obciążenia obu stref.
    /// </summary>
    private LinearExpr BuildBalanceObjective(CpModel model, IReadOnlyList<CycleDecision> decisions)
    {
        int serrationCapacity = _machine.EnableSerration
            ? _machine.SerrationMaxPunches
            : 0;

        int standardCapacity = _machine.MaxPunches - serrationCapacity;

        int standardThreshold = (standardCapacity + 1) / 2;
        int serrationThreshold = (serrationCapacity + 1) / 2;

        // Minimalne i maksymalne obciążenie każdej strefy.
        IntVar minStandard = model.NewIntVar(0, standardCapacity, "min_standard");

        IntVar maxStandard = model.NewIntVar(0, standardCapacity, "max_standard");

        IntVar minSerration = model.NewIntVar(0, serrationCapacity, "min_serration");

        IntVar maxSerration = model.NewIntVar(0, serrationCapacity, "max_serration");

        model.Add(maxStandard >= minStandard);
        model.Add(maxSerration >= minSerration);

        var penalties = new List<IntVar>();

        for (int c = 0; c < decisions.Count; c++)
        {
            var cycle = decisions[c];

            // Liczba wybranych stempli standardowych.
            LinearExpr standardCount = LinearExpr.Sum(cycle.Assignments.Where(a => a.Assignment.Kind == OperationKind.Standard).Select(a => a.Selected));

            // Liczba wybranych stempli seratacji.
            LinearExpr serrationCount = LinearExpr.Sum(cycle.Assignments.Where(a => a.Assignment.Kind == OperationKind.Serration).Select(a => a.Selected));

            // Informacja, czy dana strefa pracuje.
            BoolVar hasStandard = model.NewBoolVar($"has_standard_{c}");

            BoolVar hasSerration = model.NewBoolVar($"has_serration_{c}");

            model.Add(standardCount >= 1).OnlyEnforceIf(hasStandard);

            model.Add(standardCount == 0).OnlyEnforceIf(hasStandard.Not());

            model.Add(serrationCount >= 1).OnlyEnforceIf(hasSerration);

            model.Add(serrationCount == 0).OnlyEnforceIf(hasSerration.Not());

            // Równoważymy tylko niezerowe pakiety.
            model.Add(standardCount >= minStandard).OnlyEnforceIf(hasStandard);

            model.Add(standardCount <= maxStandard).OnlyEnforceIf(hasStandard);

            model.Add(serrationCount >= minSerration).OnlyEnforceIf(hasSerration);

            model.Add(serrationCount <= maxSerration).OnlyEnforceIf(hasSerration);

            // Kara za mały samodzielny pakiet standardowy.
            IntVar standardPenalty = model.NewIntVar(0, standardThreshold, $"standard_penalty_{c}");

            model.Add(standardPenalty >= standardThreshold - standardCount).OnlyEnforceIf(
                new ILiteral[]
                {
                hasStandard,
                hasSerration.Not()
                });

            model.Add(standardPenalty == 0).OnlyEnforceIf(hasStandard.Not());

            model.Add(standardPenalty == 0).OnlyEnforceIf(hasSerration);

            // Kara za mały samodzielny pakiet seratacji.
            IntVar serrationPenalty = model.NewIntVar(0, serrationThreshold, $"serration_penalty_{c}");

            model.Add(serrationPenalty >= serrationThreshold - serrationCount).OnlyEnforceIf(
                new ILiteral[]
                {
                hasSerration,
                hasStandard.Not()
                });

            model.Add(serrationPenalty == 0).OnlyEnforceIf(hasSerration.Not());

            model.Add(serrationPenalty == 0).OnlyEnforceIf(hasStandard);

            penalties.Add(standardPenalty);
            penalties.Add(serrationPenalty);
        }

        LinearExpr totalPenalty = LinearExpr.Sum(penalties);

        LinearExpr standardSpread = maxStandard - minStandard;

        LinearExpr serrationSpread = maxSerration - minSerration;

        // Kara za mały samodzielny pakiet ma wyższy
        // priorytet niż równoważenie obu stref.
        int penaltyWeight = _machine.MaxPunches + 1;

        return penaltyWeight * totalPenalty + standardSpread + serrationSpread;
    }

    private long CalculateBalanceScore(CpSolver solver, IReadOnlyList<CycleDecision> decisions)
    {
        int serrationCapacity = _machine.EnableSerration
            ? _machine.SerrationMaxPunches
            : 0;

        int standardCapacity = _machine.MaxPunches - serrationCapacity;

        int standardThreshold = (standardCapacity + 1) / 2;
        int serrationThreshold = (serrationCapacity + 1) / 2;

        var standardLoads = new List<int>();
        var serrationLoads = new List<int>();

        long penalty = 0;

        foreach (var cycle in decisions)
        {
            int standard = cycle.Assignments.Count(a => a.Assignment.Kind == OperationKind.Standard && solver.Value(a.Selected) == 1);

            int serration = cycle.Assignments.Count(a => a.Assignment.Kind == OperationKind.Serration && solver.Value(a.Selected) == 1);

            if (standard > 0)
                standardLoads.Add(standard);

            if (serration > 0)
                serrationLoads.Add(serration);

            if (standard > 0 && serration == 0)
            {
                penalty += Math.Max(0, standardThreshold - standard);
            }

            if (serration > 0 && standard == 0)
            {
                penalty += Math.Max(0, serrationThreshold - serration);
            }
        }

        int standardSpread = standardLoads.Count > 0
            ? standardLoads.Max() - standardLoads.Min()
            : 0;

        int serrationSpread = serrationLoads.Count > 0
            ? serrationLoads.Max() - serrationLoads.Min()
            : 0;

        return penalty * (_machine.MaxPunches + 1) + standardSpread + serrationSpread;
    }

    /// <summary>
    /// Oblicza matematyczną dolną granicę rozpiętości obciążenia dla jednej strefy narzędzia.
    /// </summary>
    private int CalculateMinimumSpread(int operationCount, long minimumPackages, long maximumPackages)
    {
        if (operationCount == 0)
            return 0;

        maximumPackages = Math.Min(operationCount, maximumPackages);

        if (minimumPackages <= 0 || minimumPackages > maximumPackages)
        {
            throw new InvalidOperationException("Nieprawidłowy zakres liczby pakietów.");
        }

        for (long packages = minimumPackages; packages <= maximumPackages; packages++)
        {
            if (operationCount % packages == 0)
            {
                return 0;
            }
        }

        return 1;
    }

    /// <summary>
    /// Wyznacza niezależne grupy operacji. Operacje należą do jednej grupy, jeśli mogą wystąpić we wspólnym takcie bezpośrednio lub za pośrednictwem innych operacji.
    /// </summary>
    private List<(int Standard, int Serration)> BuildOperationComponents(IReadOnlyList<RequiredOperation> operations, IReadOnlyList<CycleCandidate> candidates)
    {
        var parent = operations.ToDictionary(o => o.Id, o => o.Id);

        // Znajdowanie reprezentanta grupy.
        int Find(int id)
        {
            while (parent[id] != id)
            {
                parent[id] = parent[parent[id]];
                id = parent[id];
            }

            return id;
        }

        // Łączenie dwóch grup.
        void Union(int first, int second)
        {
            int rootFirst = Find(first);
            int rootSecond = Find(second);

            if (rootFirst != rootSecond)
            {
                parent[rootSecond] = rootFirst;
            }
        }

        // Wszystkie operacje dostępne w jednej fazie
        // muszą należeć do tej samej grupy.
        foreach (var candidate in candidates)
        {
            if (candidate.Assignments.Count == 0)
                continue;

            int firstId = candidate.Assignments[0].OperationId;

            foreach (var assignment in candidate.Assignments)
            {
                Union(firstId, assignment.OperationId);
            }
        }

        return operations.GroupBy(o => Find(o.Id)).Select(group => (Standard: group.Count(o => o.Kind == OperationKind.Standard), Serration: group.Count(o => o.Kind == OperationKind.Serration))).ToList();
    }

    /// <summary>
    /// Oblicza dolną granicę funkcji równoważenia dla ustalonej liczby taktów.
    /// </summary>
    private int CalculateTheoreticalMinimumBalance(IReadOnlyList<RequiredOperation> operations, IReadOnlyList<CycleCandidate> candidates, long cycleCount)
    {
        int standardCount = operations.Count(o => o.Kind == OperationKind.Standard);

        int serrationCount = operations.Count(o => o.Kind == OperationKind.Serration);

        int serrationCapacity = _machine.EnableSerration
            ? _machine.SerrationMaxPunches
            : 0;

        int standardCapacity = _machine.MaxPunches - serrationCapacity;

        var components = BuildOperationComponents(operations, candidates);

        // Minimalna liczba pakietów dla danej grupy.
        long MinPackages(int count, int capacity)
        {
            if (count == 0)
                return 0;

            if (capacity <= 0)
            {
                throw new InvalidOperationException("Brak dostępnych stempli.");
            }

            return (count + (long)capacity - 1) / capacity;
        }

        // Minimalna liczba pakietów w każdej strefie.
        long minimumStandardPackages = components.Sum(c => MinPackages(c.Standard, standardCapacity));

        long minimumSerrationPackages = components.Sum(c => MinPackages(c.Serration, serrationCapacity));

        // Takty zarezerwowane wyłącznie dla seratacji.
        long mandatorySerrationOnlyCycles = components.Where(c => c.Standard == 0).Sum(c => MinPackages(c.Serration, serrationCapacity));

        // Takty zarezerwowane wyłącznie dla wykrawania.
        long mandatoryStandardOnlyCycles = components.Where(c => c.Serration == 0).Sum(c => MinPackages(c.Standard, standardCapacity));

        // Maksymalna liczba pakietów każdej strefy.
        long maximumStandardPackages = cycleCount - mandatorySerrationOnlyCycles;

        long maximumSerrationPackages = cycleCount - mandatoryStandardOnlyCycles;

        int minimumStandardSpread = CalculateMinimumSpread(standardCount, minimumStandardPackages, maximumStandardPackages);

        int minimumSerrationSpread = CalculateMinimumSpread(serrationCount, minimumSerrationPackages, maximumSerrationPackages);

        return minimumStandardSpread + minimumSerrationSpread;
    }

    /// <summary>
    /// Wyznacza optymalną, powtarzalną pętlę produkcyjną.
    /// </summary>
    public OptimizationResult Optimize(DetailConfig detail, IReadOnlyList<RequiredOperation> operations, IReadOnlyList<CycleCandidate> candidates, bool allowCutOnly = false, bool balance = true, double maxCycleSeconds = 10, int? arcMinimumCycles = null)
    {
        // 1. Przygotowanie danych
        long periodTicks = PositionMath.ToTicks(detail.Length) + PositionMath.ToTicks(_machine.BladeWidth);
        long maxDisplacementTicks = PositionMath.ToTicks(_machine.MaxDisplacement);

        if (periodTicks <= 0)
            throw new ArgumentException("Nieprawidłowa długość okresu produkcyjnego.");

        if (maxDisplacementTicks <= 0)
            throw new ArgumentException("Maksymalny przesuw materiału musi być dodatni.");

        candidates = PrepareCandidatesForCut(candidates, periodTicks, allowCutOnly);

        // Dolna granica wynikająca z pojemności narzędzi i maksymalnego przesuwu.
        int displacementMinimum = checked((int)(1 + (periodTicks - 1) / maxDisplacementTicks));
        int theoreticalMinimum = Math.Max(CalculateTheoreticalMinimumCycles(operations, candidates), displacementMinimum);

        // Granica łukowa dotyczy modelu bez taktów przeznaczonych wyłącznie do cięcia.
        if (!allowCutOnly && arcMinimumCycles.HasValue)
            theoreticalMinimum = Math.Max(theoreticalMinimum, arcMinimumCycles.Value);

        // 2. Budowa modelu
        // 2. Budowa modelu
        var model = new CpModel();

        var decisions = BuildDecisions(model, candidates);

        AddCycleActivationConstraints(model, decisions, allowCutOnly);
        AddPunchCapacityConstraints(model, decisions);
        AddOperationCoverageConstraints(model, operations, decisions);
        AddDisplacementConstraints(model, candidates, decisions.Select(c => c.Active).ToArray(), periodTicks, maxDisplacementTicks);

        var knifePositions = AddKnifeConstraints(model, decisions, periodTicks);

        // 3. Główny cel: minimalizacja liczby taktów
        LinearExpr totalActiveCycles = LinearExpr.Sum(decisions.Select(c => c.Active));

        model.Add(totalActiveCycles >= theoreticalMinimum);

        model.Minimize(totalActiveCycles);

        string validationError = model.Validate();

        if (!string.IsNullOrEmpty(validationError))
        {
            throw new InvalidOperationException($"Błąd modelu CP-SAT: {validationError}");
        }

        // 4. Pierwsze uruchomienie solvera
        var solver = new CpSolver();

        if (!double.IsPositiveInfinity(maxCycleSeconds))
            solver.StringParameters = FormattableString.Invariant($"max_time_in_seconds:{maxCycleSeconds}");

        CpSolverStatus status = solver.Solve(model);

        double solverTime = solver.WallTime();

        System.Diagnostics.Debug.WriteLine($"Minimalizacja taktów: {solverTime:F4} s");

        // 5. Obsługa braku rozwiązania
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

        // 6. Ocena pierwszego rozwiązania
        long minimumCycles = solver.Value(totalActiveCycles);

        bool cycleCountOptimal = status == CpSolverStatus.Optimal || minimumCycles == theoreticalMinimum;

        long initialBalanceScore = CalculateBalanceScore(solver, decisions);

        int theoreticalMinimumBalance = CalculateTheoreticalMinimumBalance(operations, candidates, minimumCycles);

        bool balanceOptimal = initialBalanceScore == theoreticalMinimumBalance;

        // 7. Opcjonalny drugi etap: równoważenie pakietów
        if (balance && cycleCountOptimal && !balanceOptimal)
        {
            model.Add(totalActiveCycles == minimumCycles);

            LinearExpr balanceObjective = BuildBalanceObjective(model, decisions);

            model.Add(balanceObjective >= theoreticalMinimumBalance);

            model.Add(balanceObjective <= initialBalanceScore);

            model.Minimize(balanceObjective);

            validationError = model.Validate();

            if (!string.IsNullOrEmpty(validationError))
            {
                throw new InvalidOperationException($"Błąd modelu równoważenia: {validationError}");
            }

            var balanceSolver = new CpSolver
            {
                StringParameters = "max_time_in_seconds:10"
            };

            CpSolverStatus balanceStatus = balanceSolver.Solve(model);

            solverTime += balanceSolver.WallTime();

            System.Diagnostics.Debug.WriteLine($"Równoważenie: {balanceSolver.WallTime():F4} s");

            if (balanceStatus == CpSolverStatus.Optimal || balanceStatus == CpSolverStatus.Feasible)
            {
                solver = balanceSolver;

                balanceOptimal = balanceStatus == CpSolverStatus.Optimal;
            }
            else
            {
                System.Diagnostics.Debug.WriteLine($"Równoważenie: {balanceStatus}. Zachowano rozwiązanie pierwszego etapu.");
            }
        }

        // 8. Końcowa ocena równoważenia
        long finalBalanceScore = CalculateBalanceScore(solver, decisions);

        balanceOptimal = balanceOptimal || finalBalanceScore == theoreticalMinimumBalance;

        // 9. Odczyt zoptymalizowanych taktów
        var optimizedCycles = decisions .Where(c => solver.Value(c.Active) == 1) .Select(c => new OptimizedCycle(
                PhaseTicks: c.Candidate.PhaseTicks,
                Assignments: c.Assignments .Where(a => solver.Value(a.Selected) == 1) .Select(a => a.Assignment) .ToArray(),
                IsCutActive: solver.Value(c.Cut) == 1))
            .OrderBy(c => c.PhaseTicks).ToArray();

        // 10. Odczyt jednej stałej pozycji gilotyny
        var cutCycle = optimizedCycles.Single(c => c.IsCutActive);

        long knifePosition = knifePositions[cutCycle.PhaseTicks];

        // 11. Zwrócenie kompletnego wyniku
        return new OptimizationResult(
            Status: cycleCountOptimal && balanceOptimal
                ? OptimizationStatus.Optimal
                : OptimizationStatus.Feasible,

            PeriodTicks: periodTicks,
            KnifePositionTicks: knifePosition,
            Cycles: optimizedCycles,
            RequiredOperationCount: operations.Count,
            TheoreticalMinimumCycles: theoreticalMinimum,
            SolverTimeSeconds: solverTime)
        {
            CycleCountOptimal = cycleCountOptimal,
            BalanceOptimal = balanceOptimal,
            BalanceScore = finalBalanceScore,
            TheoreticalMinimumBalance =
                theoreticalMinimumBalance
        };
    }

    internal bool IsValidIncumbent(OptimizationResult incumbent, IReadOnlyList<RequiredOperation> operations, IReadOnlyList<CycleCandidate> candidates, long maxDisplacementTicks)
    {
        if (incumbent.Cycles.Count == 0 || !incumbent.KnifePositionTicks.HasValue)
            return false;

        long periodTicks = incumbent.PeriodTicks;
        long knifePosition = incumbent.KnifePositionTicks.Value;

        if (knifePosition < PositionMath.ToTicks(_machine.ShearMin) || knifePosition > PositionMath.ToTicks(_machine.ShearMax))
            return false;

        var candidatesByPhase = candidates.ToDictionary(c => c.PhaseTicks);
        var remainingOperations = operations.Select(o => o.Id).ToHashSet();
        var cycles = incumbent.Cycles.OrderBy(c => c.PhaseTicks).ToArray();

        long previousPhase = cycles.Last().PhaseTicks - periodTicks;
        long halfBladeWidth = PositionMath.ToTicks(_machine.BladeWidth / 2.0);
        int cutCount = 0;

        foreach (var cycle in cycles)
        {
            // Kontrola przesuwu, również na granicy okresu.
            long displacement = cycle.PhaseTicks - previousPhase;

            if (displacement <= 0 || displacement > maxDisplacementTicks)
                return false;

            previousPhase = cycle.PhaseTicks;

            // Takt musi odpowiadać istniejącemu kandydatowi i zawierać operacje.
            if (!candidatesByPhase.TryGetValue(cycle.PhaseTicks, out var candidate) || cycle.Assignments.Count == 0)
                return false;

            var availableAssignments = candidate.Assignments.ToHashSet();
            var usedPunches = new HashSet<int>();

            foreach (var assignment in cycle.Assignments)
            {
                if (!availableAssignments.Contains(assignment) || !usedPunches.Add(assignment.PunchIndex))
                    return false;

                if (!remainingOperations.Remove(assignment.OperationId))
                    return false;
            }

            // Kontrola synchronizacji cięcia.
            if (cycle.IsCutActive)
            {
                cutCount++;

                if (PositionMath.PositiveModulo(cycle.PhaseTicks - knifePosition + halfBladeWidth, periodTicks) != 0)
                    return false;
            }
        }

        return remainingOperations.Count == 0 && cutCount == 1;
    }

    public OptimizationResult RefineBalance(OptimizationResult incumbent, IReadOnlyList<RequiredOperation> operations, IReadOnlyList<CycleCandidate> candidates, Stopwatch watch, double maxTotalSeconds)
    {
        if (!incumbent.HasSolution)
            return incumbent;

        long maxDisplacementTicks = PositionMath.ToTicks(_machine.MaxDisplacement);

        if (incumbent.PeriodTicks <= 0)
            throw new ArgumentException("Nieprawidłowa długość okresu produkcyjnego.");

        if (maxDisplacementTicks <= 0)
            throw new ArgumentException("Maksymalny przesuw materiału musi być dodatni.");

        // Nie wolno zachować niepoprawnego harmonogramu ani przenosić jego dowodu optymalności.
        if (!IsValidIncumbent(incumbent, operations, candidates, maxDisplacementTicks))
        {
            int displacementMinimum = checked((int)(1 + (incumbent.PeriodTicks - 1) / maxDisplacementTicks));
            int theoreticalMinimum = Math.Max(CalculateTheoreticalMinimumCycles(operations, candidates), displacementMinimum);

            return new OptimizationResult(OptimizationStatus.Unknown, incumbent.PeriodTicks, null,
                Array.Empty<OptimizedCycle>(), operations.Count, theoreticalMinimum, incumbent.SolverTimeSeconds);
        }

        if (!incumbent.CycleCountOptimal)
            return incumbent;

        if (watch.Elapsed.TotalSeconds >= maxTotalSeconds)
            return incumbent;

        var balancer = new FixedPhaseBalancer(_machine);

        long initialScore = balancer.CalculateBalanceScore(incumbent.Cycles);
        int minimumBalance = CalculateTheoreticalMinimumBalance(operations, candidates, incumbent.CycleCount);

        // Jeżeli osiągnęliśmy matematyczną dolną granicę, solver nie jest potrzebny.
        if (initialScore == minimumBalance)
        {
            return incumbent with
            {
                Status = OptimizationStatus.Optimal,
                BalanceOptimal = true,
                TheoreticalMinimumBalance = minimumBalance
            };
        }

        var model = new CpModel();
        var decisions = BuildDecisions(model, candidates);

        AddCycleActivationConstraints(model, decisions, false);
        AddPunchCapacityConstraints(model, decisions);
        AddOperationCoverageConstraints(model, operations, decisions);
        AddDisplacementConstraints(model, candidates, decisions.Select(c => c.Active).ToArray(), incumbent.PeriodTicks, maxDisplacementTicks);

        var knifePositions = AddKnifeConstraints(model, decisions, incumbent.PeriodTicks);

        // Blokujemy wcześniej wyznaczoną optymalną liczbę taktów.
        var totalCycles = LinearExpr.Sum(decisions.Select(c => c.Active));
        model.Add(totalCycles == incumbent.CycleCount);

        // Optymalizujemy wyłącznie zbalansowanie pakietów.
        var objective = BuildBalanceObjective(model, decisions);

        model.Add(objective >= minimumBalance);
        model.Add(objective <= initialScore);
        model.Minimize(objective);

        // Gotowe rozwiązanie początkowe z drugiego etapu.
        var incumbentByPhase = incumbent.Cycles.ToDictionary(c => c.PhaseTicks);

        foreach (var decision in decisions)
        {
            bool isActive = incumbentByPhase.TryGetValue(decision.Candidate.PhaseTicks, out var cycle);

            model.AddHint(decision.Active, isActive ? 1 : 0);
            model.AddHint(decision.Cut, cycle?.IsCutActive == true ? 1 : 0);

            var assigned = cycle?.Assignments.ToHashSet() ?? new HashSet<OperationAssignment>();

            foreach (var assignment in decision.Assignments)
                model.AddHint(assignment.Selected, assigned.Contains(assignment.Assignment) ? 1 : 0);
        }

        string validationError = model.Validate();

        if (!string.IsNullOrEmpty(validationError))
            throw new InvalidOperationException(validationError);

        // Budowa modelu również zużywa dostępny budżet czasu.
        double remainingSeconds = maxTotalSeconds - watch.Elapsed.TotalSeconds;

        if (remainingSeconds <= 0)
            return incumbent;

        var solver = new CpSolver();

        if (!double.IsPositiveInfinity(remainingSeconds))
            solver.StringParameters = FormattableString.Invariant($"max_time_in_seconds:{remainingSeconds}");

        var status = solver.Solve(model);
        double solverSeconds = solver.WallTime();

        var result = incumbent with
        {
            SolverTimeSeconds = incumbent.SolverTimeSeconds + solverSeconds,
            GlobalBalanceSolverSeconds = solverSeconds,
            TheoreticalMinimumBalance = minimumBalance
        };

        if (status != CpSolverStatus.Optimal && status != CpSolverStatus.Feasible)
            return result;

        // Odczyt nowego harmonogramu.
        var cycles = decisions
            .Where(c => solver.Value(c.Active) == 1)
            .Select(c => new OptimizedCycle(
                c.Candidate.PhaseTicks,
                c.Assignments.Where(a => solver.Value(a.Selected) == 1).Select(a => a.Assignment).ToArray(),
                solver.Value(c.Cut) == 1))
            .OrderBy(c => c.PhaseTicks).ToArray();

        long finalScore = balancer.CalculateBalanceScore(cycles);

        // Nie akceptujemy pogorszenia wyniku.
        if (cycles.Length != incumbent.CycleCount || finalScore > initialScore)
            return result;

        bool balanceOptimal = status == CpSolverStatus.Optimal || finalScore == minimumBalance;

        Debug.WriteLine($"GLOBAL BALANCE: {initialScore} -> {finalScore} | Czas: {solverSeconds:F4} s | Status: {status}");

        // Przy identycznej jakości zachowujemy dotychczasowy harmonogram.
        if (finalScore == initialScore)
        {
            return result with
            {
                BalanceOptimal = balanceOptimal,
                Status = balanceOptimal ? OptimizationStatus.Optimal : OptimizationStatus.Feasible
            };
        }

        var cutCycle = cycles.Single(c => c.IsCutActive);

        return result with
        {
            Cycles = cycles,
            KnifePositionTicks = knifePositions[cutCycle.PhaseTicks],
            BalanceScore = finalScore,
            BalanceOptimal = balanceOptimal,
            Status = balanceOptimal ? OptimizationStatus.Optimal : OptimizationStatus.Feasible
        };
    }

}
