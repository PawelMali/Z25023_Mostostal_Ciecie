using System;
using System.Collections.Generic;
using System.Linq;
using Z25023_Mostostal_Cięcie.Core.Optimization;

namespace Z25023_Mostostal_Cięcie.Core;

public class ProductionValidator
{
    private readonly MachineConfig _machine;

    public ProductionValidator(MachineConfig machine)
    {
        _machine = machine;
    }

    /// <summary>
    /// Sprawdza geometrię jednego pełnego okresu produkcyjnego na podstawie delt i masek PLC.
    /// </summary>
    public List<string> ValidatePeriod(DetailConfig detail, IReadOnlyList<SimulationStep> steps)
    {
        var errors = new List<string>();

        if (steps.Count == 0)
        {
            errors.Add("Brak taktów produkcyjnych.");
            return errors;
        }

        if (_machine.MaxPunches is < 1 or > 32)
        {
            errors.Add("Liczba stempli poza zakresem maski PLC.");
            return errors;
        }

        long periodTicks = PositionMath.ToTicks(detail.Length) + PositionMath.ToTicks(_machine.BladeWidth);

        uint allowedMask = _machine.MaxPunches == 32 ? uint.MaxValue : (1u << _machine.MaxPunches) - 1u;

        // 1. Geometria wymagana.
        var logic = new ProductionLogic(_machine);
        var requiredOperations = logic.BuildRequiredOperations(detail);
        var expected = requiredOperations.GroupBy(o => (o.Kind, X: PositionMath.ToTicks(o.PhysicalX))).ToDictionary(g => g.Key, g => g.Count());

        // 2. Geometria rzeczywiście wykonana.
        var actual = new Dictionary<(OperationKind Kind, long X), int>();

        foreach (var step in steps)
        {
            // Zakaz pustych taktów, również samodzielnego cięcia.
            if (step.PunchesMask == 0)
            {
                errors.Add(step.IsCutActive
                    ? $"Takt {step.StepNumber}: cięcie bez aktywnych stempli."
                    : $"Takt {step.StepNumber}: pusty takt.");
            }

            // Kontrola bitów spoza zakresu dostępnych stempli.
            uint invalidMask = step.PunchesMask & ~allowedMask;

            if (invalidMask != 0)
            {
                errors.Add($"Takt {step.StepNumber}: niedozwolone bity maski stempli 0x{invalidMask:X8}.");
            }

            long deltaTicks = PositionMath.ToTicks(step.Delta);

            for (int i = 0; i < _machine.MaxPunches; i++)
            {
                if ((step.PunchesMask & (1u << i)) == 0)
                    continue;

                long punchTicks = PositionMath.ToTicks(_machine.GetPhysicalPunchPosition(i));
                long absoluteX = deltaTicks - punchTicks;
                long detailX = PositionMath.PositiveModulo(absoluteX, periodTicks);

                OperationKind kind = _machine.IsSerrationPunch(i) ? OperationKind.Serration : OperationKind.Standard;

                var key = (Kind: kind, X: detailX);

                actual.TryGetValue(key, out int count);
                actual[key] = count + 1;
            }
        }

        // 3. Sprawdzenie brakujących operacji.
        foreach (var item in expected)
        {
            actual.TryGetValue(item.Key, out int actualCount);

            if (actualCount < item.Value)
            {
                errors.Add($"Brakujące: {item.Key.Kind}, X={PositionMath.ToMillimeters(item.Key.X):F2} mm, brakuje: {item.Value - actualCount}");
            }
        }

        // 4. Sprawdzenie nadmiarowych operacji.
        foreach (var item in actual)
        {
            expected.TryGetValue(item.Key, out int expectedCount);

            if (expectedCount == 0)
            {
                errors.Add($"Nieplanowane: {item.Key.Kind}, X={PositionMath.ToMillimeters(item.Key.X):F2} mm, liczba: {item.Value}");
            }
            else if (item.Value > expectedCount)
            {
                errors.Add($"Powielone: {item.Key.Kind}, X={PositionMath.ToMillimeters(item.Key.X):F2} mm, liczba: {item.Value}");
            }
        }

        return errors;
    }

    /// <summary>
    /// Sprawdza poprawność przesuwów materiału w powtarzalnym okresie produkcyjnym.
    /// </summary>
    public List<string> ValidateDisplacements(DetailConfig detail, IReadOnlyList<SimulationStep> steps)
    {
        var errors = new List<string>();

        if (steps.Count == 0)
        {
            errors.Add("Brak taktów produkcyjnych.");
            return errors;
        }

        long periodTicks = PositionMath.ToTicks(detail.Length) + PositionMath.ToTicks(_machine.BladeWidth);
        long maxDisplacementTicks = PositionMath.ToTicks(_machine.MaxDisplacement);

        if (maxDisplacementTicks <= 0)
        {
            errors.Add("Maksymalny przesuw materiału musi być dodatni.");
            return errors;
        }

        long totalDisplacement = 0;

        // Ostatni takt poprzedniego okresu.
        long previousDelta = PositionMath.ToTicks(steps.Last().Delta) - periodTicks;

        foreach (var step in steps)
        {
            long currentDelta = PositionMath.ToTicks(step.Delta);
            long displacement = PositionMath.ToTicks(step.StepDisplacement);
            long expectedDisplacement = currentDelta - previousDelta;

            // 1. Zakaz cofania materiału i pustych przesuwów.
            if (displacement <= 0)
            {
                errors.Add($"Takt {step.StepNumber}: niedodatni przesuw materiału {step.StepDisplacement:F2} mm.");
            }

            // 2. Kontrola maksymalnego przesuwu materiału.
            if (displacement > maxDisplacementTicks)
            {
                errors.Add($"Takt {step.StepNumber}: przesuw {step.StepDisplacement:F2} mm przekracza limit {_machine.MaxDisplacement:F2} mm.");
            }

            // 3. Kontrola kolejności delt.
            if (expectedDisplacement <= 0)
            {
                errors.Add($"Takt {step.StepNumber}: nieprawidłowa kolejność delt.");
            }

            // 4. Zgodność przesuwu z różnicą delt.
            if (displacement != expectedDisplacement)
            {
                errors.Add($"Takt {step.StepNumber}: przesuw {step.StepDisplacement:F2} mm, oczekiwano {PositionMath.ToMillimeters(expectedDisplacement):F2} mm.");
            }

            totalDisplacement += displacement;
            previousDelta = currentDelta;
        }

        // 5. Kontrola długości pełnego okresu.
        if (totalDisplacement != periodTicks)
        {
            errors.Add($"Nieprawidłowa suma przesuwów: {PositionMath.ToMillimeters(totalDisplacement):F2} mm, oczekiwano {PositionMath.ToMillimeters(periodTicks):F2} mm.");
        }

        return errors;
    }

    /// <summary>
    /// Sprawdza synchronizację cięcia oraz stałą pozycję gilotyny w okresie produkcyjnym.
    /// </summary>
    public List<string> ValidateKnife(DetailConfig detail, IReadOnlyList<SimulationStep> steps)
    {
        var errors = new List<string>();

        if (steps.Count == 0)
        {
            errors.Add("Brak taktów produkcyjnych.");
            return errors;
        }

        long periodTicks = PositionMath.ToTicks(detail.Length) + PositionMath.ToTicks(_machine.BladeWidth);

        long halfBladeWidth = PositionMath.ToTicks(_machine.BladeWidth / 2.0);

        long shearMin = PositionMath.ToTicks(_machine.ShearMin);

        long shearMax = PositionMath.ToTicks(_machine.ShearMax);

        // Pozycja gilotyny obowiązująca podczas całego okresu.
        long knifePosition = PositionMath.ToTicks(steps[0].CutTargetX);

        // 1. Kontrola zakresu mechanicznego.
        if (knifePosition < shearMin || knifePosition > shearMax)
        {
            errors.Add($"Pozycja gilotyny poza zakresem: {PositionMath.ToMillimeters(knifePosition):F2} mm.");
        }

        int cutCount = 0;

        foreach (var step in steps)
        {
            long currentKnifePosition = PositionMath.ToTicks(step.CutTargetX);

            // 2. Kontrola stałej pozycji gilotyny.
            if (currentKnifePosition != knifePosition)
            {
                errors.Add($"Takt {step.StepNumber}: zmiana pozycji gilotyny podczas produkcji.");
            }

            if (!step.IsCutActive)
                continue;

            cutCount++;

            // 3. Kontrola rzeczywistej pozycji cięcia.
            long deltaTicks = PositionMath.ToTicks(step.Delta);

            long shifted = deltaTicks - currentKnifePosition + halfBladeWidth;

            long remainder = PositionMath.PositiveModulo(shifted, periodTicks);

            // Odległość od najbliższego prawidłowego środka rzazu.
            long cutError = Math.Min(remainder, periodTicks - remainder);

            if (cutError != 0)
            {
                errors.Add(
                    $"Takt {step.StepNumber}: " +
                    $"nieprawidłowa pozycja cięcia, " +
                    $"odchylenie " +
                    $"{PositionMath.ToMillimeters(cutError):F2} mm.");
            }
        }

        // 4. Dokładnie jedno cięcie na okres.
        if (cutCount != 1)
        {
            errors.Add($"Nieprawidłowa liczba cięć: {cutCount}. Oczekiwano dokładnie jednego.");
        }

        return errors;
    }

    /// <summary>
    /// Sprawdza fizyczną poprawność harmonogramu zwróconego przez optymalizator.
    /// </summary>
    public List<string> ValidateResult(DetailConfig detail, OptimizationResult result, out double? minDisplacement, out double? maxDisplacement)
    {
        minDisplacement = null;
        maxDisplacement = null;

        if (result.Cycles.Count == 0 || !result.KnifePosition.HasValue)
            return new List<string> { "Niekompletny harmonogram produkcyjny." };

        // Kontrola okresu i zakresu faz produkcyjnych.
        long periodTicks = PositionMath.ToTicks(detail.Length) + PositionMath.ToTicks(_machine.BladeWidth);

        if (result.PeriodTicks != periodTicks)
            return new List<string> { "Nieprawidłowy okres produkcyjny." };

        foreach (var cycle in result.Cycles)
        {
            if (cycle.PhaseTicks < 0 || cycle.PhaseTicks >= periodTicks)
                return new List<string> { "Faza poza zakresem okresu produkcyjnego." };

            // Kontrola przypisań przed utworzeniem maski PLC.
            if (cycle.Assignments.Any(a => a.PunchIndex < 0 || a.PunchIndex >= _machine.MaxPunches || a.PunchIndex >= 32))
                return new List<string> { "Nieprawidłowy indeks stempla." };

            if (cycle.Assignments.Select(a => a.PunchIndex).Distinct().Count() != cycle.Assignments.Count)
                return new List<string> { "Powielone przypisanie stempla w takcie." };
        }

        var cycles = result.Cycles.OrderBy(c => c.PhaseTicks).ToList();
        var steps = new List<SimulationStep>();

        long previousDelta = cycles.Last().PhaseTicks - result.PeriodTicks;
        double knifeX = result.KnifePosition.Value;

        foreach (var cycle in cycles)
        {
            double delta = PositionMath.ToMillimeters(cycle.PhaseTicks);
            double displacement = PositionMath.ToMillimeters(cycle.PhaseTicks - previousDelta);

            steps.Add(new SimulationStep(steps.Count + 1, delta, displacement, 0, cycle.PunchesMask, cycle.IsCutActive, knifeX, "Optimizer"));

            previousDelta = cycle.PhaseTicks;
        }

        minDisplacement = steps.Min(s => s.StepDisplacement);
        maxDisplacement = steps.Max(s => s.StepDisplacement);

        var errors = new List<string>();

        errors.AddRange(ValidatePeriod(detail, steps));
        errors.AddRange(ValidateDisplacements(detail, steps));
        errors.AddRange(ValidateKnife(detail, steps));

        return errors;
    }
}