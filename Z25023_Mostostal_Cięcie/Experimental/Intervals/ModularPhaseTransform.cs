using System;
using Z25023_Mostostal_Cięcie.Core;

namespace Z25023_Mostostal_Cięcie.Experimental;

/// <summary>
/// Transformuje fizyczne fazy produkcyjne na indeksy w porządku narzędzi.
/// </summary>
public class ModularPhaseTransform
{
    public long PeriodTicks { get; }
    public long PitchTicks { get; }
    public long Gcd { get; }
    public long RingSize { get; }
    public long ModularInverse { get; }

    public ModularPhaseTransform(long periodTicks, long pitchTicks)
    {
        if (periodTicks <= 0)
            throw new ArgumentOutOfRangeException(nameof(periodTicks));

        if (pitchTicks <= 0)
            throw new ArgumentOutOfRangeException(nameof(pitchTicks));

        PeriodTicks = periodTicks;
        PitchTicks = pitchTicks;
        Gcd = GreatestCommonDivisor(periodTicks, pitchTicks);
        RingSize = periodTicks / Gcd;

        ModularInverse = RingSize == 1 ? 0 : CalculateModularInverse(pitchTicks / Gcd, RingSize);
    }

    /// <summary>
    /// Wyznacza klasę reszty fazy fizycznej.
    /// </summary>
    public long GetResidue(long phaseTicks)
    {
        return PositionMath.PositiveModulo(phaseTicks, Gcd);
    }

    /// <summary>
    /// Przelicza fazę fizyczną na indeks łuku.
    /// </summary>
    public long ToIndex(long phaseTicks)
    {
        long phase = PositionMath.PositiveModulo(phaseTicks, PeriodTicks);
        long residue = GetResidue(phase);
        long normalized = (phase - residue) / Gcd;

        return PositionMath.PositiveModulo(checked(normalized * ModularInverse), RingSize);
    }

    /// <summary>
    /// Odtwarza fazę fizyczną z klasy reszty i indeksu łuku.
    /// </summary>
    public long ToPhase(long residue, long index)
    {
        if (residue < 0 || residue >= Gcd)
            throw new ArgumentOutOfRangeException(nameof(residue));

        long normalized = PositionMath.PositiveModulo(index, RingSize);

        return PositionMath.PositiveModulo(checked(residue + normalized * PitchTicks), PeriodTicks);
    }

    private static long GreatestCommonDivisor(long a, long b)
    {
        while (b != 0)
        {
            (a, b) = (b, a % b);
        }

        return a;
    }

    private static long CalculateModularInverse(long value, long modulus)
    {
        long r = modulus;
        long newR = value % modulus;

        long t = 0;
        long newT = 1;

        while (newR != 0)
        {
            long quotient = r / newR;

            (t, newT) = (newT, checked(t - quotient * newT));
            (r, newR) = (newR, r - quotient * newR);
        }

        if (r != 1)
            throw new InvalidOperationException("Odwrotność modularna nie istnieje.");

        return PositionMath.PositiveModulo(t, modulus);
    }
}