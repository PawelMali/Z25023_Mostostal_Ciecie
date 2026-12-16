using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using Z25023_Mostostal_Cięcie.Core;

namespace Z25023_Mostostal_Cięcie.Experimental;

public class OptimizationBenchmark
{
    private readonly MachineConfig _machine;

    public OptimizationBenchmark(MachineConfig machine)
    {
        _machine = machine;
    }

    public string Run(string reportPath, bool phaseOnly = false, bool balanceFixedPhases = false, bool refineGlobalBalance = false, bool unlimited = false, bool balanceReference = true, bool hybrid = false)
    {
        EnsureExperimentalLayoutSupported();

        var logic = new ProductionLogic(_machine);
        var generator = new CycleCandidateGenerator(_machine);
        var optimizer = new CpSatReferenceOptimizer(_machine);
        var phaseOptimizer = new CpSatPhaseOptimizer(_machine);
        var hybridOptimizer = new HybridOptimizer(_machine);

        var testCases = BuildTestCases();

        int completed = 0;
        int validCases = 0;
        int provenOptimalCases = 0;
        int slowCases = 0;
        int nonOptimalCases = 0;
        int infeasibleCases = 0;
        int unknownCases = 0;
        int modelInvalidCases = 0;
        int errors = 0;
        int arcSolutionCases = 0;

        var totalWatch = Stopwatch.StartNew();

        using var writer = new StreamWriter(reportPath, false, System.Text.Encoding.UTF8);

        void WriteRow(params object?[] values)
        {
            writer.WriteLine(string.Join(";", values.Select(value => "\"" + (Convert.ToString(value, CultureInfo.InvariantCulture) ?? "").Replace("\"", "\"\"") + "\"")));
            writer.Flush();
        }

        // Nagłówki raportu CSV.
        WriteRow(
            "Length",
            "MarginLeft",
            "MarginRight",
            "Pitch",
            "Type",
            "Operations",
            "Candidates",
            "Cycles",
            "CombinedCycles",
            "KnifePosition",
            "Status",
            "CycleCountOptimal",
            "BalanceOptimal",
            "BalanceScore",
            "MinimumBalance",
            "SolverSeconds",
            "TotalSeconds",
            "CoverageOK",
            "Classification",
            "Error",
            "InitialBalanceScore",
            "FixedPhaseBalanceOptimal",
            "FixedPhaseBalanceScore",
            "GlobalBalanceSolverSeconds",
            "StandardLoads",
            "SerrationLoads",
            "ReferenceFallbackUsed",
            "P0OK",
            "P1OK",
            "PlanningSeconds",
            "ValidationSeconds",
            "TheoreticalMinimumCycles",
            "PeriodTicks",
            "MinDisplacement",
            "MaxDisplacement",
            "PhaseTicks",
            "CutPhaseTicks",
            "ArcMinimumCycles",
            "ArcSolutionUsed",
            "TotalLoadBalanceScore",
            "IdealBalanceLowerBound",
            "GeometricBalanceLowerBound",
            "BalanceLowerBoundSeconds");

        foreach (var detail in testCases)
        {
            Debug.WriteLine($"START {completed + 1}/{testCases.Count} | L={detail.Length:F2} | P={detail.HolePitch:F2} | Typ={detail.Type}");
            var watch = Stopwatch.StartNew();

            double? planningSeconds = null;
            double? validationSeconds = null;
            int? arcMinimumCycles = null;
            bool? arcSolutionUsed = null;

            try
            {
                var operations = logic.BuildRequiredOperations(detail);

                var candidates = generator.Generate(detail, operations);

                OptimizationResult result;

                if (hybrid)
                {
                    result = hybridOptimizer.Optimize(detail, operations, candidates, out arcMinimumCycles, out bool usedArc);
                    arcSolutionUsed = usedArc;
                }
                else if (phaseOnly)
                {
                    result = phaseOptimizer.Optimize(detail, operations, candidates, balanceFixedPhases: balanceFixedPhases, refineGlobalBalance: refineGlobalBalance, unlimited: unlimited);
                }
                else
                {
                    result = optimizer.Optimize(detail, operations, candidates, balance: balanceReference);
                }

                planningSeconds = watch.Elapsed.TotalSeconds;

                bool coverageOK = result.HasSolution && CheckOperationCoverage(operations, result);

                double? minDisplacement = null;
                double? maxDisplacement = null;

                var validationErrors = result.HasSolution
                    ? new OptimizationResultValidator(_machine).ValidateResult(detail, result, out minDisplacement, out maxDisplacement)
                    : new List<string>();

                watch.Stop();

                validationSeconds = watch.Elapsed.TotalSeconds - planningSeconds.Value;

                // P0 - poprawność technologiczna harmonogramu.
                bool p0OK = result.HasSolution && coverageOK && validationErrors.Count == 0;

                // P1 - udowodnione minimum liczby taktów poprawnego harmonogramu.
                bool p1OK = p0OK && result.CycleCountOptimal;

                long? totalLoadBalanceScore = null;
                long? idealBalanceLowerBound = null;
                long? geometricBalanceLowerBound = null;
                double? balanceLowerBoundSeconds = null;

                if (p1OK)
                {
                    totalLoadBalanceScore = result.Cycles.Sum(c =>
                    {
                        long load = c.StandardPunchCount + c.SerrationPunchCount;
                        return load * load;
                    });

                    var boundWatch = Stopwatch.StartNew();

                    var bounds = BalanceLowerBoundCalculator.Calculate(operations, candidates, result.CycleCount);

                    boundWatch.Stop();

                    idealBalanceLowerBound = bounds.IdealLowerBound;
                    geometricBalanceLowerBound = bounds.GeometricLowerBound;
                    balanceLowerBoundSeconds = boundWatch.Elapsed.TotalSeconds;

                    if (bounds.IdealLowerBound > bounds.GeometricLowerBound || bounds.GeometricLowerBound > totalLoadBalanceScore.Value)
                        throw new InvalidOperationException("Nieprawidłowa dolna granica balansu.");
                }

                bool isSlow = watch.Elapsed.TotalSeconds > 2.0;

                if (p0OK)
                {
                    validCases++;

                    if (p1OK)
                    {
                        provenOptimalCases++;

                        if (arcSolutionUsed == true)
                            arcSolutionCases++;
                    }
                    else
                    {
                        nonOptimalCases++;
                    }
                }

                if (isSlow)
                    slowCases++;

                string classification;

                if (!result.HasSolution)
                {
                    switch (result.Status)
                    {
                        case OptimizationStatus.Infeasible:
                            classification = "INFEASIBLE";
                            infeasibleCases++;
                            break;

                        case OptimizationStatus.Unknown:
                            classification = "UNKNOWN";
                            unknownCases++;
                            break;

                        case OptimizationStatus.ModelInvalid:
                            classification = "MODEL_INVALID";
                            modelInvalidCases++;
                            errors++;
                            break;

                        default:
                            throw new InvalidOperationException($"Nieoczekiwany status: {result.Status}");
                    }
                }
                else if (!coverageOK)
                {
                    classification = "COVERAGE_ERROR";
                    errors++;
                }
                else if (!p0OK)
                {
                    classification = "VALIDATION_ERROR";
                    errors++;
                }
                else if (!p1OK)
                {
                    classification = "NOT_OPTIMAL";
                }
                else
                {
                    classification = isSlow ? "SLOW" : "OK";
                }

                WriteRow(
                    detail.Length,
                    detail.MarginLeft,
                    detail.MarginRight,
                    detail.HolePitch,
                    detail.Type,
                    operations.Count,
                    candidates.Count,
                    result.CycleCount,
                    result.CombinedCycleCount,
                    result.KnifePosition,
                    result.Status,
                    result.CycleCountOptimal,
                    result.BalanceOptimal,
                    result.BalanceScore,
                    result.TheoreticalMinimumBalance,
                    result.SolverTimeSeconds,
                    watch.Elapsed.TotalSeconds,
                    coverageOK,
                    classification,
                    string.Join(" | ", validationErrors),
                    result.InitialBalanceScore,
                    result.FixedPhaseBalanceOptimal,
                    result.FixedPhaseBalanceScore,
                    result.GlobalBalanceSolverSeconds,
                    string.Join(",", result.Cycles.Select(c => c.StandardPunchCount)),
                    string.Join(",", result.Cycles.Select(c => c.SerrationPunchCount)),
                    result.ReferenceFallbackUsed,
                    p0OK,
                    p1OK,
                    planningSeconds,
                    validationSeconds,
                    result.TheoreticalMinimumCycles,
                    result.PeriodTicks,
                    minDisplacement,
                    maxDisplacement,
                    string.Join(",", result.Cycles.OrderBy(c => c.PhaseTicks).Select(c => c.PhaseTicks)),
                    string.Join(",", result.Cycles.Where(c => c.IsCutActive).Select(c => c.PhaseTicks)),
                    arcMinimumCycles,
                    arcSolutionUsed,
                    totalLoadBalanceScore,
                    idealBalanceLowerBound,
                    geometricBalanceLowerBound,
                    balanceLowerBoundSeconds);
            }
            catch (Exception ex)
            {
                watch.Stop();
                errors++;

                if (watch.Elapsed.TotalSeconds > 2.0)
                    slowCases++;

                WriteRow(
                    detail.Length,
                    detail.MarginLeft,
                    detail.MarginRight,
                    detail.HolePitch,
                    detail.Type,
                    null, null, null, null, null,
                    "Exception",
                    null, null, null, null, null,
                    watch.Elapsed.TotalSeconds,
                    false,
                    "ERROR",
                    ex.Message,
                    null, null, null, null,
                    null, null, null,
                    false,
                    false,
                    planningSeconds,
                    validationSeconds,
                    null, null, null, null, null, null,
                    arcMinimumCycles, arcSolutionUsed,
                    null, null, null, null);
            }

            completed++;

            Debug.WriteLine(
                $"Benchmark {completed}/{testCases.Count} | " +
                $"L={detail.Length:F2} | " +
                $"P={detail.HolePitch:F2} | " +
                $"Typ={detail.Type} | " +
                $"Czas={watch.Elapsed.TotalSeconds:F3} s");
        }

        totalWatch.Stop();

        return
            $"Przetestowano: {completed}\n" +
            $"Poprawne harmonogramy (P0): {validCases}\n" +
            $"Udowodnione minima (P1): {provenOptimalCases}\n" +
            (hybrid ? $"Udowodnione minima bez CP-SAT: {arcSolutionCases}/{completed}\n" : "") +
            $"Poprawne bez dowodu minimum: {nonOptimalCases}\n" +
            $"Udowodniona niewykonalność: {infeasibleCases}\n" +
            $"Brak rozstrzygnięcia: {unknownCases}\n" +
            $"Błędy modelu: {modelInvalidCases}\n" +
            $"Wolne przypadki: {slowCases}\n" +
            $"Błędy łącznie: {errors}\n" +
            $"Łączny czas: {totalWatch.Elapsed.TotalSeconds:F2} s\n\n" +
            $"Raport: {reportPath}";
    }

    private bool CheckOperationCoverage(IReadOnlyList<RequiredOperation> operations, OptimizationResult result)
    {
        var requiredIds = operations.Select(o => o.Id).ToHashSet();

        var assignedIds = result.Cycles.SelectMany(c => c.Assignments).Select(a => a.OperationId).ToList();

        return requiredIds.Count == operations.Count && assignedIds.Count == operations.Count && requiredIds.SetEquals(assignedIds);
    }

    private List<DetailConfig> BuildTestCases()
    {
        var cases = new List<DetailConfig>();

        // Znane przypadki regresji.
        cases.Add(new DetailConfig(993, 30.3, 30.3, 33.3, CuttingType.T));

        cases.Add(new DetailConfig(1193, 30.4, 30.4, 33.3, CuttingType.T));

        double[] lengths =
        {
            300,
            993,
            994,
            1193,
            1492.5,
            2500
        };

        double[] pitches =
        {
            11.1, 22.2, 33.3,
            44.4, 55.5, 66.6,
            77.7, 88.8, 99.9
        };

        CuttingType[] types =
        {
            CuttingType.P,
            CuttingType.T
        };

        foreach (double length in lengths)
        {
            foreach (double pitch in pitches)
            {
                foreach (var type in types)
                {
                    cases.Add(new DetailConfig(length, 30.4, 30.4, pitch, type));
                }
            }
        }

        return cases.Distinct().ToList();
    }

    public string RunBaseline(string reportPath, bool optimizePackages = false, PhaseBalanceMode? phaseBalanceMode = null)
    {
        var logic = new ProductionLogic(_machine);
        var planner = new PhasePackagePlanner(_machine);
        var validator = new ProductionValidator(_machine);
        var analyzer = new ToolLoadAnalyzer(_machine);
        var testCases = BuildTestCases();

        int passed = 0;
        int failed = 0;

        var totalWatch = Stopwatch.StartNew();

        using var writer = new StreamWriter(reportPath, false, System.Text.Encoding.UTF8);

        void WriteRow(params object?[] values)
        {
            writer.WriteLine(string.Join(";", values.Select(value => "\"" + (Convert.ToString(value, CultureInfo.InvariantCulture) ?? "").Replace("\"", "\"\"") + "\"")));
            writer.Flush();
        }

        string[] loadHeaders =
        [
            "MinForce", "MaxForce", "MeanForce", "ForceStdDev", "ForceCV",
            "MaxAbsMoment", "RmsMoment", "MeanAbsEccentricity", "MaxAbsEccentricity",
            "Module1Load", "Module2Load", "Module3Load", "Module4Load",
            "MeanModuleImbalance", "MaxModuleImbalance", "MeanRelativeModuleImbalance",
            "SinglePunchCycles", "ToolLayout",
            "PunchMasksHex", "PhaseTicks", "DisplacementTicks", "CutFlags"
        ];

        WriteRow(
        [
            "Length", "MarginLeft", "MarginRight", "Pitch", "Type",
            "Cycles", "CombinedCycles", "Operations", "StandardOperations", "SerrationOperations",
            "KnifePosition", "StandardChunks", "MinDisplacement", "MaxDisplacement",
            "GeometryOK", "DisplacementsOK", "KnifeOK", "PlanningMs", "Status", "Errors",
            "SerrationEnabled", "StandardLoads", "SerrationLoads", "TotalLoads", "TotalLoadBalanceScore",
            .. loadHeaders
        ]);

        foreach (var detail in testCases)
        {
            var watch = Stopwatch.StartNew();

            try
            {
                // 1. Uruchomienie algorytmu bazowego.
                int? optimalChunks = null;
                List<SimulationStep> steps;

                if (phaseBalanceMode.HasValue)
                {
                    // Nowy generator fazowy V3.
                    steps = planner.GeneratePeriod(detail, phaseBalanceMode.Value);
                }
                else
                {
                    // Dotychczasowy generator pakietowy.
                    double knifePosition = logic.CalculateOptimalKnifePosition(detail, out int chunks);
                    optimalChunks = chunks;

                    var allSteps = logic.GenerateProductionSteps(detail, 4, knifePosition, chunks, optimizePackages);

                    var cutIndices = Enumerable.Range(0, allSteps.Count).Where(i => allSteps[i].IsCutActive).ToList();

                    if (cutIndices.Count < 2)
                        throw new InvalidOperationException("Brak pełnego okresu produkcyjnego.");

                    int startIndex = cutIndices.Count >= 3 ? cutIndices[1] + 1 : cutIndices[0] + 1;
                    int endIndex = cutIndices.Count >= 3 ? cutIndices[2] : cutIndices[1];

                    steps = allSteps.GetRange(startIndex, endIndex - startIndex + 1);
                }

                watch.Stop();

                // Regresja wspólnej receptury produkcyjnej WPF i PLC.
                if (!phaseBalanceMode.HasValue && optimizePackages)
                {
                    var recipe = logic.GenerateProductionRecipe(detail);

                    if (!steps.SequenceEqual(recipe.PeriodSteps))
                        throw new InvalidOperationException("Wspólna receptura różni się od klasycznego okresu produkcyjnego.");

                    steps = recipe.PeriodSteps;
                }

                // 3. Niezależna walidacja.
                var geometryErrors = validator.ValidatePeriod(detail, steps);
                var displacementErrors = validator.ValidateDisplacements(detail, steps);
                var knifeErrors = validator.ValidateKnife(detail, steps);

                bool geometryOK = geometryErrors.Count == 0;
                bool displacementsOK = displacementErrors.Count == 0;
                bool knifeOK = knifeErrors.Count == 0;
                bool isValid = geometryOK && displacementsOK && knifeOK;

                // 4. Statystyki wykorzystania stempli.
                uint serrationMask = logic.GetSerrationZoneMask();

                var standardLoads = steps.Select(s => System.Numerics.BitOperations.PopCount(s.PunchesMask & ~serrationMask)).ToArray();
                var serrationLoads = steps.Select(s => System.Numerics.BitOperations.PopCount(s.PunchesMask & serrationMask)).ToArray();
                var totalLoads = steps.Select(s => System.Numerics.BitOperations.PopCount(s.PunchesMask)).ToArray();

                int standardCount = standardLoads.Sum();
                int serrationCount = serrationLoads.Sum();
                int balanceScore = totalLoads.Sum(load => load * load);

                int combinedCycles = steps.Count(s => (s.PunchesMask & serrationMask) != 0 && (s.PunchesMask & ~serrationMask) != 0);

                var errors = geometryErrors.Concat(displacementErrors).Concat(knifeErrors).ToList();

                object?[] loadValues = new object?[loadHeaders.Length];

                if (isValid)
                {
                    var period = analyzer.AnalyzePeriod(steps);

                    long periodTicks = PositionMath.ToTicks(detail.Length) + PositionMath.ToTicks(_machine.BladeWidth);

                    string toolLayout = string.Join("-", Enumerable.Range(0, 4)
                        .Select(module => _machine.IsSerrationPunch(module * 8) ? "SER" : "STD"));

                    loadValues =
                    [
                        period.MinForce, period.MaxForce, period.MeanForce, period.ForceStdDev, period.ForceCV,
                        period.MaxAbsMoment, period.RmsMoment, period.MeanAbsEccentricity, period.MaxAbsEccentricity,
                        period.ModuleLoads[0], period.ModuleLoads[1], period.ModuleLoads[2], period.ModuleLoads[3],
                        period.MeanModuleImbalance, period.MaxModuleImbalance, period.MeanRelativeModuleImbalance,
                        period.SinglePunchCycles, toolLayout,
                        string.Join(",", steps.Select(s => s.PunchesMask.ToString("X8"))),
                        string.Join(",", steps.Select(s => PositionMath.PositiveModulo(PositionMath.ToTicks(s.Delta), periodTicks))),
                        string.Join(",", steps.Select(s => PositionMath.ToTicks(s.StepDisplacement))),
                        string.Join(",", steps.Select(s => s.IsCutActive ? 1 : 0))
                    ];
                }

                if (isValid)
                    passed++;
                else
                    failed++;

                // 5. Zapis wyniku.
                WriteRow(
                [
                    detail.Length, detail.MarginLeft, detail.MarginRight, detail.HolePitch, detail.Type,
                    steps.Count, combinedCycles, standardCount + serrationCount, standardCount, serrationCount,
                    steps[0].CutTargetX, optimalChunks,
                    steps.Min(s => s.StepDisplacement), steps.Max(s => s.StepDisplacement),
                    geometryOK, displacementsOK, knifeOK, watch.Elapsed.TotalMilliseconds,
                    isValid ? "OK" : "VALIDATION_ERROR", string.Join(" | ", errors),
                    _machine.EnableSerration, string.Join(",", standardLoads), string.Join(",", serrationLoads),
                    string.Join(",", totalLoads), balanceScore,
                    .. loadValues
                ]);
            }
            catch (Exception ex)
            {
                watch.Stop();
                failed++;

                WriteRow(
                [
                    detail.Length, detail.MarginLeft, detail.MarginRight, detail.HolePitch, detail.Type,
                    null, null, null, null, null,
                    null, null, null, null,
                    null, null, null,
                    watch.Elapsed.TotalMilliseconds, "ERROR", ex.Message,
                    _machine.EnableSerration, null, null, null, null,
                    .. new object?[loadHeaders.Length]
                ]);
            }
        }

        totalWatch.Stop();

        return
            $"Przetestowano: {testCases.Count}\n" +
            $"Poprawne: {passed}\n" +
            $"Błędne: {failed}\n" +
            $"Łączny czas: {totalWatch.Elapsed.TotalSeconds:F3} s\n\n" +
            $"Raport: {reportPath}";
    }

    public string RunArcCover(string reportPath)
    {
        EnsureExperimentalLayoutSupported();

        var logic = new ProductionLogic(_machine);
        var generator = new OperationArcGenerator(_machine);
        var candidateGenerator = new CycleCandidateGenerator(_machine);
        var optimizer = new CircularArcOptimizer();

        var testCases = BuildTestCases();

        long shearMin = PositionMath.ToTicks(_machine.ShearMin);
        long shearMax = PositionMath.ToTicks(_machine.ShearMax);
        long halfBlade = PositionMath.ToTicks(_machine.BladeWidth / 2.0);
        long displacementLimit = PositionMath.ToTicks(_machine.MaxDisplacement);

        int passed = 0;
        int noCover = 0;
        int displacementPassed = 0;
        int errors = 0;

        var totalWatch = Stopwatch.StartNew();

        using var writer = new StreamWriter(reportPath, false, System.Text.Encoding.UTF8);

        void WriteRow(params object?[] values)
        {
            writer.WriteLine(string.Join(";", values.Select(value => "\"" + (Convert.ToString(value, CultureInfo.InvariantCulture) ?? "").Replace("\"", "\"\"") + "\"")));
            writer.Flush();
        }

        void WriteCase(DetailConfig detail, params object?[] values)
        {
            object?[] prefix = [detail.Length, detail.MarginLeft, detail.MarginRight, detail.HolePitch, detail.Type];
            WriteRow(prefix.Concat(values).ToArray());
        }

        WriteRow(
            "Length", "MarginLeft", "MarginRight", "Pitch", "Type",
            "Operations", "Groups", "PeriodTicks", "ArcMinimumCycles",
            "PhaseTicks", "CutPhaseTicks", "KnifePosition",
            "MaxDisplacement", "DisplacementOK", "CoverOK", "AssignmentsOK",
            "PlanningSeconds", "ValidationSeconds", "TotalSeconds",
            "Classification", "Error");

        foreach (var detail in testCases)
        {
            var watch = Stopwatch.StartNew();
            double? planningSeconds = null;
            double? validationSeconds = null;

            try
            {
                // 1. Algorytm przedziałowy.
                var operations = logic.BuildRequiredOperations(detail);
                var (transform, arcs) = generator.Generate(detail, operations);

                var result = optimizer.SolveWithCut(transform, arcs, shearMin, shearMax, halfBlade);

                var phases = result == null
                    ? Array.Empty<long>()
                    : optimizer.BuildPhysicalPhases(transform, result.Groups).ToArray();

                planningSeconds = watch.Elapsed.TotalSeconds;

                // 2. Niezależne porównanie przypisań z dotychczasowym generatorem.
                var candidates = candidateGenerator.Generate(detail, operations);

                var expectedAssignments = candidates.SelectMany(c => c.Assignments.Select(a => (PhaseTicks: c.PhaseTicks, Assignment: a))).ToArray();
                var actualAssignments = arcs.SelectMany(a => a.GetAssignments(transform)).ToArray();

                bool assignmentsOK = expectedAssignments.Length == actualAssignments.Length && expectedAssignments.ToHashSet().SetEquals(actualAssignments);

                bool? coverOK = null;
                bool? displacementOK = null;
                double? maxDisplacement = null;

                // 3. Sprawdzamy pokrycie operacji i fazę cięcia.
                if (result != null)
                {
                    var selectedPhases = phases.ToHashSet();
                    var selectedCandidates = candidates.Where(c => selectedPhases.Contains(c.PhaseTicks)).ToArray();
                    var coveredOperations = selectedCandidates.SelectMany(c => c.Assignments).Select(a => a.OperationId).ToHashSet();

                    bool knifeOK = selectedPhases.Contains(result.CutPhaseTicks)
                        && result.KnifePositionTicks >= shearMin
                        && result.KnifePositionTicks <= shearMax
                        && PositionMath.PositiveModulo(result.CutPhaseTicks + halfBlade - result.KnifePositionTicks, transform.PeriodTicks) == 0;

                    coverOK = phases.Length == result.MinimumCycles
                        && selectedPhases.Count == phases.Length
                        && selectedCandidates.Length == phases.Length
                        && coveredOperations.SetEquals(operations.Select(o => o.Id))
                        && knifeOK;

                    // 4. Sprawdzamy cykliczne przesuwy fizyczne.
                    if (phases.Length > 0)
                    {
                        long previous = phases[^1] - transform.PeriodTicks;
                        long max = 0;
                        bool positive = true;

                        foreach (long phase in phases)
                        {
                            long displacement = phase - previous;

                            positive &= displacement > 0;
                            max = Math.Max(max, displacement);
                            previous = phase;
                        }

                        maxDisplacement = PositionMath.ToMillimeters(max);
                        displacementOK = positive && max <= displacementLimit;
                    }
                }

                // 5. Klasyfikacja wyniku relaksacji.
                string classification;
                string error = "";

                if (!assignmentsOK)
                {
                    classification = "ASSIGNMENT_ERROR";
                    errors++;
                    error = "Niezgodność przypisań z generatorem kandydatów.";
                }
                else if (result == null)
                {
                    bool cutPossible = candidates.Any(c => shearMin + PositionMath.PositiveModulo(c.PhaseTicks + halfBlade - shearMin, transform.PeriodTicks) <= shearMax);

                    if (cutPossible)
                    {
                        classification = "COVER_ERROR";
                        errors++;
                        error = "Istnieje dopuszczalna faza cięcia, ale nie znaleziono pokrycia.";
                    }
                    else
                    {
                        classification = "NO_COVER";
                        noCover++;
                    }
                }
                else if (coverOK != true)
                {
                    classification = "COVER_ERROR";
                    errors++;
                    error = "Nieprawidłowe pokrycie operacji lub faza cięcia.";
                }
                else
                {
                    classification = "COVER_OK";
                    passed++;

                    if (displacementOK == true)
                        displacementPassed++;
                }

                watch.Stop();
                validationSeconds = watch.Elapsed.TotalSeconds - planningSeconds.Value;

                // 6. Zapis raportu.
                WriteCase(detail,
                    operations.Count, arcs.Select(a => a.Residue).Distinct().Count(),
                    transform.PeriodTicks, result?.MinimumCycles,
                    string.Join(",", phases), result?.CutPhaseTicks,
                    result == null ? null : PositionMath.ToMillimeters(result.KnifePositionTicks),
                    maxDisplacement, displacementOK, coverOK, assignmentsOK,
                    planningSeconds, validationSeconds, watch.Elapsed.TotalSeconds,
                    classification, error);
            }
            catch (Exception ex)
            {
                watch.Stop();
                errors++;

                WriteCase(detail,
                    null, null, null, null, null, null, null,
                    null, null, null, null,
                    planningSeconds, validationSeconds, watch.Elapsed.TotalSeconds,
                    "ERROR", ex.Message);
            }
        }

        totalWatch.Stop();

        return
            $"Przetestowano: {testCases.Count}\n" +
            $"Poprawne pokrycia: {passed}\n" +
            $"Brak pokrycia z cięciem: {noCover}\n" +
            $"Pokrycia spełniające limit przesuwu: {displacementPassed}\n" +
            $"Błędy: {errors}\n" +
            $"Łączny czas: {totalWatch.Elapsed.TotalSeconds:F2} s\n\n" +
            $"Raport: {reportPath}";
    }

    public string RunFixedPhaseComparison(string reportPath, double maxSeconds = 0.1)
    {
        EnsureExperimentalLayoutSupported();

        var logic = new ProductionLogic(_machine);
        var generator = new CycleCandidateGenerator(_machine);
        var hybrid = new HybridOptimizer(_machine);
        var mcf = new MinCostFlowBalancer(_machine);
        var cpSat = new CpSatFixedPhaseBalancer(_machine);
        var validator = new OptimizationResultValidator(_machine);

        var testCases = BuildTestCases();
        var totalWatch = Stopwatch.StartNew();

        int completed = 0;

        using var writer = new StreamWriter(reportPath, false, System.Text.Encoding.UTF8);

        string[] columns =
        [
            "CaseIndex", "SerrationEnabled", "Length", "MarginLeft", "MarginRight", "Pitch", "Type",
        "Operations", "Candidates", "Cycles", "PhaseTicks", "CutPhaseTicks", "KnifePositionTicks",
        "ArcSolutionUsed", "BaselineSeconds", "InitialCost", "InitialLoads",
        "Solver", "BudgetSeconds", "Status", "NativeStatus", "BalanceSeconds", "EndToEndSeconds",
        "IdealLowerBound", "GeometricLowerBound", "FinalCost", "CostReduction",
        "FixedPhaseOptimal", "GlobalOptimal", "P0OK", "P1OK", "FixedPhasesPreserved", "CostOK",
        "StandardLoads", "SerrationLoads", "TotalLoads",
        "MinLoad", "MaxLoad", "LoadSpread", "SinglePunchCycles", "LowLoadCycles", "Error"
        ];

        void WriteRow(Dictionary<string, object?> row)
        {
            writer.WriteLine(string.Join(";", columns.Select(column =>
                "\"" + (Convert.ToString(row.GetValueOrDefault(column), CultureInfo.InvariantCulture) ?? "").Replace("\"", "\"\"") + "\"")));

            writer.Flush();
        }

        writer.WriteLine(string.Join(";", columns));

        foreach (var detail in testCases)
        {
            var row = new Dictionary<string, object?>
            {
                ["CaseIndex"] = completed + 1,
                ["SerrationEnabled"] = _machine.EnableSerration,
                ["Length"] = detail.Length,
                ["MarginLeft"] = detail.MarginLeft,
                ["MarginRight"] = detail.MarginRight,
                ["Pitch"] = detail.HolePitch,
                ["Type"] = detail.Type,
                ["BudgetSeconds"] = double.IsPositiveInfinity(maxSeconds) ? "Unlimited" : maxSeconds
            };

            try
            {
                // 1. Jeden wspólny harmonogram bazowy.
                var baselineWatch = Stopwatch.StartNew();

                var operations = logic.BuildRequiredOperations(detail);
                var candidates = generator.Generate(detail, operations);

                var incumbent = hybrid.Optimize(detail, operations, candidates, out _, out bool arcSolutionUsed);
                var candidatesByPhase = candidates.ToDictionary(c => c.PhaseTicks);

                // Niezależna kontrola poprawności harmonogramu.
                bool CheckPlan(OptimizationResult plan)
                {
                    if (!plan.HasSolution || !CheckOperationCoverage(operations, plan))
                        return false;

                    if (plan.Cycles.Select(c => c.PhaseTicks).Distinct().Count() != plan.CycleCount)
                        return false;

                    foreach (var cycle in plan.Cycles)
                    {
                        if (cycle.Assignments.Count == 0 || !candidatesByPhase.TryGetValue(cycle.PhaseTicks, out var candidate))
                            return false;

                        if (cycle.Assignments.Any(a => !candidate.Assignments.Contains(a)))
                            return false;
                    }

                    return validator.ValidateResult(detail, plan, out _, out _).Count == 0;
                }

                bool baselineValid = CheckPlan(incumbent) && incumbent.CycleCountOptimal;

                baselineWatch.Stop();

                row["BaselineSeconds"] = baselineWatch.Elapsed.TotalSeconds;
                row["Operations"] = operations.Count;
                row["Candidates"] = candidates.Count;
                row["Cycles"] = incumbent.CycleCount;
                row["ArcSolutionUsed"] = arcSolutionUsed;

                if (!baselineValid)
                    throw new InvalidOperationException("Harmonogram bazowy nie spełnia P0/P1.");

                long initialCost = MinCostFlowBalancer.CalculateBalanceCost(incumbent.Cycles);

                row["InitialCost"] = initialCost;
                row["InitialLoads"] = string.Join(",", incumbent.Cycles.Select(c => c.TotalPunchCount));
                row["PhaseTicks"] = string.Join(",", incumbent.Cycles.Select(c => c.PhaseTicks));
                row["CutPhaseTicks"] = incumbent.Cycles.Single(c => c.IsCutActive).PhaseTicks;
                row["KnifePositionTicks"] = incumbent.KnifePositionTicks;
                row["IdealLowerBound"] = BalanceLowerBoundCalculator.CalculateIdeal(operations.Count, incumbent.CycleCount);

                // 2. Wspólne raportowanie wyników obu balancerów.
                void RunSolver(string name, Func<(OptimizationResult Result, string Status,
                    long InitialCost, long FinalCost, long? LowerBound, bool FixedOptimal,
                    bool GlobalOptimal, string? NativeStatus, string? Error)> solve)
                {
                    var solverRow = new Dictionary<string, object?>(row)
                    {
                        ["Solver"] = name
                    };

                    var watch = Stopwatch.StartNew();

                    try
                    {
                        var balance = solve();

                        watch.Stop();

                        var result = balance.Result;
                        var loads = result.Cycles.Select(c => c.TotalPunchCount).ToArray();

                        bool p0OK = CheckPlan(result);
                        bool p1OK = p0OK && result.CycleCountOptimal && result.CycleCount == incumbent.CycleCount;

                        bool phasesPreserved = result.PeriodTicks == incumbent.PeriodTicks
                            && result.KnifePositionTicks == incumbent.KnifePositionTicks
                            && result.Cycles.Select(c => (c.PhaseTicks, c.IsCutActive))
                                .SequenceEqual(incumbent.Cycles.Select(c => (c.PhaseTicks, c.IsCutActive)));

                        long finalCost = MinCostFlowBalancer.CalculateBalanceCost(result.Cycles);

                        bool costOK = initialCost == balance.InitialCost
                            && finalCost == balance.FinalCost
                            && finalCost <= initialCost
                            && (!balance.LowerBound.HasValue || finalCost >= balance.LowerBound.Value);

                        solverRow["Status"] = balance.Status;
                        solverRow["NativeStatus"] = balance.NativeStatus;
                        solverRow["GeometricLowerBound"] = balance.LowerBound;
                        solverRow["FinalCost"] = finalCost;
                        solverRow["CostReduction"] = initialCost - finalCost;
                        solverRow["FixedPhaseOptimal"] = balance.FixedOptimal;
                        solverRow["GlobalOptimal"] = balance.GlobalOptimal;
                        solverRow["P0OK"] = p0OK;
                        solverRow["P1OK"] = p1OK;
                        solverRow["FixedPhasesPreserved"] = phasesPreserved;
                        solverRow["CostOK"] = costOK;

                        solverRow["StandardLoads"] = string.Join(",", result.Cycles.Select(c => c.StandardPunchCount));
                        solverRow["SerrationLoads"] = string.Join(",", result.Cycles.Select(c => c.SerrationPunchCount));
                        solverRow["TotalLoads"] = string.Join(",", loads);

                        solverRow["MinLoad"] = loads.Min();
                        solverRow["MaxLoad"] = loads.Max();
                        solverRow["LoadSpread"] = loads.Max() - loads.Min();
                        solverRow["SinglePunchCycles"] = loads.Count(n => n == 1);
                        solverRow["LowLoadCycles"] = loads.Count(n => n <= 3);
                        solverRow["Error"] = balance.Error;

                        if (!p0OK || !p1OK || !phasesPreserved || !costOK)
                            solverRow["Error"] = $"Błąd niezależnej walidacji. {balance.Error}";
                    }
                    catch (Exception ex)
                    {
                        watch.Stop();

                        solverRow["Status"] = "Exception";
                        solverRow["Error"] = ex.Message;
                    }

                    solverRow["BalanceSeconds"] = watch.Elapsed.TotalSeconds;
                    solverRow["EndToEndSeconds"] = baselineWatch.Elapsed.TotalSeconds + watch.Elapsed.TotalSeconds;

                    WriteRow(solverRow);
                }

                void RunMcf()
                {
                    RunSolver("MCF", () =>
                    {
                        var b = mcf.Balance(detail, incumbent, operations, candidates, maxSeconds);

                        return (b.Result, b.Status.ToString(), b.InitialCost, b.FinalCost,
                            b.GeometricLowerBound, b.FixedPhaseOptimal, b.GlobalOptimal, null, b.Error);
                    });
                }

                void RunCpSat()
                {
                    RunSolver("CP-SAT", () =>
                    {
                        var b = cpSat.Balance(detail, incumbent, operations, candidates, maxSeconds);

                        return (b.Result, b.Status.ToString(), b.InitialCost, b.FinalCost,
                            b.GeometricLowerBound, b.FixedPhaseOptimal, b.GlobalOptimal,
                            b.SolverStatus?.ToString(), b.Error);
                    });
                }

                // 3. Naprzemienna kolejność ogranicza wpływ rozgrzania środowiska.
                if (completed % 2 == 0)
                {
                    RunMcf();
                    RunCpSat();
                }
                else
                {
                    RunCpSat();
                    RunMcf();
                }
            }
            catch (Exception ex)
            {
                row["Solver"] = "Baseline";
                row["Status"] = "Exception";
                row["Error"] = ex.Message;

                WriteRow(row);
            }

            completed++;

            Debug.WriteLine($"Balance benchmark {completed}/{testCases.Count} | L={detail.Length:F2} | P={detail.HolePitch:F2} | Typ={detail.Type}");
        }

        totalWatch.Stop();

        return $"Przetestowano: {completed}\nŁączny czas: {totalWatch.Elapsed.TotalSeconds:F2} s\nRaport: {reportPath}";
    }

    private void EnsureExperimentalLayoutSupported()
    {
        if (_machine.EnableSerration && _machine.ToolLayout != SerrationModuleLayout.SerSerStdStd)
            throw new NotSupportedException("Algorytmy eksperymentalne obsługują wyłącznie układ SER-SER-STD-STD.");
    }

    public (int Cases, int Rows, int Errors) RunBalanced(string reportPath, int maxExtraCycles = 3, int width = 64)
    {
        var planner = new BalancedPhasePlanner(_machine);
        var baselinePlanner = new PhasePackagePlanner(_machine);
        var validator = new ProductionValidator(_machine);
        var analyzer = new ToolLoadAnalyzer(_machine);
        var testCases = BuildTestCases();

        int rows = 0;
        int errors = 0;

        // Rozgrzanie JIT poza pomiarem.
        baselinePlanner.GeneratePeriod(testCases[0], PhaseBalanceMode.Moment);
        planner.GenerateCandidates(testCases[0], maxExtraCycles, width);

        using var writer = new StreamWriter(reportPath, false, System.Text.Encoding.UTF8);

        string[] columns =
        [
            "CaseIndex", "Length", "MarginLeft", "MarginRight", "Pitch", "Type", "Layout",
        "Mode", "ExtraCycles", "BaselineCycles", "RequestedCycles", "Cycles", "Operations",
        "BaselinePlanningMs", "CandidateBatchMs", "Status", "Errors",
        "MaxAbsMoment", "RmsMoment", "SumSquaredMomentTicks", "SumSquaredForce",
        "ForceCV", "MinForce", "MaxForce", "MeanForce",
        "SinglePunchCycles", "TinyCycles", "HeavyCycles",
        "MeanAbsEccentricity", "MaxAbsEccentricity",
        "KnifePosition", "MinDisplacement", "MaxDisplacement",
        "TotalLoads", "StandardLoads", "SerrationLoads", "MomentTicks",
        "PunchMasksHex", "PhaseTicks", "DisplacementTicks", "CutFlags"
        ];

        writer.WriteLine(string.Join(";", columns));

        for (int index = 0; index < testCases.Count; index++)
        {
            var detail = testCases[index];

            var common = new Dictionary<string, object?>
            {
                ["CaseIndex"] = index + 1,
                ["Length"] = detail.Length,
                ["MarginLeft"] = detail.MarginLeft,
                ["MarginRight"] = detail.MarginRight,
                ["Pitch"] = detail.HolePitch,
                ["Type"] = detail.Type,
                ["Layout"] = (int)_machine.ToolLayout
            };

            try
            {
                var watch = Stopwatch.StartNew();
                var baseline = baselinePlanner.GeneratePeriod(detail, PhaseBalanceMode.Moment);
                watch.Stop();

                common["BaselinePlanningMs"] = watch.Elapsed.TotalMilliseconds;
                common["BaselineCycles"] = baseline.Count;

                var reference = analyzer.AnalyzePeriod(baseline);

                long referenceH = reference.Cycles.Sum(c => Square(PositionMath.ToTicks(c.Moment)));
                long referenceKB = baseline.Count * reference.Cycles.Sum(c => Square(c.TotalForce));

                watch.Restart();
                var candidates = planner.GenerateCandidates(detail, maxExtraCycles, width);
                watch.Stop();

                common["CandidateBatchMs"] = watch.Elapsed.TotalMilliseconds;

                if (!candidates.Select(c => c.Cycles).SequenceEqual(Enumerable.Range(baseline.Count, maxExtraCycles + 1)))
                    throw new InvalidOperationException("Niepoprawny zakres budżetów taktów.");

                WritePlan("Moment8", 0, baseline);

                foreach (var candidate in candidates)
                {
                    int extra = candidate.Cycles - baseline.Count;

                    WritePlan("Peak", extra, candidate.Peak);
                    WritePlan("Guarded", extra, candidate.Guarded);
                }

                void WritePlan(string mode, int extra, IReadOnlyList<SimulationStep>? steps)
                {
                    var row = new Dictionary<string, object?>(common)
                    {
                        ["Mode"] = mode,
                        ["ExtraCycles"] = extra,
                        ["RequestedCycles"] = baseline.Count + extra
                    };

                    if (steps == null)
                    {
                        row["Status"] = extra == 0 ? "ERROR" : "NOT_FOUND";
                        row["Errors"] = "Nie znaleziono harmonogramu.";
                        WriteRow(row);
                        return;
                    }

                    var validationErrors = validator.ValidatePeriod(detail, steps)
                        .Concat(validator.ValidateDisplacements(detail, steps))
                        .Concat(validator.ValidateKnife(detail, steps)).ToList();

                    if (steps.Count != baseline.Count + extra)
                        validationErrors.Add("Niepoprawna liczba taktów.");

                    if (steps.Count == 0 || !steps[^1].IsCutActive || steps.Count(s => s.IsCutActive) != 1)
                        validationErrors.Add("Niepoprawna synchronizacja cięcia.");

                    var load = analyzer.AnalyzePeriod(steps);
                    var moments = load.Cycles.Select(c => PositionMath.ToTicks(c.Moment)).ToArray();
                    var forces = load.Cycles.Select(c => c.TotalForce).ToArray();

                    long h = moments.Sum(m => Square(m));
                    long b = forces.Sum(f => Square(f));

                    int tiny = forces.Count(f => f <= 3);
                    int heavy = forces.Count(f => f >= 29);

                    if (mode == "Guarded")
                    {
                        if (moments.Max(m => Math.Abs(m)) > PositionMath.ToTicks(reference.MaxAbsMoment) ||
                            h > referenceH || steps.Count * b > referenceKB ||
                            load.SinglePunchCycles > reference.SinglePunchCycles ||
                            tiny > reference.Cycles.Count(c => c.TotalForce <= 3) ||
                            heavy > reference.Cycles.Count(c => c.TotalForce >= 29))
                            validationErrors.Add("Pogorszenie parametrów Guarded względem Moment8.");
                    }

                    long periodTicks = PositionMath.ToTicks(detail.Length) + PositionMath.ToTicks(_machine.BladeWidth);

                    row["Status"] = validationErrors.Count == 0 ? "OK" : "ERROR";
                    row["Errors"] = string.Join(" | ", validationErrors);
                    row["Cycles"] = steps.Count;
                    row["Operations"] = load.TotalPunches;
                    row["MaxAbsMoment"] = load.MaxAbsMoment;
                    row["RmsMoment"] = load.RmsMoment;
                    row["SumSquaredMomentTicks"] = h;
                    row["SumSquaredForce"] = b;
                    row["ForceCV"] = load.ForceCV;
                    row["MinForce"] = load.MinForce;
                    row["MaxForce"] = load.MaxForce;
                    row["MeanForce"] = load.MeanForce;
                    row["SinglePunchCycles"] = load.SinglePunchCycles;
                    row["TinyCycles"] = tiny;
                    row["HeavyCycles"] = heavy;
                    row["MeanAbsEccentricity"] = load.MeanAbsEccentricity;
                    row["MaxAbsEccentricity"] = load.MaxAbsEccentricity;
                    row["KnifePosition"] = steps[^1].CutTargetX;
                    row["MinDisplacement"] = steps.Min(s => s.StepDisplacement);
                    row["MaxDisplacement"] = steps.Max(s => s.StepDisplacement);
                    row["TotalLoads"] = string.Join(",", forces);
                    row["StandardLoads"] = string.Join(",", load.Cycles.Select(c => c.StandardPunches));
                    row["SerrationLoads"] = string.Join(",", load.Cycles.Select(c => c.SerrationPunches));
                    row["MomentTicks"] = string.Join(",", moments);
                    row["PunchMasksHex"] = string.Join(",", steps.Select(s => s.PunchesMask.ToString("X8")));
                    row["PhaseTicks"] = string.Join(",", steps.Select(s => PositionMath.PositiveModulo(PositionMath.ToTicks(s.Delta), periodTicks)));
                    row["DisplacementTicks"] = string.Join(",", steps.Select(s => PositionMath.ToTicks(s.StepDisplacement)));
                    row["CutFlags"] = string.Join(",", steps.Select(s => s.IsCutActive ? 1 : 0));

                    WriteRow(row);
                }
            }
            catch (Exception ex)
            {
                common["Status"] = "ERROR";
                common["Errors"] = ex.ToString();
                WriteRow(common);
            }

            Debug.WriteLine($"Balanced L{(int)_machine.ToolLayout}: {index + 1}/{testCases.Count}");
        }

        return (testCases.Count, rows, errors);

        static long Square(long value) => value * value;

        void WriteRow(Dictionary<string, object?> row)
        {
            writer.WriteLine(string.Join(";", columns.Select(column =>
                "\"" + (Convert.ToString(row.GetValueOrDefault(column), CultureInfo.InvariantCulture) ?? "").Replace("\"", "\"\"") + "\"")));

            writer.Flush();
            rows++;

            if (Equals(row.GetValueOrDefault("Status"), "ERROR"))
                errors++;
        }
    }
}