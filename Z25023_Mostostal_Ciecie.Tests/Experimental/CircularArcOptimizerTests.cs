using System.Numerics;
using Xunit;
using Z25023_Mostostal_Cięcie.Core;
using Z25023_Mostostal_Cięcie.Experimental;

namespace Z25023_Mostostal_Ciecie.Tests.Experimental;

public class CircularArcOptimizerTests
{
    [Theory]
    [InlineData(0, new long[] { })]
    [InlineData(1, new long[] { 4 })]
    [InlineData(2, new long[] { 3, 7, 11 })]
    [InlineData(3, new long[] { 4, 9, 12 })]
    [InlineData(4, new long[] { 5 })]
    public void SolveLinear_ReturnsMinimumPoints(int scenario, long[] expected)
    {
        (long Start, long End)[] intervals = scenario switch
        {
            0 => [],
            1 => [(1, 4), (2, 6), (3, 7)],
            2 => [(1, 3), (5, 7), (9, 11)],
            3 => [(8, 11), (1, 4), (10, 12), (3, 7), (6, 9), (2, 6)],
            4 => [(1, 5), (5, 5), (5, 10)],
            _ => throw new System.ArgumentOutOfRangeException(nameof(scenario))
        };

        var optimizer = new CircularArcOptimizer();
        var result = optimizer.SolveLinear(intervals);

        Assert.Equal(expected, result);

        foreach (var interval in intervals)
        {
            Assert.Contains(result, point => point >= interval.Start && point <= interval.End);
        }
    }

    [Theory]
    [InlineData(0, 12, 0)]
    [InlineData(1, 12, 1)]
    [InlineData(2, 12, 3)]
    [InlineData(3, 12, 2)]
    [InlineData(4, 12, 1)]
    [InlineData(5, 1, 1)]
    public void SolveCircular_ReturnsMinimumPoints(int scenario, long ringSize, int expectedCount)
    {
        var transform = new ModularPhaseTransform(ringSize, 1);

        (long Start, int Count)[] ranges = scenario switch
        {
            0 => [],
            1 => [(10, 4), (0, 3), (11, 3)],
            2 => [(0, 3), (4, 3), (8, 3)],
            3 => [(10, 4), (0, 4), (3, 4), (6, 4), (9, 5)],
            4 => [(0, 12), (5, 2)],
            5 => [(0, 1), (0, 1)],
            _ => throw new System.ArgumentOutOfRangeException(nameof(scenario))
        };

        var arcs = new OperationArc[ranges.Length];

        for (int i = 0; i < ranges.Length; i++)
        {
            var range = ranges[i];
            var operation = new RequiredOperation(i, OperationKind.Standard, 0);

            arcs[i] = new OperationArc(operation, 0, range.Start, range.Count, 0, range.Count, range.Start);
        }

        var optimizer = new CircularArcOptimizer();
        var result = optimizer.SolveCircular(transform, arcs);

        Assert.Equal(expectedCount, result.Count);

        foreach (var arc in arcs)
        {
            Assert.Contains(result, point => arc.ContainsIndex(point, transform));
        }

        Assert.All(result, point => Assert.InRange(point, 0L, ringSize - 1));
    }

    [Fact]
    public void SolveGroups_ReturnsIndependentMinimumCover()
    {
        var transform = new ModularPhaseTransform(120, 10);

        (long Residue, long Start, int Count)[] ranges =
        [
            (0, 0, 3),
        (0, 2, 3),
        (0, 6, 3),

        (5, 10, 4),
        (5, 0, 3)
        ];

        var arcs = ranges.Select((r, i) =>
        {
            var operation = new RequiredOperation(i, OperationKind.Standard, 0);
            long rawDelta = transform.ToPhase(r.Residue, r.Start);

            return new OperationArc(operation, r.Residue, r.Start, r.Count, 0, r.Count, rawDelta);
        }).ToArray();

        var optimizer = new CircularArcOptimizer();
        var groups = optimizer.SolveGroups(transform, arcs);

        Assert.Equal(2, groups.Count);

        Assert.Equal(0L, groups[0].Residue);
        Assert.Equal(2, groups[0].MinimumCycles);

        Assert.Equal(5L, groups[1].Residue);
        Assert.Equal(1, groups[1].MinimumCycles);

        var phases = optimizer.BuildPhysicalPhases(transform, groups);

        Assert.Equal(3, phases.Count);
        Assert.Equal(3, phases.Distinct().Count());
        Assert.Equal(phases.OrderBy(p => p).ToArray(), phases.ToArray());

        foreach (var arc in arcs)
        {
            Assert.Contains(phases, phase => transform.GetResidue(phase) == arc.Residue && arc.ContainsIndex(transform.ToIndex(phase), transform));
        }
    }

    [Theory]
    [InlineData(0, 1, 7, 7)]
    [InlineData(1, 1, 7, 7)]
    [InlineData(2, 2, 27, 27)]
    [InlineData(3, 2, 27, 28)]
    [InlineData(4, -1, 4, 4)]
    [InlineData(5, -1, 3, 26)]
    public void SolveWithCut_ReturnsMinimumCover(int scenario, int expectedCount, long shearMin, long shearMax)
    {
        var transform = new ModularPhaseTransform(24, 2);
        const long halfBlade = 3;

        (long Residue, long Start, int Count)[] ranges = scenario switch
        {
            0 => [(0, 0, 3), (0, 2, 3)],
            1 => [(0, 0, 3)],
            2 => [(0, 0, 3), (0, 2, 3)],
            3 => [(0, 0, 3), (0, 2, 3), (1, 10, 3)],
            4 => [(0, 0, 3), (0, 2, 3)],
            5 => [],
            _ => throw new System.ArgumentOutOfRangeException(nameof(scenario))
        };

        var arcs = ranges.Select((r, i) =>
        {
            var operation = new RequiredOperation(i, OperationKind.Standard, 0);
            long rawDelta = transform.ToPhase(r.Residue, r.Start);

            return new OperationArc(operation, r.Residue, r.Start, r.Count, 0, r.Count, rawDelta);
        }).ToArray();

        var optimizer = new CircularArcOptimizer();
        var result = optimizer.SolveWithCut(transform, arcs, shearMin, shearMax, halfBlade);

        if (expectedCount == -1)
        {
            Assert.Null(result);
            return;
        }

        Assert.NotNull(result);
        Assert.Equal(expectedCount, result.MinimumCycles);

        var phases = optimizer.BuildPhysicalPhases(transform, result.Groups);

        Assert.Contains(result.CutPhaseTicks, phases);
        Assert.InRange(result.KnifePositionTicks, shearMin, shearMax);

        Assert.Equal(0L, PositionMath.PositiveModulo(result.CutPhaseTicks + halfBlade - result.KnifePositionTicks, transform.PeriodTicks));

        foreach (var arc in arcs)
        {
            Assert.Contains(phases, phase => transform.GetResidue(phase) == arc.Residue && arc.ContainsIndex(transform.ToIndex(phase), transform));
        }

        if (scenario == 3)
            Assert.Equal(1L, transform.GetResidue(result.CutPhaseTicks));
    }

    [Fact]
    public void SolveWithCut_MatchesExhaustiveSearch()
    {
        var random = new Random(12345);
        var optimizer = new CircularArcOptimizer();

        foreach (int ringSize in new[] { 1, 4, 5 })
        {
            int period = ringSize * 2;
            var transform = new ModularPhaseTransform(period, 2);

            for (int test = 0; test < 100; test++)
            {
                int operationCount = random.Next(1, 9);
                var arcs = new OperationArc[operationCount];
                var operationMasks = new int[operationCount];

                for (int i = 0; i < operationCount; i++)
                {
                    int residue = random.Next(2);
                    int start = random.Next(ringSize);
                    int count = random.Next(1, ringSize + 1);
                    int rawDelta = residue + start * 2;

                    var operation = new RequiredOperation(i, OperationKind.Standard, 0);
                    arcs[i] = new OperationArc(operation, residue, start, count, 0, count, rawDelta);

                    // Niezależne wyznaczenie fizycznych faz operacji.
                    for (int j = 0; j < count; j++)
                    {
                        int phase = (rawDelta + j * 2) % period;
                        operationMasks[i] |= 1 << phase;
                    }
                }

                const int halfBlade = 3;
                int shearMin = random.Next(period * 3);
                int shearMax = shearMin + random.Next(period + 1);

                int? expected = FindMinimumByEnumeration(period, operationMasks, shearMin, shearMax, halfBlade);

                var result = optimizer.SolveWithCut(transform, arcs, shearMin, shearMax, halfBlade);

                Assert.Equal(expected, result?.MinimumCycles);

                if (result == null)
                    continue;

                var phases = optimizer.BuildPhysicalPhases(transform, result.Groups);

                int selectedMask = 0;

                foreach (long phase in phases)
                    selectedMask |= 1 << (int)phase;

                Assert.Equal(result.MinimumCycles, BitOperations.PopCount((uint)selectedMask));
                Assert.All(operationMasks, mask => Assert.True((mask & selectedMask) != 0));
                Assert.Contains(result.CutPhaseTicks, phases);
                Assert.InRange(result.KnifePositionTicks, (long)shearMin, (long)shearMax);
                Assert.Equal(0L, (result.CutPhaseTicks + halfBlade - result.KnifePositionTicks) % period);
            }
        }
    }

    private static int? FindMinimumByEnumeration(int period, int[] operationMasks, int shearMin, int shearMax, int halfBlade)
    {
        int candidateMask = 0;

        foreach (int mask in operationMasks)
            candidateMask |= mask;

        // Wszystkie fazy umożliwiające cięcie.
        int cutMask = 0;

        for (int phase = 0; phase < period; phase++)
        {
            for (int knife = shearMin; knife <= shearMax; knife++)
            {
                if ((phase + halfBlade - knife) % period == 0)
                {
                    cutMask |= 1 << phase;
                    break;
                }
            }
        }

        int? best = null;

        // Sprawdzamy wszystkie podzbiory fizycznych faz.
        for (int mask = 1; mask < (1 << period); mask++)
        {
            if ((mask & ~candidateMask) != 0)
                continue;

            if ((mask & cutMask) == 0)
                continue;

            int count = BitOperations.PopCount((uint)mask);

            if (best.HasValue && count >= best.Value)
                continue;

            if (operationMasks.All(operationMask => (operationMask & mask) != 0))
                best = count;
        }

        return best;
    }
}