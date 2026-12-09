using Xunit;
using Z25023_Mostostal_Cięcie.Core;
using Z25023_Mostostal_Cięcie.Core.Optimization;
using Z25023_Mostostal_Cięcie.Optimization.Reference;

namespace Z25023_Mostostal_Ciecie.Tests.Optimization;

public class HybridOptimizerTests
{
    [Theory]
    [InlineData(894.00, 440, 1, true)]
    [InlineData(894.01, 440, 0, false)]
    [InlineData(895.00, 420, 2, false)]
    [InlineData(895.00, 440, 0, false)]
    public void Optimize_ReturnsCorrectResult(double length, double margin, int expectedCycles, bool expectedArcSolutionUsed)
    {
        var machine = new MachineConfig { EnableSerration = false, MaxDisplacement = 900 };
        var detail = new DetailConfig(length, margin, margin, 33.3, CuttingType.T);

        var operations = new ProductionLogic(machine).BuildRequiredOperations(detail);
        var candidates = new CycleCandidateGenerator(machine).Generate(detail, operations);

        var optimizer = new HybridOptimizer(machine);
        var result = optimizer.Optimize(detail, operations, candidates, out int? arcMinimumCycles, out bool arcSolutionUsed);

        Assert.Equal(1, arcMinimumCycles);
        Assert.Equal(expectedArcSolutionUsed, arcSolutionUsed);

        if (expectedCycles == 0)
        {
            Assert.Equal(OptimizationStatus.Infeasible, result.Status);
            Assert.False(result.HasSolution);
            Assert.False(result.CycleCountOptimal);
            return;
        }

        Assert.True(result.HasSolution);
        Assert.True(result.CycleCountOptimal);
        Assert.Equal(expectedCycles, result.CycleCount);
        Assert.Equal(operations.Count, result.AssignedOperationCount);
    }

    [Fact]
    public void Optimize_UsesStrongerArcLowerBound()
    {
        var machine = new MachineConfig { EnableSerration = false, MaxDisplacement = 900 };
        var detail = new DetailConfig(1193, 30.4, 30.4, 44.4, CuttingType.T);

        var operations = new ProductionLogic(machine).BuildRequiredOperations(detail);
        var candidates = new CycleCandidateGenerator(machine).Generate(detail, operations);

        var optimizer = new HybridOptimizer(machine);
        var result = optimizer.Optimize(detail, operations, candidates, out int? arcMinimumCycles, out bool arcSolutionUsed);

        Assert.Equal(5, arcMinimumCycles);
        Assert.False(arcSolutionUsed);

        Assert.True(result.HasSolution);
        Assert.True(result.CycleCountOptimal);
        Assert.Equal(5, result.CycleCount);
        Assert.Equal(5, result.TheoreticalMinimumCycles);

        // Sprawdzenie wykorzystania granicy również w pełnym modelu.
        var referenceOptimizer = new CpSatReferenceOptimizer(machine);
        var referenceResult = referenceOptimizer.Optimize(detail, operations, candidates, balance: false, arcMinimumCycles: arcMinimumCycles);

        Assert.True(referenceResult.HasSolution);
        Assert.True(referenceResult.CycleCountOptimal);
        Assert.Equal(5, referenceResult.CycleCount);
        Assert.Equal(5, referenceResult.TheoreticalMinimumCycles);
    }
}