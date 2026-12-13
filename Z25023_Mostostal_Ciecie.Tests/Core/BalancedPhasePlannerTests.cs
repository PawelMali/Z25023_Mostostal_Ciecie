using System.Numerics;
using System.Reflection.PortableExecutable;
using Xunit;
using Z25023_Mostostal_Cięcie.Core;

namespace Z25023_Mostostal_Ciecie.Tests.Core;

public class BalancedPhasePlannerTests
{
    [Theory]
    [InlineData(993, 30.3, 33.3, CuttingType.T, 6, 3)]
    [InlineData(1193, 30.4, 11.1, CuttingType.T, 6, 3)]
    [InlineData(2500, 30.4, 11.1, CuttingType.P, 6, 3)]
    [InlineData(2500, 30.4, 33.3, CuttingType.P, 6, 3)]
    [InlineData(1104, 30.4, 11.1, CuttingType.T, 6, 1)]
    [InlineData(300, 30.4, 88.8, CuttingType.P, 1, 4)]
    [InlineData(300, 30.4, 88.8, CuttingType.T, 1, 4)]
    public void SplitCatalog_PreservesIndependentComponents(double length, double margin, double pitch, CuttingType type, int layout, int expectedCount)
    {
        var machine = new MachineConfig { EnableSerration = true, ToolLayout = (SerrationModuleLayout)layout };
        var detail = new DetailConfig(length, margin, margin, pitch, type);
        var catalog = new PhasePackagePlanner(machine).BuildCatalog(detail);

        var components = BalancedPhasePlanner.SplitCatalog(catalog);
        var assignments = components.SelectMany(c => c).ToArray();

        Assert.Equal(expectedCount, components.Count);
        Assert.Equal(catalog.Count, assignments.Length);
        Assert.True(catalog.ToHashSet().SetEquals(assignments));

        Assert.Equal(
            catalog.Select(a => a.OperationId).Distinct().Count(),
            components.Sum(c => c.Select(a => a.OperationId).Distinct().Count()));

        Assert.Equal(
            catalog.Select(a => a.PhaseTicks).Distinct().Count(),
            components.Sum(c => c.Select(a => a.PhaseTicks).Distinct().Count()));
    }

    [Theory]
    [InlineData(993, 30.3, 33.3, CuttingType.T)]
    [InlineData(2500, 30.4, 11.1, CuttingType.P)]
    [InlineData(1104, 30.4, 11.1, CuttingType.T)]
    public void BuildCoverage_PreservesAllOperationsAndAssignments(double length, double margin, double pitch, CuttingType type)
    {
        var machine = new MachineConfig { EnableSerration = true, ToolLayout = SerrationModuleLayout.StdSerSerStd };
        var detail = new DetailConfig(length, margin, margin, pitch, type);
        var catalog = new PhasePackagePlanner(machine).BuildCatalog(detail);

        foreach (var component in BalancedPhasePlanner.SplitCatalog(catalog))
        {
            var coverage = BalancedPhasePlanner.BuildCoverage(component);
            var assignments = coverage.Phases.SelectMany(p => p.Assignments).ToArray();

            Assert.Equal(component.Count, assignments.Length);
            Assert.True(component.ToHashSet().SetEquals(assignments));

            var union = coverage.Phases.Aggregate(BigInteger.Zero, (mask, p) => mask | p.OperationMask);

            Assert.Equal(coverage.FullMask, union);
            Assert.Equal(coverage.OperationIds.Length, (int)BigInteger.PopCount(union));

            foreach (var phase in coverage.Phases)
            {
                Assert.Equal(phase.Assignments.Select(a => a.OperationId).Distinct().Count(), (int)BigInteger.PopCount(phase.OperationMask));

                for (int i = 0; i < coverage.OperationIds.Length; i++)
                {
                    bool expected = phase.Assignments.Any(a => a.OperationId == coverage.OperationIds[i]);
                    bool actual = (phase.OperationMask & (BigInteger.One << i)) != BigInteger.Zero;

                    Assert.Equal(expected, actual);
                }
            }

            for (int i = 0; i < coverage.OperationIds.Length; i++)
            {
                BigInteger bit = BigInteger.One << i;
                var expected = Enumerable.Range(0, coverage.Phases.Length)
                    .Where(p => (coverage.Phases[p].OperationMask & bit) != BigInteger.Zero).ToArray();

                Assert.Equal(expected, coverage.PhaseIndicesByOperation[i]);
            }
        }
    }

    [Theory]
    [InlineData(5, 0, 0, 0)]
    [InlineData(6, 7, 8, 8)]
    [InlineData(7, 184, 217, 217)]
    public void GenerateCoverSets_G92_MatchesPython(int phaseCount, int a, int b, int c)
    {
        var machine = new MachineConfig { EnableSerration = true, ToolLayout = SerrationModuleLayout.StdSerSerStd };
        var detail = new DetailConfig(2500, 30.4, 30.4, 11.1, CuttingType.P);
        var catalog = new PhasePackagePlanner(machine).BuildCatalog(detail);

        var components = BalancedPhasePlanner.SplitCatalog(catalog);
        Assert.Equal(3, components.Count);

        var counts = new List<int>();

        foreach (var component in components)
        {
            var coverage = BalancedPhasePlanner.BuildCoverage(component);
            var covers = BalancedPhasePlanner.GenerateCoverSets(coverage, machine, phaseCount);

            counts.Add(covers.Count);

            foreach (var cover in covers)
            {
                Assert.Equal(phaseCount, cover.Length);
                Assert.Equal(phaseCount, cover.Distinct().Count());

                var mask = cover.Aggregate(BigInteger.Zero, (m, i) => m | coverage.Phases[i].OperationMask);

                Assert.Equal(coverage.FullMask, mask);
            }

            Assert.Equal(covers.Count, covers.Select(p => string.Join(",", p)).Distinct().Count());
        }

        Assert.Equal(new[] { a, b, c }.OrderBy(x => x).ToArray(), counts.OrderBy(x => x).ToArray());
    }

    [Theory]
    [InlineData(993, 30.3, 33.3, CuttingType.T, "8025,54645,81285",
    "3FC2FF87,C33FD2F8,5E2D39F2", 10545L, 121053825L, 1126L)]
    [InlineData(1193, 30.4, 11.1, CuttingType.T, "28015,54655,81295,111265",
    "00FF00F1,FFFFFFFF,FF00FFE0,1C01C000", 122655L, 33016275675L, 1590L)]
    [InlineData(2500, 30.4, 11.1, CuttingType.P, "35505,88785,142065,195345,232825,248625",
    "03FFFFFF,FFFFFFFF,FFFFFFFF,FFFFFFFF,000003FF,FFFF0000", 430680L, 382016301300L, 4104L)]
    [InlineData(2500, 30.4, 11.1, CuttingType.P, "28845,55485,82125,115425,168705,195345,221985",
    "00FF00C1,FFFFFFFF,FF00FFCB,F803FF11,D3FF00FF,EEFFFEFF,FF01FF00", 219780L, 51676738200L, 3446L)]
    public void BuildComponentPlan_MatchesPython(double length, double margin, double pitch, CuttingType type,
    string phaseText, string expectedMasks, long expectedPeak, long expectedH, long expectedB)
    {
        var machine = new MachineConfig { EnableSerration = true, ToolLayout = SerrationModuleLayout.StdSerSerStd };
        var detail = new DetailConfig(length, margin, margin, pitch, type);
        var catalog = new PhasePackagePlanner(machine).BuildCatalog(detail);

        var phases = phaseText.Split(',').Select(long.Parse).ToArray();

        var component = BalancedPhasePlanner.SplitCatalog(catalog)
            .Single(c => phases.All(p => c.Any(a => a.PhaseTicks == p)));

        var coverage = BalancedPhasePlanner.BuildCoverage(component);
        var indices = phases.Select(p => Array.FindIndex(coverage.Phases, a => a.PhaseTicks == p)).ToArray();

        var plan = BalancedPhasePlanner.BuildComponentPlan(coverage, machine, indices);

        Assert.NotNull(plan);
        Assert.Equal(expectedMasks, string.Join(",", plan.Masks.Select(m => m.ToString("X8"))));
        Assert.Equal(expectedPeak, plan.PeakMomentTicks);
        Assert.Equal(expectedH, plan.SumSquaredMomentTicks);
        Assert.Equal(expectedB, plan.SumSquaredForce);

        Assert.Equal(coverage.OperationIds.Length, plan.Assignments.Length);
        Assert.Equal(coverage.OperationIds.Length, plan.Assignments.Select(a => a.OperationId).Distinct().Count());
        Assert.Equal(coverage.OperationIds.Length, plan.Masks.Sum(m => BitOperations.PopCount(m)));

        Assert.All(plan.Assignments, a => Assert.Contains(a, component));
        Assert.All(plan.Masks, m => Assert.NotEqual(0u, m));
    }

    [Theory]
    [InlineData(6, 18, 416250L, 1183552795800L, 12144L)]
    [InlineData(7, 21, 81585L, 36008738550L, 10346L)]
    public void SelectBestPeriod_G92_MatchesPython(int componentCycles, int totalCycles, long expectedPeak, long expectedH, long expectedB)
    {
        var machine = new MachineConfig { EnableSerration = true, ToolLayout = SerrationModuleLayout.StdSerSerStd };
        var detail = new DetailConfig(2500, 30.4, 30.4, 11.1, CuttingType.P);

        var planner = new BalancedPhasePlanner(machine);
        var catalog = new PhasePackagePlanner(machine).BuildCatalog(detail);
        var components = BalancedPhasePlanner.SplitCatalog(catalog);

        var pools = new List<List<ComponentPlan>>();

        foreach (var component in components)
        {
            var coverage = BalancedPhasePlanner.BuildCoverage(component);
            var covers = BalancedPhasePlanner.GenerateCoverSets(coverage, machine, componentCycles);

            var plans = covers.Select(c => BalancedPhasePlanner.BuildComponentPlan(coverage, machine, c))
                .OfType<ComponentPlan>();

            pools.Add(planner.ShortlistComponentPlans(plans, 250600L));
        }

        var steps = planner.SelectBestPeriod(detail, pools, totalCycles);

        Assert.NotNull(steps);
        Assert.Equal(totalCycles, steps.Count);

        var moments = steps.Select(s => Enumerable.Range(0, machine.MaxPunches)
            .Where(i => (s.PunchesMask & (1u << i)) != 0)
            .Sum(i => PositionMath.ToTicks(machine.GetPhysicalPunchPosition(i)))).ToArray();

        Assert.Equal(expectedPeak, moments.Max(m => Math.Abs(m)));
        Assert.Equal(expectedH, moments.Sum(m => m * m));

        var forces = steps.Select(s => BitOperations.PopCount(s.PunchesMask)).ToArray();

        Assert.Equal(expectedB, forces.Sum(f => (long)f * f));

        var validator = new ProductionValidator(machine);

        Assert.Empty(validator.ValidatePeriod(detail, steps));
        Assert.Empty(validator.ValidateDisplacements(detail, steps));
        Assert.Empty(validator.ValidateKnife(detail, steps));

        Assert.Single(steps.Where(s => s.IsCutActive));
        Assert.True(steps[^1].IsCutActive);
    }

    [Theory]
    [InlineData(11.1, 18, 416250L, 416250L, 414030L, 81585L)]
    [InlineData(33.3, 16, 416250L, 72705L, 28305L, 12210L)]
    public void GenerateCandidates_Layout6_ImprovesPeakMoment(double pitch, int baselineCycles,
    long p0, long p1, long p2, long p3)
    {
        var machine = new MachineConfig { EnableSerration = true, ToolLayout = SerrationModuleLayout.StdSerSerStd };
        var detail = new DetailConfig(2500, 30.4, 30.4, pitch, CuttingType.P);

        var planner = new BalancedPhasePlanner(machine);
        var candidates = planner.GenerateCandidates(detail);

        Assert.Equal(4, candidates.Count);

        long[] expectedPeaks = [p0, p1, p2, p3];

        var validator = new ProductionValidator(machine);

        for (int i = 0; i < candidates.Count; i++)
        {
            var candidate = candidates[i];

            Assert.Equal(baselineCycles + i, candidate.Cycles);
            Assert.NotNull(candidate.Peak);
            Assert.NotNull(candidate.Guarded);

            foreach (var steps in new[] { candidate.Peak!, candidate.Guarded! })
            {
                Assert.Equal(candidate.Cycles, steps.Count);

                long peak = steps.Max(s => Math.Abs(Enumerable.Range(0, machine.MaxPunches)
                    .Where(p => (s.PunchesMask & (1u << p)) != 0)
                    .Sum(p => PositionMath.ToTicks(machine.GetPhysicalPunchPosition(p)))));

                Assert.True(peak <= expectedPeaks[i], $"K={candidate.Cycles}: Peak={peak}, Expected<={expectedPeaks[i]}");

                Assert.Empty(validator.ValidatePeriod(detail, steps));
                Assert.Empty(validator.ValidateDisplacements(detail, steps));
                Assert.Empty(validator.ValidateKnife(detail, steps));
                Assert.True(steps[^1].IsCutActive);
            }
        }
    }

    [Theory]
    [InlineData(11.1, 174825L, 3, true)]
    [InlineData(33.3, 174825L, 1, true)]
    [InlineData(33.3, 30000L, 2, true)]
    [InlineData(33.3, 10000L, 3, false)]
    public void SelectRecipe_ChoosesMinimumRequiredCycles(double pitch, long targetPeakTicks,
    int expectedExtra, bool expectedReached)
    {
        var machine = new MachineConfig { EnableSerration = true, ToolLayout = SerrationModuleLayout.StdSerSerStd };
        var detail = new DetailConfig(2500, 30.4, 30.4, pitch, CuttingType.P);

        var planner = new BalancedPhasePlanner(machine);
        var candidates = planner.GenerateCandidates(detail);
        var recipe = planner.SelectRecipe(candidates, targetPeakTicks);

        Assert.NotNull(recipe);
        Assert.Equal(expectedExtra, recipe.ExtraCycles);
        Assert.Equal(expectedReached, recipe.TargetReached);
        Assert.Equal(expectedReached, recipe.PeakMomentTicks <= targetPeakTicks);

        var validator = new ProductionValidator(machine);

        Assert.Empty(validator.ValidatePeriod(detail, recipe.Steps));
        Assert.Empty(validator.ValidateDisplacements(detail, recipe.Steps));
        Assert.Empty(validator.ValidateKnife(detail, recipe.Steps));
    }
}