using Xunit;
using Z25023_Mostostal_Cięcie.Core;

namespace Z25023_Mostostal_Ciecie.Tests.Core;

public class ToolLoadAnalyzerTests
{
    [Theory]
    [InlineData(0xFFFFFFFFu, 32, 0, 0, 0)]
    [InlineData(0x0000FFFFu, 16, -4262.4, -266.4, 64)]
    [InlineData(0xFFFF0000u, 16, 4262.4, 266.4, 64)]
    [InlineData(0x00FFFF00u, 16, 0, 0, 64)]
    [InlineData(0xFF0000FFu, 16, 0, 0, 64)]
    [InlineData(0x80000000u, 1, 516.15, 516.15, 0.75)]
    public void AnalyzeCycle_StandardMask_ReturnsExpectedLoad(uint mask, int force, double moment, double center, double imbalance)
    {
        var analyzer = new ToolLoadAnalyzer(new MachineConfig());

        var result = analyzer.AnalyzeCycle(mask);

        Assert.Equal(force, result.TotalForce);
        Assert.Equal(force, result.StandardPunches);
        Assert.Equal(0, result.SerrationPunches);
        Assert.Equal(moment, result.Moment, 6);
        Assert.Equal(center, result.CenterOfForce!.Value, 6);
        Assert.Equal(imbalance, result.ModuleImbalance, 6);
    }

    [Fact]
    public void AnalyzeCycle_SerrationOffset_AffectsMoment()
    {
        var analyzer = new ToolLoadAnalyzer(new MachineConfig { EnableSerration = true });

        var result = analyzer.AnalyzeCycle(uint.MaxValue);

        Assert.Equal(16, result.StandardPunches);
        Assert.Equal(16, result.SerrationPunches);
        Assert.Equal(32, result.TotalForce);
        Assert.Equal(88.8, result.Moment, 6);
        Assert.Equal(2.775, result.CenterOfForce!.Value, 6);
        Assert.Equal(new[] { 8, 8, 8, 8 }, result.ModuleLoads);
        Assert.Equal(0.0, result.ModuleImbalance);
    }

    [Fact]
    public void AnalyzePeriod_ReturnsExpectedStatistics()
    {
        var analyzer = new ToolLoadAnalyzer(new MachineConfig());

        var steps = new[]
        {
            new SimulationStep(1, 0, 0, 0, 0x0000FFFFu, false, 0, ""),
            new SimulationStep(2, 0, 0, 0, 0xFFFF0000u, false, 0, ""),
            new SimulationStep(3, 0, 0, 0, 0xFFFFFFFFu, true, 0, "")
        };

        var result = analyzer.AnalyzePeriod(steps);

        Assert.Equal(3, result.CycleCount);
        Assert.Equal(64, result.TotalPunches);
        Assert.Equal(16, result.MinForce);
        Assert.Equal(32, result.MaxForce);
        Assert.Equal(64.0 / 3, result.MeanForce, 6);
        Assert.Equal(Math.Sqrt(512.0 / 9), result.ForceStdDev, 6);
        Assert.Equal(Math.Sqrt(2) / 4, result.ForceCV, 6);
        Assert.Equal(4262.4, result.MaxAbsMoment, 6);
        Assert.Equal(4262.4 * Math.Sqrt(2.0 / 3), result.RmsMoment, 6);
        Assert.Equal(177.6, result.MeanAbsEccentricity, 6);
        Assert.Equal(266.4, result.MaxAbsEccentricity, 6);
        Assert.Equal(new[] { 16, 16, 16, 16 }, result.ModuleLoads);
        Assert.Equal(128.0 / 3, result.MeanModuleImbalance, 6);
        Assert.Equal(64.0, result.MaxModuleImbalance, 6);
        Assert.Equal(1.0 / 6, result.MeanRelativeModuleImbalance, 6);
        Assert.Equal(0, result.SinglePunchCycles);
    }
}