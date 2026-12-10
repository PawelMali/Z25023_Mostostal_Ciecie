using System;
using System.Collections.Generic;
using System.Linq;
using Z25023_Mostostal_Cięcie.Core;

namespace Z25023_Mostostal_Cięcie.Experimental;

public static class BalanceLowerBoundCalculator
{
    private sealed class Component
    {
        public int OperationCount { get; init; }
        public int StandardCount { get; init; }
        public int SerrationCount { get; init; }

        public int MaxCapacity { get; set; }
        public int MaxStandardCapacity { get; set; }
        public int MaxSerrationCapacity { get; set; }

        public int MinimumCycles => Math.Max(
            CeilingDivide(OperationCount, MaxCapacity),
            Math.Max(CeilingDivide(StandardCount, MaxStandardCapacity), CeilingDivide(SerrationCount, MaxSerrationCapacity)));
    }

    /// <summary>
    /// Idealna dolna granica kosztu balansu bez ograniczeń geometrycznych.
    /// </summary>
    public static long CalculateIdeal(int operationCount, int cycleCount)
    {
        if (cycleCount <= 0 || cycleCount > operationCount)
            throw new ArgumentOutOfRangeException(nameof(cycleCount));

        long q = operationCount / cycleCount;
        long r = operationCount % cycleCount;

        return (cycleCount - r) * q * q + r * (q + 1) * (q + 1);
    }

    /// <summary>
    /// Oblicza idealną i geometryczną dolną granicę kosztu balansu.
    /// </summary>
    public static (long IdealLowerBound, long GeometricLowerBound) Calculate(
        IReadOnlyList<RequiredOperation> operations, IReadOnlyList<CycleCandidate> candidates, int cycleCount)
    {
        long ideal = CalculateIdeal(operations.Count, cycleCount);

        var components = BuildComponents(operations, candidates);
        long geometric = CalculateComponentBound(components, cycleCount);

        return (ideal, geometric);
    }

    private static List<Component> BuildComponents(
        IReadOnlyList<RequiredOperation> operations, IReadOnlyList<CycleCandidate> candidates)
    {
        var indexById = operations.Select((operation, index) => (operation.Id, Index: index))
            .ToDictionary(x => x.Id, x => x.Index);

        int[] parent = Enumerable.Range(0, operations.Count).ToArray();

        int Find(int index)
        {
            while (parent[index] != index)
            {
                parent[index] = parent[parent[index]];
                index = parent[index];
            }

            return index;
        }

        void Union(int first, int second)
        {
            parent[Find(second)] = Find(first);
        }

        // Operacje dostępne w tej samej fazie należą do jednego komponentu.
        foreach (var candidate in candidates)
        {
            if (candidate.Assignments.Count == 0)
                continue;

            int first = indexById[candidate.Assignments[0].OperationId];

            foreach (var assignment in candidate.Assignments)
                Union(first, indexById[assignment.OperationId]);
        }

        // Liczba operacji w poszczególnych komponentach.
        var components = operations.GroupBy(o => Find(indexById[o.Id]))
            .ToDictionary(g => g.Key, g => new Component
            {
                OperationCount = g.Count(),
                StandardCount = g.Count(o => o.Kind == OperationKind.Standard),
                SerrationCount = g.Count(o => o.Kind == OperationKind.Serration)
            });

        // Maksymalne pojemności pojedynczego taktu w każdym komponencie.
        foreach (var candidate in candidates)
        {
            if (candidate.Assignments.Count == 0)
                continue;

            int root = Find(indexById[candidate.Assignments[0].OperationId]);
            var component = components[root];

            var assignments = candidate.Assignments.DistinctBy(a => a.OperationId).ToArray();

            int standardCount = assignments.Count(a => a.Kind == OperationKind.Standard);
            int serrationCount = assignments.Count(a => a.Kind == OperationKind.Serration);

            component.MaxCapacity = Math.Max(component.MaxCapacity, assignments.Length);
            component.MaxStandardCapacity = Math.Max(component.MaxStandardCapacity, standardCount);
            component.MaxSerrationCapacity = Math.Max(component.MaxSerrationCapacity, serrationCount);
        }

        return components.Values.ToList();
    }

    private static long CalculateComponentBound(IReadOnlyList<Component> components, int cycleCount)
    {
        var dp = new long[cycleCount + 1];
        Array.Fill(dp, long.MaxValue);
        dp[0] = 0;

        foreach (var component in components)
        {
            var next = new long[cycleCount + 1];
            Array.Fill(next, long.MaxValue);

            int minimumCycles = component.MinimumCycles;

            for (int used = 0; used <= cycleCount; used++)
            {
                if (dp[used] == long.MaxValue)
                    continue;

                int maximumCycles = Math.Min(component.OperationCount, cycleCount - used);

                for (int k = minimumCycles; k <= maximumCycles; k++)
                {
                    long cost = dp[used] + CalculateIdeal(component.OperationCount, k);
                    next[used + k] = Math.Min(next[used + k], cost);
                }
            }

            dp = next;
        }

        if (dp[cycleCount] == long.MaxValue)
            throw new InvalidOperationException("Brak dopuszczalnego podziału taktów pomiędzy komponenty.");

        return dp[cycleCount];
    }

    private static int CeilingDivide(int count, int capacity)
    {
        if (count == 0)
            return 0;

        if (capacity <= 0)
            throw new InvalidOperationException("Brak dostępnej pojemności dla wymaganych operacji.");

        return 1 + (count - 1) / capacity;
    }
}
