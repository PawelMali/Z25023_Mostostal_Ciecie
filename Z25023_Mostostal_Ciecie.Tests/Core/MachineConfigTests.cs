using System.Text.Json;
using Xunit;
using Z25023_Mostostal_Cięcie.Core;

namespace Z25023_Mostostal_Ciecie.Tests.Core;

public class MachineConfigTests
{
    [Fact]
    public void Deserialize_LegacyJson_UsesDefaultMaxDisplacement()
    {
        const string json = """
            {
                "ShearMin": 1906.25,
                "ShearMax": 2790.75
            }
            """;

        var config = JsonSerializer.Deserialize<MachineConfig>(json);

        Assert.NotNull(config);
        Assert.Equal(900.0, config.MaxDisplacement);
        Assert.Equal(1906.25, config.ShearMin);
        Assert.Equal(2790.75, config.ShearMax);
    }

    [Fact]
    public void Deserialize_CustomMaxDisplacement_UsesConfiguredValue()
    {
        const string json = """
        {
            "MaxDisplacement": 750.25
        }
        """;

        var config = JsonSerializer.Deserialize<MachineConfig>(json);

        Assert.NotNull(config);
        Assert.Equal(750.25, config.MaxDisplacement);
    }

    [Theory]
    [InlineData(SerrationModuleLayout.SerSerStdStd, 0x0000FFFFu)]
    [InlineData(SerrationModuleLayout.StdStdSerSer, 0xFFFF0000u)]
    [InlineData(SerrationModuleLayout.SerStdSerStd, 0x00FF00FFu)]
    [InlineData(SerrationModuleLayout.StdSerStdSer, 0xFF00FF00u)]
    [InlineData(SerrationModuleLayout.SerStdStdSer, 0xFF0000FFu)]
    [InlineData(SerrationModuleLayout.StdSerSerStd, 0x00FFFF00u)]
    public void ToolLayout_UsesCorrectPunchMask(SerrationModuleLayout layout, uint expectedMask)
    {
        var machine = new MachineConfig { EnableSerration = true, ToolLayout = layout };

        Assert.Equal(expectedMask, machine.GetSerrationZoneMask());
        Assert.Equal(16, machine.GetPunchIndices(true).Count());
        Assert.Equal(16, machine.GetPunchIndices(false).Count());

        var standardMachine = machine with { EnableSerration = false };

        Assert.Equal(0u, standardMachine.GetSerrationZoneMask());
        Assert.Empty(standardMachine.GetPunchIndices(true));
        Assert.Equal(32, standardMachine.GetPunchIndices(false).Count());
    }
}