using System.Linq;
using Xunit;
using Z25023_Mostostal_Cięcie.Core;
using Z25023_Mostostal_Cięcie.Core.Optimization;

namespace Z25023_Mostostal_Ciecie.Tests.Optimization;

public class OperationArcGeneratorTests
{
    [Theory]
    [InlineData(993, false)]
    [InlineData(994, false)]
    [InlineData(993, true)]
    [InlineData(994, true)]
    public void Generate_PreservesAllCandidateAssignments(double length, bool enableSerration)
    {
        var machine = new MachineConfig { EnableSerration = enableSerration };
        var detail = new DetailConfig(length, 30.4, 30.4, 33.3, CuttingType.T);

        var operations = new ProductionLogic(machine).BuildRequiredOperations(detail);
        var candidates = new CycleCandidateGenerator(machine).Generate(detail, operations);

        var (transform, arcs) = new OperationArcGenerator(machine).Generate(detail, operations);

        Assert.Equal(operations.Count, arcs.Count);

        var expected = candidates.SelectMany(c => c.Assignments.Select(a => (PhaseTicks: c.PhaseTicks, Assignment: a)))
            .OrderBy(x => x.PhaseTicks).ThenBy(x => x.Assignment.OperationId).ThenBy(x => x.Assignment.PunchIndex).ToArray();

        var actual = arcs.SelectMany(a => a.GetAssignments(transform))
            .OrderBy(x => x.PhaseTicks).ThenBy(x => x.Assignment.OperationId).ThenBy(x => x.Assignment.PunchIndex).ToArray();

        Assert.Equal(expected, actual);

        // Sprawdzamy unikalne punkty każdego łuku.
        foreach (var arc in arcs)
        {
            var indices = arc.GetIndices(transform).ToArray();

            Assert.Equal(arc.PointCount, indices.LongLength);
            Assert.Equal(arc.PointCount, indices.Distinct().LongCount());
            Assert.All(indices, index => Assert.True(arc.ContainsIndex(index, transform)));

            var expectedPhases = arc.GetAssignments(transform).Select(a => a.PhaseTicks).Distinct().OrderBy(x => x).ToArray();
            var actualPhases = indices.Select(i => transform.ToPhase(arc.Residue, i)).OrderBy(x => x).ToArray();

            Assert.Equal(expectedPhases, actualPhases);

            if (arc.PointCount < transform.RingSize)
                Assert.False(arc.ContainsIndex(arc.StartIndex + arc.PointCount, transform));
        }
    }
}