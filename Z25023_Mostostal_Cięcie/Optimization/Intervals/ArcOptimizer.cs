using System;
using System.Collections.Generic;
using Z25023_Mostostal_Cięcie.Optimization.Reference;

namespace Z25023_Mostostal_Cięcie.Core.Optimization;

public class ArcOptimizer
{
    private readonly MachineConfig _machine;

    public ArcOptimizer(MachineConfig machine)
    {
        _machine = machine;
    }

    /// <summary>
    /// Próbuje wyznaczyć poprawny harmonogram z dowodem minimalnej liczby taktów.
    /// Wymaga pełnej listy kandydatów wygenerowanej dla tej samej geometrii.
    /// </summary>
    public OptimizationResult? TryOptimize(DetailConfig detail, IReadOnlyList<RequiredOperation> operations, IReadOnlyList<CycleCandidate> candidates, out int? arcMinimumCycles)
    {
        arcMinimumCycles = null;

        long maxDisplacementTicks = PositionMath.ToTicks(_machine.MaxDisplacement);
        long shearMin = PositionMath.ToTicks(_machine.ShearMin);
        long shearMax = PositionMath.ToTicks(_machine.ShearMax);
        long halfBlade = PositionMath.ToTicks(_machine.BladeWidth / 2.0);

        if (maxDisplacementTicks <= 0)
            throw new ArgumentException("Maksymalny przesuw materiału musi być dodatni.");

        // 1. Wyznaczenie dokładnego minimum pokrycia.
        var generator = new OperationArcGenerator(_machine);
        var (transform, arcs) = generator.Generate(detail, operations);

        var optimizer = new CircularArcOptimizer();
        var cover = optimizer.SolveWithCut(transform, arcs, shearMin, shearMax, halfBlade);

        if (cover == null)
            return null;

        arcMinimumCycles = cover.MinimumCycles;

        // 2. Wyznaczenie pełnej dolnej granicy.
        var referenceOptimizer = new CpSatReferenceOptimizer(_machine);

        int capacityMinimum = referenceOptimizer.CalculateTheoreticalMinimumCycles(operations, candidates);
        int displacementMinimum = checked((int)(1 + (transform.PeriodTicks - 1) / maxDisplacementTicks));

        int theoreticalMinimum = Math.Max(cover.MinimumCycles, Math.Max(capacityMinimum, displacementMinimum));

        // Pokrycie zawiera za mało faz, aby mogło spełnić pełne ograniczenia.
        if (cover.MinimumCycles != theoreticalMinimum)
            return null;

        // 3. Rekonstrukcja fizycznych przypisań.
        var cycles = ArcCycleBuilder.TryBuildCycles(transform, cover, operations, candidates);

        if (cycles == null || cycles.Count != theoreticalMinimum)
            return null;

        // 4. Budowa wyniku przed walidacją.
        var result = new OptimizationResult(
            Status: OptimizationStatus.Feasible,
            PeriodTicks: transform.PeriodTicks,
            KnifePositionTicks: cover.KnifePositionTicks,
            Cycles: cycles,
            RequiredOperationCount: operations.Count,
            TheoreticalMinimumCycles: theoreticalMinimum,
            SolverTimeSeconds: 0);

        // 5. Pełna kontrola dopuszczalności harmonogramu.
        if (!referenceOptimizer.IsValidIncumbent(result, operations, candidates, maxDisplacementTicks))
            return null;

        // 6. Obliczenie balansu bez jego optymalizacji.
        var balancer = new FixedPhaseBalancer(_machine);
        long balanceScore = balancer.CalculateBalanceScore(cycles);

        // 7. Potwierdzenie dowodu minimalnej liczby taktów.
        return result with
        {
            CycleCountOptimal = true,
            BalanceOptimal = balanceScore == 0,
            BalanceScore = balanceScore,
            InitialBalanceScore = balanceScore,
            Status = balanceScore == 0 ? OptimizationStatus.Optimal : OptimizationStatus.Feasible
        };
    }
}