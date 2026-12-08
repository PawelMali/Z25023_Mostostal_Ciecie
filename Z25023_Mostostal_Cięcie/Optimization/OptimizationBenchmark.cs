using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using Z25023_Mostostal_Cięcie.Optimization.Reference;

namespace Z25023_Mostostal_Cięcie.Core.Optimization;

public class OptimizationBenchmark
{
    private readonly MachineConfig _machine;

    public OptimizationBenchmark(MachineConfig machine)
    {
        _machine = machine;
    }

    public string Run(string reportPath, bool phaseOnly = false, bool balanceFixedPhases = false, bool refineGlobalBalance = false, bool unlimited = false, bool balanceReference = true)
    {
        var logic = new ProductionLogic(_machine);
        var generator = new CycleCandidateGenerator(_machine);
        var optimizer = new CpSatReferenceOptimizer(_machine);
        var phaseOptimizer = new CpSatPhaseOptimizer(_machine);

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
            "CutPhaseTicks");

        foreach (var detail in testCases)
        {
            Debug.WriteLine($"START {completed + 1}/{testCases.Count} | L={detail.Length:F2} | P={detail.HolePitch:F2} | Typ={detail.Type}");
            var watch = Stopwatch.StartNew();

            double? planningSeconds = null;
            double? validationSeconds = null;

            try
            {
                var operations = logic.BuildRequiredOperations(detail);

                var candidates = generator.Generate(detail, operations);

                var result = phaseOnly
                    ? phaseOptimizer.Optimize(detail, operations, candidates, balanceFixedPhases: balanceFixedPhases, refineGlobalBalance: refineGlobalBalance, unlimited: unlimited)
                    : optimizer.Optimize(detail, operations, candidates, balance: balanceReference);

                planningSeconds = watch.Elapsed.TotalSeconds;

                bool coverageOK = result.HasSolution && CheckOperationCoverage(operations, result);

                double? minDisplacement = null;
                double? maxDisplacement = null;

                var validationErrors = result.HasSolution
                    ? ValidateResult(detail, result, out minDisplacement, out maxDisplacement)
                    : new List<string>();

                watch.Stop();

                validationSeconds = watch.Elapsed.TotalSeconds - planningSeconds.Value;

                // P0 - poprawność technologiczna harmonogramu.
                bool p0OK = result.HasSolution && coverageOK && validationErrors.Count == 0;

                // P1 - udowodnione minimum liczby taktów poprawnego harmonogramu.
                bool p1OK = p0OK && result.CycleCountOptimal;

                bool isSlow = watch.Elapsed.TotalSeconds > 2.0;

                if (p0OK)
                {
                    validCases++;

                    if (p1OK)
                        provenOptimalCases++;
                    else
                        nonOptimalCases++;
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
                    string.Join(",", result.Cycles.Where(c => c.IsCutActive).Select(c => c.PhaseTicks)));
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
                    null, null, null, null, null, null);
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

    private List<string> ValidateResult(DetailConfig detail, OptimizationResult result, out double? minDisplacement, out double? maxDisplacement)
    {
        minDisplacement = null;
        maxDisplacement = null;

        if (result.Cycles.Count == 0 || !result.KnifePosition.HasValue)
            return new List<string> { "Niekompletny harmonogram produkcyjny." };

        var cycles = result.Cycles.OrderBy(c => c.PhaseTicks).ToList();
        var steps = new List<SimulationStep>();

        long previousDelta = cycles.Last().PhaseTicks - result.PeriodTicks;
        double knifeX = result.KnifePosition.Value;

        foreach (var cycle in cycles)
        {
            double delta = PositionMath.ToMillimeters(cycle.PhaseTicks);
            double displacement = PositionMath.ToMillimeters(cycle.PhaseTicks - previousDelta);

            steps.Add(new SimulationStep(
                StepNumber: steps.Count + 1,
                Delta: delta,
                StepDisplacement: displacement,
                FrontPosition: 0,
                PunchesMask: cycle.PunchesMask,
                IsCutActive: cycle.IsCutActive,
                CutTargetX: knifeX,
                Info: "CP-SAT"));

            previousDelta = cycle.PhaseTicks;
        }

        // Uwzględniamy wszystkie przesuwy, również przez granicę okresu.
        minDisplacement = steps.Min(s => s.StepDisplacement);
        maxDisplacement = steps.Max(s => s.StepDisplacement);

        var validator = new ProductionValidator(_machine);
        var errors = new List<string>();

        errors.AddRange(validator.ValidatePeriod(detail, steps));
        errors.AddRange(validator.ValidateDisplacements(detail, steps));
        errors.AddRange(validator.ValidateKnife(detail, steps));

        return errors;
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

    public string RunBaseline(string reportPath, bool optimizePackages = false)
    {
        var logic = new ProductionLogic(_machine);
        var validator = new ProductionValidator(_machine);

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

        WriteRow(
            "Length",
            "MarginLeft",
            "MarginRight",
            "Pitch",
            "Type",
            "Cycles",
            "CombinedCycles",
            "Operations",
            "StandardOperations",
            "SerrationOperations",
            "KnifePosition",
            "StandardChunks",
            "MinDisplacement",
            "MaxDisplacement",
            "GeometryOK",
            "DisplacementsOK",
            "KnifeOK",
            "PlanningMs",
            "Status",
            "Errors");

        foreach (var detail in testCases)
        {
            var watch = Stopwatch.StartNew();

            try
            {
                // 1. Uruchomienie algorytmu bazowego.
                double knifePosition = logic.CalculateOptimalKnifePosition(detail, out int optimalChunks);

                var allSteps = logic.GenerateProductionSteps(detail, 4, knifePosition, optimalChunks, optimizePackages);

                // 2. Wyznaczenie okresu produkcyjnego.
                var cutIndices = Enumerable.Range(0, allSteps.Count).Where(i => allSteps[i].IsCutActive).ToList();

                if (cutIndices.Count < 2)
                {
                    throw new InvalidOperationException("Brak pełnego okresu produkcyjnego.");
                }

                int startIndex = cutIndices.Count >= 3
                    ? cutIndices[1] + 1
                    : cutIndices[0] + 1;

                int endIndex = cutIndices.Count >= 3
                    ? cutIndices[2]
                    : cutIndices[1];

                var steps = allSteps.GetRange(startIndex, endIndex - startIndex + 1);

                watch.Stop();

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

                int serrationCount = steps.Sum(s => System.Numerics.BitOperations.PopCount(s.PunchesMask & serrationMask));

                int standardCount = steps.Sum(s => System.Numerics.BitOperations.PopCount(s.PunchesMask & ~serrationMask));

                int combinedCycles = steps.Count(s => (s.PunchesMask & serrationMask) != 0 && (s.PunchesMask & ~serrationMask) != 0);

                var errors = geometryErrors.Concat(displacementErrors).Concat(knifeErrors).ToList();

                if (isValid)
                    passed++;
                else
                    failed++;

                // 5. Zapis wyniku.
                WriteRow(
                    detail.Length,
                    detail.MarginLeft,
                    detail.MarginRight,
                    detail.HolePitch,
                    detail.Type,
                    steps.Count,
                    combinedCycles,
                    standardCount + serrationCount,
                    standardCount,
                    serrationCount,
                    steps[0].CutTargetX,
                    optimalChunks,
                    steps.Min(s => s.StepDisplacement),
                    steps.Max(s => s.StepDisplacement),
                    geometryOK,
                    displacementsOK,
                    knifeOK,
                    watch.Elapsed.TotalMilliseconds,
                    isValid ? "OK" : "VALIDATION_ERROR",
                    string.Join(" | ", errors));
            }
            catch (Exception ex)
            {
                watch.Stop();
                failed++;

                WriteRow(
                    detail.Length,
                    detail.MarginLeft,
                    detail.MarginRight,
                    detail.HolePitch,
                    detail.Type,
                    null, null, null, null, null,
                    null, null, null, null,
                    null, null, null,
                    watch.Elapsed.TotalMilliseconds,
                    "ERROR",
                    ex.Message);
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
}