using Xunit;
using Z25023_Mostostal_Cięcie.Core;
using Z25023_Mostostal_Cięcie.Core.Optimization;

namespace Z25023_Mostostal_Ciecie.Tests.Optimization;

public class ArcOptimizerTests
{
    [Theory]
    [InlineData(894.00, 440, false, 1, 1)]
    [InlineData(894.01, 440, false, 1, 0)]
    [InlineData(895.00, 420, false, 1, 0)]
    [InlineData(895.00, 440, false, 1, 0)]
    public void TryOptimize_RespectsDisplacementLimit(double length, double margin, bool enableSerration, int expectedArcMinimum, int expectedCycles)
    {
        var machine = new MachineConfig { EnableSerration = enableSerration, MaxDisplacement = 900 };
        var detail = new DetailConfig(length, margin, margin, 33.3, CuttingType.T);

        var operations = new ProductionLogic(machine).BuildRequiredOperations(detail);
        var candidates = new CycleCandidateGenerator(machine).Generate(detail, operations);

        var optimizer = new ArcOptimizer(machine);
        var result = optimizer.TryOptimize(detail, operations, candidates, out int? arcMinimumCycles);

        Assert.Equal(expectedArcMinimum, arcMinimumCycles);

        if (expectedCycles == 0)
        {
            Assert.Null(result);
            return;
        }

        Assert.NotNull(result);
        Assert.True(result.HasSolution);
        Assert.True(result.CycleCountOptimal);
        Assert.Equal(expectedCycles, result.CycleCount);
        Assert.Equal(expectedCycles, result.TheoreticalMinimumCycles);
        Assert.Equal(operations.Count, result.AssignedOperationCount);
    }
}