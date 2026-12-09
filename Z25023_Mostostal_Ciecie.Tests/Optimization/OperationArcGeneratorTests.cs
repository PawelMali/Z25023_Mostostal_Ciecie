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

    [Fact]
    public void Generate_RandomGeometry_PreservesPhysicalAssignments()
    {
        var random = new Random(25024);

        for (int test = 0; test < 10000; test++)
        {
            bool enableSerration = test % 2 == 0;
            var machine = new MachineConfig { EnableSerration = enableSerration };

            // Część okresów celowo jest wielokrotnością skoku narzędzi.
            long period = test % 5 == 0
                ? random.Next(10, 76) * 3330L
                : random.Next(30600, 250601);

            double length = (period - 600) / 100.0;
            double marginLeft = random.Next(1000, 10001) / 100.0;
            double marginRight = random.Next(1000, 10001) / 100.0;
            double pitch = random.Next(1, 10) * 1110 / 100.0;
            var type = random.Next(2) == 0 ? CuttingType.P : CuttingType.T;

            var detail = new DetailConfig(length, marginLeft, marginRight, pitch, type);
            var operations = new ProductionLogic(machine).BuildRequiredOperations(detail);
            var operation = operations[random.Next(operations.Count)];

            var (transform, arcs) = new OperationArcGenerator(machine).Generate(detail, new[] { operation });
            var arc = Assert.Single(arcs);

            bool isSerration = operation.Kind == OperationKind.Serration;
            int firstPunch = enableSerration && !isSerration ? 16 : 0;
            int punchCount = enableSerration ? 16 : 32;

            long operationX = (long)Math.Round(operation.PhysicalX * 100);

            // Niezależne obliczenie fizycznych przypisań.
            var expected = Enumerable.Range(firstPunch, punchCount).Select(punch =>
            {
                long punchX = (2L * punch - 31) * 1665 + (isSerration ? 555 : 0);
                long rawDelta = operationX + punchX;
                long phase = (rawDelta % period + period) % period;
                long cycleOffset = (rawDelta - phase) / period;

                return (PhaseTicks: phase, Assignment: new OperationAssignment(operation.Id, operation.Kind, punch, cycleOffset));
            }).ToArray();

            var actual = arc.GetAssignments(transform).ToArray();

            Assert.Equal(expected, actual);

            // Kontrola unikalnych faz reprezentowanych przez łuk.
            var expectedPhases = expected.Select(x => x.PhaseTicks).Distinct().OrderBy(x => x).ToArray();
            var actualPhases = arc.GetIndices(transform).Select(i => transform.ToPhase(arc.Residue, i)).OrderBy(x => x).ToArray();

            Assert.Equal(expectedPhases, actualPhases);
            Assert.Equal(expectedPhases.LongLength, arc.PointCount);
        }
    }
}