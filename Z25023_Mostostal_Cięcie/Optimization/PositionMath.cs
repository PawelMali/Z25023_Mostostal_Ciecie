using System;

namespace Z25023_Mostostal_Cięcie.Core.Optimization;

/// <summary>
/// Operacje matematyczne na współrzędnych wyrażonych w setnych częściach milimetra.
/// </summary>
public static class PositionMath
{
    public const long Scale = 100;

    public static long ToTicks(double millimeters)
    {
        if (!double.IsFinite(millimeters))
        {
            throw new ArgumentException("Nieprawidłowa współrzędna.");
        }

        double scaled = millimeters * Scale;
        double rounded = Math.Round(scaled, MidpointRounding.AwayFromZero);

        if (Math.Abs(scaled - rounded) > 0.000001)
        {
            throw new ArgumentException($"Współrzędna {millimeters} mm przekracza obsługiwaną dokładność 0,01 mm.");
        }

        return checked((long)rounded);
    }

    public static double ToMillimeters(long ticks)
    {
        return (double)ticks / Scale;
    }

    /// <summary>
    /// Zwraca dodatnią resztę z dzielenia, również dla wartości ujemnych.
    /// </summary>
    public static long PositiveModulo(long value, long period)
    {
        if (period <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(period));
        }

        long result = value % period;

        return result < 0
            ? result + period
            : result;
    }
}
