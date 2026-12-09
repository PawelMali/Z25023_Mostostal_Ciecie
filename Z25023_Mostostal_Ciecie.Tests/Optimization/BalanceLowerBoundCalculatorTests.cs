using Xunit;
using Z25023_Mostostal_Cięcie.Core;
using Z25023_Mostostal_Cięcie.Core.Optimization;

namespace Z25023_Mostostal_Ciecie.Tests.Optimization;

public class BalanceLowerBoundCalculatorTests
{
    [Theory]
    [InlineData(993, 30.3, 33.3, CuttingType.T, false, 29, 2, 421, 421)]
    [InlineData(1193, 30.4, 33.3, CuttingType.T, false, 35, 2, 613, 613)]
    [InlineData(1193, 30.4, 44.4, CuttingType.T, false, 26, 5, 136, 146)]
    [InlineData(300, 30.4, 11.1, CuttingType.P, true, 48, 6, 384, 384)]
    [InlineData(1492.5, 30.4, 33.3, CuttingType.T, true, 174, 9, 3366, 3786)]
    public void Calculate_ReturnsExpectedBounds(double length, double margin, double pitch, CuttingType type, bool enableSerration, int expectedOperations, int cycleCount, long expectedIdeal, long expectedGeometric)
    {
        var machine = new MachineConfig { EnableSerration = enableSerration };
        var detail = new DetailConfig(length, margin, margin, pitch, type);

        var operations = new ProductionLogic(machine).BuildRequiredOperations(detail);
        var candidates = new CycleCandidateGenerator(machine).Generate(detail, operations);

        var bounds = BalanceLowerBoundCalculator.Calculate(operations, candidates, cycleCount);

        Assert.Equal(expectedOperations, operations.Count);
        Assert.Equal(expectedIdeal, bounds.IdealLowerBound);
        Assert.Equal(expectedGeometric, bounds.GeometricLowerBound);
    }
}
