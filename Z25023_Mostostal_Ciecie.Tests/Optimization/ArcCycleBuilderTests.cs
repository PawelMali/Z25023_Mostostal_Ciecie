using System.Linq;
using Xunit;
using Z25023_Mostostal_Cięcie.Core;
using Z25023_Mostostal_Cięcie.Core.Optimization;

namespace Z25023_Mostostal_Ciecie.Tests.Optimization;

public class ArcCycleBuilderTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TryBuildCycles_ReconstructsArcCover(bool enableSerration)
    {
        var machine = new MachineConfig { EnableSerration = enableSerration };
        var detail = new DetailConfig(993, 30.4, 30.4, 33.3, CuttingType.T);

        var operations = new ProductionLogic(machine).BuildRequiredOperations(detail);
        var candidates = new CycleCandidateGenerator(machine).Generate(detail, operations);
        var (transform, arcs) = new OperationArcGenerator(machine).Generate(detail, operations);

        var optimizer = new CircularArcOptimizer();

        long shearMin = PositionMath.ToTicks(machine.ShearMin);
        long shearMax = PositionMath.ToTicks(machine.ShearMax);
        long halfBlade = PositionMath.ToTicks(machine.BladeWidth / 2.0);

        var cover = optimizer.SolveWithCut(transform, arcs, shearMin, shearMax, halfBlade);

        Assert.NotNull(cover);

        var cycles = ArcCycleBuilder.TryBuildCycles(transform, cover, operations, candidates);

        Assert.NotNull(cycles);
        Assert.Equal(cover.MinimumCycles, cycles.Count);

        // Zachowanie wszystkich wybranych faz.
        Assert.Equal(optimizer.BuildPhysicalPhases(transform, cover.Groups).ToArray(), cycles.Select(c => c.PhaseTicks).ToArray());

        // Każda operacja została wykonana dokładnie raz.
        var expectedIds = operations.Select(o => o.Id).OrderBy(id => id).ToArray();
        var actualIds = cycles.SelectMany(c => c.Assignments).Select(a => a.OperationId).OrderBy(id => id).ToArray();

        Assert.Equal(expectedIds, actualIds);

        // Dokładnie jedna aktywacja gilotyny.
        var cutCycle = Assert.Single(cycles.Where(c => c.IsCutActive));

        Assert.Equal(cover.CutPhaseTicks, cutCycle.PhaseTicks);

        // Niepuste takty i brak konfliktów stempli.
        foreach (var cycle in cycles)
        {
            Assert.NotEmpty(cycle.Assignments);
            Assert.Equal(cycle.Assignments.Count, cycle.Assignments.Select(a => a.PunchIndex).Distinct().Count());

            var candidate = candidates.Single(c => c.PhaseTicks == cycle.PhaseTicks);

            Assert.All(cycle.Assignments, assignment => Assert.Contains(assignment, candidate.Assignments));
        }
    }
}