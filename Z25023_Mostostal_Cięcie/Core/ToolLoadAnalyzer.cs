namespace Z25023_Mostostal_Cięcie.Core;

public record CycleLoad(
    int StandardPunches,
    int SerrationPunches,
    int TotalForce,
    double Moment,
    double? CenterOfForce,
    IReadOnlyList<int> ModuleLoads,
    double ModuleImbalance,
    double? RelativeModuleImbalance
);

public record PeriodLoad(
    IReadOnlyList<CycleLoad> Cycles,
    int CycleCount,
    int TotalPunches,
    int MinForce,
    int MaxForce,
    double MeanForce,
    double ForceStdDev,
    double ForceCV,
    double MaxAbsMoment,
    double RmsMoment,
    double MeanAbsEccentricity,
    double MaxAbsEccentricity,
    IReadOnlyList<int> ModuleLoads,
    double MeanModuleImbalance,
    double MaxModuleImbalance,
    double MeanRelativeModuleImbalance,
    int SinglePunchCycles
);

public class ToolLoadAnalyzer
{
    private readonly MachineConfig _machine;

    private const int ModuleCount = 4;
    private const int PunchesPerModule = 8;

    public ToolLoadAnalyzer(MachineConfig machine)
    {
        _machine = machine;
    }

    /// <summary>
    /// Analizuje względne obciążenie narzędzia dla pojedynczej maski stempli.
    /// </summary>
    public CycleLoad AnalyzeCycle(uint punchesMask)
    {
        int standardPunches = 0;
        int serrationPunches = 0;
        long momentTicks = 0;

        var moduleLoads = new int[ModuleCount];

        for (int i = 0; i < _machine.MaxPunches; i++)
        {
            if ((punchesMask & (1u << i)) == 0)
                continue;

            if (_machine.IsSerrationPunch(i))
                serrationPunches++;
            else
                standardPunches++;

            momentTicks += PositionMath.ToTicks(_machine.GetPhysicalPunchPosition(i));

            moduleLoads[i / PunchesPerModule]++;
        }

        int totalForce = standardPunches + serrationPunches;
        double moment = PositionMath.ToMillimeters(momentTicks);
        double? centerOfForce = totalForce > 0 ? moment / totalForce : null;

        double meanModuleLoad = (double)totalForce / ModuleCount;
        double moduleImbalance = moduleLoads.Sum(load => Math.Pow(load - meanModuleLoad, 2));

        double? relativeModuleImbalance = totalForce > 0
            ? moduleImbalance / (totalForce * totalForce)
            : null;

        return new CycleLoad(
            standardPunches, serrationPunches, totalForce, moment, centerOfForce,
            Array.AsReadOnly(moduleLoads), moduleImbalance, relativeModuleImbalance);
    }

    /// <summary>
    /// Analizuje obciążenie narzędzia w pełnym okresie produkcyjnym.
    /// </summary>
    public PeriodLoad AnalyzePeriod(IReadOnlyList<SimulationStep> steps)
    {
        if (steps.Count == 0)
            throw new ArgumentException("Brak taktów produkcyjnych.");

        var cycles = steps.Select(step => AnalyzeCycle(step.PunchesMask)).ToList();

        if (cycles.Any(c => c.TotalForce == 0))
            throw new ArgumentException("Okres zawiera pusty takt.");

        double meanForce = cycles.Average(c => c.TotalForce);
        double forceStdDev = Math.Sqrt(cycles.Average(c => Math.Pow(c.TotalForce - meanForce, 2)));

        double rmsMoment = Math.Sqrt(cycles.Average(c => c.Moment * c.Moment));

        var moduleLoads = new int[ModuleCount];

        foreach (var cycle in cycles)
        {
            for (int i = 0; i < ModuleCount; i++)
                moduleLoads[i] += cycle.ModuleLoads[i];
        }

        return new PeriodLoad(
            Cycles: cycles.AsReadOnly(),
            CycleCount: cycles.Count,
            TotalPunches: cycles.Sum(c => c.TotalForce),
            MinForce: cycles.Min(c => c.TotalForce),
            MaxForce: cycles.Max(c => c.TotalForce),
            MeanForce: meanForce,
            ForceStdDev: forceStdDev,
            ForceCV: forceStdDev / meanForce,
            MaxAbsMoment: cycles.Max(c => Math.Abs(c.Moment)),
            RmsMoment: rmsMoment,
            MeanAbsEccentricity: cycles.Average(c => Math.Abs(c.CenterOfForce!.Value)),
            MaxAbsEccentricity: cycles.Max(c => Math.Abs(c.CenterOfForce!.Value)),
            ModuleLoads: Array.AsReadOnly(moduleLoads),
            MeanModuleImbalance: cycles.Average(c => c.ModuleImbalance),
            MaxModuleImbalance: cycles.Max(c => c.ModuleImbalance),
            MeanRelativeModuleImbalance: cycles.Average(c => c.RelativeModuleImbalance!.Value),
            SinglePunchCycles: cycles.Count(c => c.TotalForce == 1));
    }
}