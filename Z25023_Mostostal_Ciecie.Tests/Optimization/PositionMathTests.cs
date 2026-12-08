using Xunit;
using Z25023_Mostostal_Cięcie.Core.Optimization;

namespace Z25023_Mostostal_Ciecie.Tests.Optimization;

public class PositionMathTests
{
    [Fact]
    public void ToTicks_SerrationOffset_ReturnsCorrectTicks()
    {
        long result = PositionMath.ToTicks(5.55);

        Assert.Equal(555L, result);
    }

    [Fact]
    public void PositiveModulo_NegativeValue_ReturnsPositiveRemainder()
    {
        long result = PositionMath.PositiveModulo(-550, 1110);

        Assert.Equal(560L, result);
    }
}