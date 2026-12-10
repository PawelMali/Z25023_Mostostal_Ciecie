using Xunit;
using Z25023_Mostostal_Cięcie.Core;
using Z25023_Mostostal_Cięcie.Experimental;

namespace Z25023_Mostostal_Ciecie.Tests.Optimization;

public class ModularPhaseTransformTests
{
    [Theory]
    [InlineData(99900L, 3330L, 3330L, 30L, 1L)]
    [InlineData(100000L, 3330L, 10L, 10000L, 6997L)]
    [InlineData(3330L, 3330L, 3330L, 1L, 0L)]
    public void Transform_PreservesPhysicalPhases(long period, long pitch, long expectedGcd, long expectedRingSize, long expectedInverse)
    {
        var transform = new ModularPhaseTransform(period, pitch);

        Assert.Equal(expectedGcd, transform.Gcd);
        Assert.Equal(expectedRingSize, transform.RingSize);
        Assert.Equal(expectedInverse, transform.ModularInverse);

        // Sprawdzamy wszystkie indeksy okręgu i kilka klas reszt.
        foreach (long residue in new[] { 0L, expectedGcd / 2, expectedGcd - 1 })
        {
            for (long index = 0; index < transform.RingSize; index++)
            {
                long phase = transform.ToPhase(residue, index);

                Assert.InRange(phase, 0L, period - 1);
                Assert.Equal(residue, transform.GetResidue(phase));
                Assert.Equal(index, transform.ToIndex(phase));

                // Kolejny stempel zwiększa indeks o jeden.
                long nextPhase = PositionMath.PositiveModulo(phase + pitch, period);
                long nextIndex = (index + 1) % transform.RingSize;

                Assert.Equal(nextIndex, transform.ToIndex(nextPhase));
            }
        }

        // Przejście przez granicę okręgu, również w kierunku ujemnym.
        Assert.Equal(transform.ToPhase(0, 0), transform.ToPhase(0, transform.RingSize));
        Assert.Equal(transform.ToPhase(0, transform.RingSize - 1), transform.ToPhase(0, -1));
    }
}