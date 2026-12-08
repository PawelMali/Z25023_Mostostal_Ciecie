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
}