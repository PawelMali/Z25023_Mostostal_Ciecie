using Xunit;
using Z25023_Mostostal_Cięcie.Core;

namespace Z25023_Mostostal_Ciecie.Tests.Core;

public class PhasePackagePlannerTests
{
    [Fact]
    public void BuildCatalog_Layout6_ContainsAllLegalAssignments()
    {
        var machine = new MachineConfig
        {
            EnableSerration = true,
            ToolLayout = SerrationModuleLayout.StdSerSerStd
        };

        var detail = new DetailConfig(993, 30.3, 30.3, 33.3, CuttingType.T);
        var planner = new PhasePackagePlanner(machine);
        var catalog = planner.BuildCatalog(detail);

        Assert.Equal(1840, catalog.Count);
        Assert.Equal(115, catalog.Select(a => a.OperationId).Distinct().Count());
        Assert.Equal(90, catalog.Select(a => a.PhaseTicks).Distinct().Count());

        // Dwa odległe otwory możliwe do wykonania w jednym takcie.
        Assert.Contains(catalog, a => a.OperationId == 0 && a.PunchIndex == 28 && a.PhaseTicks == 44655);
        Assert.Contains(catalog, a => a.OperationId == 25 && a.PunchIndex == 3 && a.PhaseTicks == 44655);

        // Alternatywne stemple dla tej samej operacji w tej samej fazie.
        Assert.Contains(catalog, a => a.OperationId == 0 && a.PunchIndex == 0 && a.PhaseTicks == 51315);
        Assert.Contains(catalog, a => a.OperationId == 0 && a.PunchIndex == 30 && a.PhaseTicks == 51315);
    }

    [Fact]
    public void BuildInitialPackages_Layout6_MatchesReferencePrototype()
    {
        var machine = new MachineConfig
        {
            EnableSerration = true,
            ToolLayout = SerrationModuleLayout.StdSerSerStd
        };

        var detail = new DetailConfig(993, 30.3, 30.3, 33.3, CuttingType.T);
        var planner = new PhasePackagePlanner(machine);
        var packages = planner.BuildInitialPackages(detail);

        Assert.Equal(7, packages.Count);
        Assert.Equal(115, packages.Values.Sum(p => p.Count));
        Assert.Equal(115, packages.Values.SelectMany(p => p).Select(a => a.OperationId).Distinct().Count());

        var expected = new Dictionary<long, uint>
        {
            [8025] = 0x7FFBFFFEu,
            [54645] = 0x7F3FFFFAu,
            [29115] = 0x00FFFF00u,
            [30225] = 0x00FFFF00u,
            [75735] = 0x003FFE00u,
            [76845] = 0x003FFC00u,
            [81285] = 0x40000002u
        };

        foreach (var package in packages)
        {
            uint mask = package.Value.Aggregate(0u, (m, a) => m | (1u << a.PunchIndex));
            Assert.Equal(expected[package.Key], mask);
        }
    }

    [Fact]
    public void BuildCutCompatiblePackages_HandlesRestrictedKnifePosition()
    {
        var machine = new MachineConfig
        {
            EnableSerration = true,
            ToolLayout = SerrationModuleLayout.StdSerSerStd,
            ShearMin = 1915.05,
            ShearMax = 1915.05
        };

        var detail = new DetailConfig(1193, 30.4, 30.4, 33.3, CuttingType.T);
        var planner = new PhasePackagePlanner(machine);

        var initial = planner.BuildInitialPackages(detail);
        Assert.DoesNotContain(71305L, initial.Keys);

        var packages = planner.BuildCutCompatiblePackages(detail);

        Assert.Equal(10, packages.Count);
        Assert.Equal(139, packages.Values.Sum(p => p.Count));
        Assert.Contains(71305L, packages.Keys);

        uint cutMask = packages[71305].Aggregate(0u, (m, a) => m | (1u << a.PunchIndex));
        Assert.Equal(0xFFFFFFFCu, cutMask);

        // Przesunięcie gilotyny o jeden tick uniemożliwia synchronizację.
        var invalidMachine = machine with { ShearMin = 1915.06, ShearMax = 1915.06 };
        var invalidPlanner = new PhasePackagePlanner(invalidMachine);

        Assert.Throws<InvalidOperationException>(() => invalidPlanner.BuildCutCompatiblePackages(detail));
    }

    [Theory]
    [InlineData(900.0, 10, 34430L)]
    [InlineData(300.0, 11, 27750L)]
    [InlineData(200.0, 14, 17760L)]
    public void BuildFeasiblePackages_RepairsExcessiveDisplacements(double limit, int expectedCycles, long expectedMaxGap)
    {
        var machine = new MachineConfig
        {
            EnableSerration = true,
            ToolLayout = SerrationModuleLayout.StdSerSerStd,
            MaxDisplacement = limit
        };

        var detail = new DetailConfig(1193, 30.4, 30.4, 33.3, CuttingType.T);
        var planner = new PhasePackagePlanner(machine);
        var packages = planner.BuildFeasiblePackages(detail);

        Assert.Equal(expectedCycles, packages.Count);
        Assert.Equal(139, packages.Values.Sum(p => p.Count));
        Assert.Equal(139, packages.Values.SelectMany(p => p).Select(a => a.OperationId).Distinct().Count());
        Assert.All(packages.Values, p => Assert.NotEmpty(p));

        long period = 119900;
        var phases = packages.Keys.OrderBy(p => p).ToArray();

        var gaps = phases.Select((p, i) =>
            (i + 1 < phases.Length ? phases[i + 1] : phases[0] + period) - p).ToArray();

        Assert.Equal(expectedMaxGap, gaps.Max());
        Assert.Equal(period, gaps.Sum());
        Assert.All(gaps, g => Assert.InRange(g, 1L, PositionMath.ToTicks(limit)));
    }

    [Fact]
    public void GeneratePeriod_Layout6_ReturnsValidProductionPeriod()
    {
        var machine = new MachineConfig
        {
            EnableSerration = true,
            ToolLayout = SerrationModuleLayout.StdSerSerStd
        };

        var detail = new DetailConfig(993, 30.3, 30.3, 33.3, CuttingType.T);
        var planner = new PhasePackagePlanner(machine);
        var steps = planner.GeneratePeriod(detail);

        Assert.Equal(7, steps.Count);
        Assert.Equal(115, steps.Sum(s => System.Numerics.BitOperations.PopCount(s.PunchesMask)));
        Assert.Single(steps.Where(s => s.IsCutActive));
        Assert.True(steps[^1].IsCutActive);

        Assert.All(steps, s => Assert.Equal(208125L, PositionMath.ToTicks(s.CutTargetX)));

        long[] expectedPhases = [29115, 30225, 54645, 75735, 76845, 81285, 8025];
        long[] expectedDisplacements = [21090, 1110, 24420, 21090, 1110, 4440, 26640];

        Assert.Equal(expectedPhases, steps.Select(s => PositionMath.PositiveModulo(PositionMath.ToTicks(s.Delta), 99900)).ToArray());
        Assert.Equal(expectedDisplacements, steps.Select(s => PositionMath.ToTicks(s.StepDisplacement)).ToArray());

        var validator = new ProductionValidator(machine);

        Assert.Empty(validator.ValidatePeriod(detail, steps));
        Assert.Empty(validator.ValidateDisplacements(detail, steps));
        Assert.Empty(validator.ValidateKnife(detail, steps));
    }

    [Fact]
    public void GeneratePeriod_SingleCycle_UsesFullPeriodDisplacement()
    {
        var machine = new MachineConfig { EnableSerration = false };
        var detail = new DetailConfig(300, 30.4, 30.4, 33.3, CuttingType.T);
        var planner = new PhasePackagePlanner(machine);

        var step = Assert.Single(planner.GeneratePeriod(detail));

        Assert.True(step.IsCutActive);
        Assert.Equal(30600L, PositionMath.ToTicks(step.StepDisplacement));
    }

    [Theory]
    [InlineData(PhaseBalanceMode.Force, "FFF281C0,FD03FF00,FFFDC000,FFFD8000,00FFFF80,00FFE05F,00FFFF80,FF000E7F,E007FFE0,FF000D7F,FFC004FE,FFF181E0")]
    [InlineData(PhaseBalanceMode.Joint, "FF00FFC0,F900FF00,D001C000,C8018000,00FF0097,00FF00DF,00FF009B,FFFFFFFF,EFF7DFEF,FFFFFFFF,87410786,FF00FFE0")]
    public void GeneratePeriod_BalanceMode_MatchesReferencePrototype(PhaseBalanceMode mode, string expectedMasks)
    {
        var machine = new MachineConfig
        {
            EnableSerration = true,
            ToolLayout = SerrationModuleLayout.StdSerSerStd
        };

        var detail = new DetailConfig(1193, 30.4, 30.4, 11.1, CuttingType.T);
        var planner = new PhasePackagePlanner(machine);

        var initial = planner.GeneratePeriod(detail);
        var balanced = planner.GeneratePeriod(detail, mode);

        Assert.Equal(12, balanced.Count);
        Assert.Equal(207, balanced.Sum(s => System.Numerics.BitOperations.PopCount(s.PunchesMask)));

        Assert.Equal(expectedMasks, string.Join(",", balanced.Select(s => s.PunchesMask.ToString("X8"))));

        Assert.Equal(initial.Select(s => s.Delta), balanced.Select(s => s.Delta));
        Assert.Equal(initial.Select(s => s.StepDisplacement), balanced.Select(s => s.StepDisplacement));
        Assert.Equal(initial.Select(s => s.IsCutActive), balanced.Select(s => s.IsCutActive));
        Assert.Equal(initial.Select(s => s.CutTargetX), balanced.Select(s => s.CutTargetX));

        var validator = new ProductionValidator(machine);

        Assert.Empty(validator.ValidatePeriod(detail, balanced));
        Assert.Empty(validator.ValidateDisplacements(detail, balanced));
        Assert.Empty(validator.ValidateKnife(detail, balanced));
    }
}