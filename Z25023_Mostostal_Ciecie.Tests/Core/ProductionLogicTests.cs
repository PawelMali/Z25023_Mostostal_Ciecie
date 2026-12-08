using Xunit;
using Z25023_Mostostal_Cięcie.Core;

namespace Z25023_Mostostal_Ciecie.Tests.Core;

public class ProductionLogicTests
{
    [Fact]
    public void CalculateHolePositions_G01_ReturnsFourHoles()
    {
        var logic = new ProductionLogic(new MachineConfig());
        var detail = new DetailConfig(360.50, 30.40, 30.40, 99.90, CuttingType.T);

        var positions = logic.CalculateHolePositions(detail);

        Assert.Equal<double>(new[] { 30.40, 130.30, 230.20, 330.10 }, positions);
    }

    [Theory]
    [InlineData(CuttingType.P, 319.68, 9.99, 5.55, 27, 15.54, 304.14)]
    [InlineData(CuttingType.P, 319.70, 10.00, 5.55, 29, 4.45, 315.25)]
    [InlineData(CuttingType.T, 340.68, 20.49, 5.55, 27, 26.04, 314.64)]
    [InlineData(CuttingType.T, 340.70, 20.50, 5.55, 29, 14.95, 325.75)]
    [InlineData(CuttingType.P, 319.70, 10.00, 5.50, 29, 4.50, 315.30)]
    [InlineData(CuttingType.P, 319.70, 10.00, 6.50, 29, 3.50, 314.30)]
    [InlineData(CuttingType.P, 319.70, 10.00, 6.51, 28, 14.59, 314.29)]
    public void CalculateSerrationPositions_BoundaryCases(CuttingType type, double length, double margin, double offset, int expectedCount, double expectedFirst, double expectedLast)
    {
        var machine = new MachineConfig { EnableSerration = true, SerrationToolOffsetX = offset };
        var logic = new ProductionLogic(machine);
        var detail = new DetailConfig(length, margin, margin, 99.9, type);

        var standardPositions = logic.CalculateHolePositions(detail);
        var serrationPositions = logic.CalculateSerrationPositions(detail, standardPositions);

        Assert.Equal(expectedCount, serrationPositions.Count);
        Assert.Equal(expectedFirst, serrationPositions[0]);
        Assert.Equal(expectedLast, serrationPositions[^1]);
    }
}