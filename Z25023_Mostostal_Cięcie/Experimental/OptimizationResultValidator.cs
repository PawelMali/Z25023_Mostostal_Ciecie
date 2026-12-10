using Z25023_Mostostal_Cięcie.Core;

namespace Z25023_Mostostal_Cięcie.Experimental;

public class OptimizationResultValidator
{
    private readonly MachineConfig _machine;

    public OptimizationResultValidator(MachineConfig machine)
    {
        _machine = machine;
    }

    public List<string> ValidateResult(DetailConfig detail, OptimizationResult result, out double? minDisplacement, out double? maxDisplacement)
    {
        minDisplacement = null;
        maxDisplacement = null;

        if (result.Cycles.Count == 0 || !result.KnifePosition.HasValue)
            return new List<string> { "Niekompletny harmonogram produkcyjny." };

        long periodTicks = PositionMath.ToTicks(detail.Length) + PositionMath.ToTicks(_machine.BladeWidth);

        if (result.PeriodTicks != periodTicks)
            return new List<string> { "Nieprawidłowy okres produkcyjny." };

        foreach (var cycle in result.Cycles)
        {
            if (cycle.PhaseTicks < 0 || cycle.PhaseTicks >= periodTicks)
                return new List<string> { "Faza poza zakresem okresu produkcyjnego." };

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

        var validator = new ProductionValidator(_machine);
        var errors = new List<string>();

        errors.AddRange(validator.ValidatePeriod(detail, steps));
        errors.AddRange(validator.ValidateDisplacements(detail, steps));
        errors.AddRange(validator.ValidateKnife(detail, steps));

        return errors;
    }
}