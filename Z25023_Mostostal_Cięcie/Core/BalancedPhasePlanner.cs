using System.Numerics;

namespace Z25023_Mostostal_Cięcie.Core;

public sealed record PhaseCoverage(long PhaseTicks, BigInteger OperationMask, PhaseAssignment[] Assignments);

public sealed record ComponentCoverage(int[] OperationIds, BigInteger FullMask, PhaseCoverage[] Phases, int[][] PhaseIndicesByOperation);

public sealed record BalancedPeriodCandidate(int Cycles, List<SimulationStep>? Peak, List<SimulationStep>? Guarded);

public sealed record BalancedRecipeSelection(
    int Cycles, int ExtraCycles, string Mode,
    List<SimulationStep> Steps,
    long PeakMomentTicks, long SumSquaredMomentTicks, long SumSquaredForce,
    bool TargetReached
);

public sealed record ComponentPlan(
    int[] PhaseIndices,
    PhaseAssignment[] Assignments,
    uint[] Masks,
    long PeakMomentTicks,
    long SumSquaredMomentTicks,
    long SumSquaredForce,
    int SinglePunchCycles,
    int TinyCycles,
    int HeavyCycles,
    int MaxForce
);

public class BalancedPhasePlanner
{
    private readonly MachineConfig _machine;
    private readonly PhasePackagePlanner _periodPlanner;

    public BalancedPhasePlanner(MachineConfig machine)
    {
        _machine = machine;
        _periodPlanner = new PhasePackagePlanner(machine);
    }

    /// <summary>
    /// Dzieli katalog na niezależne składowe grafu operacja–faza.
    /// Zachowuje wszystkie legalne przypisania, również alternatywne stemple.
    /// </summary>
    public static List<List<PhaseAssignment>> SplitCatalog(IReadOnlyList<PhaseAssignment> catalog)
    {
        var byOperation = catalog.GroupBy(a => a.OperationId).ToDictionary(g => g.Key, g => g.ToArray());
        var byPhase = catalog.GroupBy(a => a.PhaseTicks).ToDictionary(g => g.Key, g => g.ToArray());

        var visitedOperations = new HashSet<int>();
        var visitedPhases = new HashSet<long>();
        var components = new List<List<PhaseAssignment>>();
        var queue = new Queue<int>();

        foreach (int operationId in byOperation.Keys.OrderBy(id => id))
        {
            if (!visitedOperations.Add(operationId))
                continue;

            var component = new List<PhaseAssignment>();
            queue.Enqueue(operationId);

            while (queue.Count > 0)
            {
                int currentId = queue.Dequeue();

                foreach (var assignment in byOperation[currentId])
                {
                    if (!visitedPhases.Add(assignment.PhaseTicks))
                        continue;

                    var phaseAssignments = byPhase[assignment.PhaseTicks];
                    component.AddRange(phaseAssignments);

                    foreach (var candidate in phaseAssignments)
                    {
                        if (visitedOperations.Add(candidate.OperationId))
                            queue.Enqueue(candidate.OperationId);
                    }
                }
            }

            components.Add(component);
        }

        return components;
    }

    /// <summary>
    /// Buduje bitową reprezentację pokryć faz w obrębie jednej składowej.
    /// </summary>
    public static ComponentCoverage BuildCoverage(IReadOnlyList<PhaseAssignment> component)
    {
        var operationIds = component.Select(a => a.OperationId).Distinct().OrderBy(id => id).ToArray();
        var localIndices = operationIds.Select((id, index) => (id, index)).ToDictionary(x => x.id, x => x.index);

        var phaseGroups = component.GroupBy(a => a.PhaseTicks).OrderBy(g => g.Key).ToArray();
        var phases = new PhaseCoverage[phaseGroups.Length];

        var phaseIndices = operationIds.Select(_ => new List<int>()).ToArray();

        for (int p = 0; p < phaseGroups.Length; p++)
        {
            var assignments = phaseGroups[p].ToArray();
            BigInteger mask = BigInteger.Zero;

            foreach (int id in assignments.Select(a => a.OperationId).Distinct())
            {
                int index = localIndices[id];
                mask |= BigInteger.One << index;
                phaseIndices[index].Add(p);
            }

            phases[p] = new PhaseCoverage(phaseGroups[p].Key, mask, assignments);
        }

        BigInteger fullMask = (BigInteger.One << operationIds.Length) - BigInteger.One;

        return new ComponentCoverage(operationIds, fullMask, phases, phaseIndices.Select(p => p.ToArray()).ToArray());
    }

    /// <summary>
    /// Generuje alternatywne pokrycia składowej z zadaną liczbą faz.
    /// Zwraca indeksy faz w tablicy ComponentCoverage.Phases.
    /// </summary>
    public static List<int[]> GenerateCoverSets(ComponentCoverage coverage, MachineConfig machine, int phaseCount, int width = 64)
    {
        var phases = coverage.Phases;
        int n = coverage.OperationIds.Length;

        if (phaseCount <= 0 || phaseCount > Math.Min(n, phases.Length) || width <= 0)
            return new List<int[]>();

        var positions = Enumerable.Range(0, machine.MaxPunches)
            .Select(i => PositionMath.ToTicks(machine.GetPhysicalPunchPosition(i))).ToArray();

        var operationIndices = coverage.OperationIds.Select((id, i) => (id, i)).ToDictionary(x => x.id, x => x.i);
        BigInteger serrationMask = BigInteger.Zero;

        foreach (var phase in phases)
        {
            foreach (var a in phase.Assignments)
            {
                if (machine.IsSerrationPunch(a.PunchIndex))
                    serrationMask |= BigInteger.One << operationIndices[a.OperationId];
            }
        }

        BigInteger standardMask = coverage.FullMask ^ serrationMask;

        var phaseMasks = phases.Select(p => p.OperationMask).ToArray();
        var counts = phaseMasks.Select(m => (int)BigInteger.PopCount(m)).ToArray();
        var moments = phases.Select(p => p.Assignments.Sum(a => positions[a.PunchIndex])).ToArray();

        int maxStandard = phaseMasks.Max(m => (int)BigInteger.PopCount(m & standardMask));
        int maxSerration = machine.GetPunchIndices(true).Count();

        var occurrence = coverage.PhaseIndicesByOperation
            .Select(indices => indices.Aggregate(BigInteger.Zero, (mask, i) => mask | (BigInteger.One << i))).ToArray();

        var standardOrder = GetBits(standardMask).ToArray();
        var serrationOrder = GetBits(serrationMask).ToArray();

        var order = AlternateEnds(standardOrder).Concat(AlternateEnds(serrationOrder)).ToArray();
        var checkOrder = serrationOrder.Concat(standardOrder).ToArray();

        BigInteger allPhases = (BigInteger.One << phases.Length) - BigInteger.One;

        var states = new Dictionary<BigInteger, (BigInteger Left, long MomentCost, int Capacity)>
        {
            [BigInteger.Zero] = (coverage.FullMask, 0, 0)
        };

        // Porządek leksykograficzny rosnących indeksów faz.
        var phaseComparer = Comparer<BigInteger>.Create((a, b) =>
        {
            BigInteger diff = a ^ b;
            if (diff.IsZero)
                return 0;

            BigInteger bit = diff & -diff;
            return (a & bit) != BigInteger.Zero ? -1 : 1;
        });

        for (int level = 0; level < phaseCount; level++)
        {
            int remaining = phaseCount - level - 1;
            var children = new Dictionary<BigInteger, (BigInteger Left, long MomentCost, int Capacity)>();

            foreach (var state in states)
            {
                var (left, momentCost, capacity) = state.Value;

                if (left.IsZero)
                    continue;

                int operation = order.First(i => (left & (BigInteger.One << i)) != BigInteger.Zero);
                BigInteger candidates = remaining == 0 ? CommonPhases(left) : occurrence[operation];

                candidates &= ~state.Key;

                foreach (int p in GetBits(candidates))
                {
                    BigInteger missing = left & ~phaseMasks[p];

                    if (BigInteger.PopCount(missing & standardMask) > maxStandard * remaining ||
                        BigInteger.PopCount(missing & serrationMask) > maxSerration * remaining)
                        continue;

                    if (remaining == 1 && CommonPhases(missing).IsZero)
                        continue;

                    if (remaining >= 2 && phaseCount >= 5 && ExceedsLowerBound(missing, remaining))
                        continue;

                    BigInteger selected = state.Key | (BigInteger.One << p);

                    children.TryAdd(selected, (missing, momentCost + moments[p] * moments[p], capacity + counts[p]));
                }
            }

            if (remaining == 0)
                return children.Keys.Select(m => GetBits(m).ToArray()).ToList();

            if (children.Count == 0)
                return new List<int[]>();

            if (children.Count <= width)
            {
                states = children;
                continue;
            }

            var byCoverage = children.OrderBy(s => BigInteger.PopCount(s.Value.Left))
                .ThenBy(s => s.Value.MomentCost).ThenByDescending(s => s.Value.Capacity)
                .ThenBy(s => s.Key, phaseComparer).Take(width / 2);

            var byMoment = children.OrderBy(s => s.Value.MomentCost)
                .ThenBy(s => BigInteger.PopCount(s.Value.Left)).ThenByDescending(s => s.Value.Capacity)
                .ThenBy(s => s.Key, phaseComparer).Take(width - width / 2);

            states = byCoverage.Concat(byMoment).DistinctBy(s => s.Key).ToDictionary(s => s.Key, s => s.Value);
        }

        return new List<int[]>();

        BigInteger CommonPhases(BigInteger missing)
        {
            BigInteger common = allPhases;

            foreach (int i in GetBits(missing))
            {
                common &= occurrence[i];

                if (common.IsZero)
                    break;
            }

            return common;
        }

        bool ExceedsLowerBound(BigInteger missing, int available)
        {
            BigInteger used = BigInteger.Zero;
            int required = 0;

            foreach (int i in checkOrder)
            {
                if ((missing & (BigInteger.One << i)).IsZero || !(used & occurrence[i]).IsZero)
                    continue;

                used |= occurrence[i];

                if (++required > available)
                    return true;
            }

            return false;
        }
    }

    private static IEnumerable<int> GetBits(BigInteger mask)
    {
        while (!mask.IsZero)
        {
            yield return (int)BigInteger.TrailingZeroCount(mask);
            mask &= mask - BigInteger.One;
        }
    }

    private static IEnumerable<int> AlternateEnds(int[] indices)
    {
        int left = 0;
        int right = indices.Length - 1;

        while (left <= right)
        {
            yield return indices[left++];

            if (left <= right)
                yield return indices[right--];
        }
    }

    /// <summary>
    /// Buduje rzeczywiste przypisania i maski dla wybranego zbioru faz.
    /// Zwraca null, jeśli nie udało się uzyskać kompletnego, niepustego pokrycia.
    /// </summary>
    public static ComponentPlan? BuildComponentPlan(ComponentCoverage coverage, MachineConfig machine, int[] phaseIndices)
    {
        var selected = phaseIndices.OrderBy(i => i).ToArray();
        int k = selected.Length;
        int n = coverage.OperationIds.Length;

        if (k == 0)
            return null;

        var positions = Enumerable.Range(0, machine.MaxPunches)
            .Select(i => PositionMath.ToTicks(machine.GetPhysicalPunchPosition(i))).ToArray();

        var operationIndices = coverage.OperationIds.Select((id, i) => (id, i)).ToDictionary(x => x.id, x => x.i);
        var options = new List<(int Slot, PhaseAssignment Assignment)>[n];

        for (int i = 0; i < n; i++)
            options[i] = new();

        for (int slot = 0; slot < k; slot++)
        {
            foreach (var a in coverage.Phases[selected[slot]].Assignments.OrderBy(a => a.PunchIndex))
                options[operationIndices[a.OperationId]].Add((slot, a));
        }

        if (options.Any(o => o.Count == 0))
            return null;

        var moments = new long[k];
        var forces = new int[k];
        var assigned = new (int Slot, PhaseAssignment Assignment)[n];

        // Najpierw operacje wymuszone.
        for (int o = 0; o < n; o++)
        {
            if (options[o].Count != 1)
                continue;

            assigned[o] = options[o][0];
            Change(assigned[o], 1);
        }

        // Operacje swobodne, od największego dostępnego ramienia.
        var flexible = Enumerable.Range(0, n).Where(o => options[o].Count > 1)
            .OrderByDescending(o => options[o].Max(a => Math.Abs(positions[a.Assignment.PunchIndex]))).ToArray();

        foreach (int o in flexible)
        {
            var best = options[o].MinBy(a => (Increase(a), forces[a.Slot]));
            assigned[o] = best;
            Change(best, 1);
        }

        // Naprawa pustych faz.
        for (int slot = 0; slot < k; slot++)
        {
            if (forces[slot] > 0)
                continue;

            long bestCost = long.MaxValue;
            int bestOperation = -1;
            (int Slot, PhaseAssignment Assignment) best = default;

            foreach (int o in flexible)
            {
                var current = assigned[o];

                if (forces[current.Slot] < 2)
                    continue;

                long xi = positions[current.Assignment.PunchIndex];
                long removalCost = xi * (xi - 2 * moments[current.Slot]);

                foreach (var candidate in options[o])
                {
                    if (candidate.Slot != slot)
                        continue;

                    long cost = removalCost + Increase(candidate);

                    if (cost < bestCost)
                    {
                        bestCost = cost;
                        bestOperation = o;
                        best = candidate;
                    }
                }
            }

            if (bestOperation < 0)
                return null;

            Change(assigned[bestOperation], -1);
            assigned[bestOperation] = best;
            Change(best, 1);
        }

        // Dwa przebiegi poprawy, zgodnie z prototypem Python.
        for (int sweep = 0; sweep < 2; sweep++)
        {
            int changes = 0;

            foreach (int o in flexible)
            {
                var current = assigned[o];
                Change(current, -1);

                var best = current;
                var bestCost = (Increase(current), forces[current.Slot]);

                foreach (var candidate in options[o])
                {
                    if (candidate.Slot != current.Slot && forces[current.Slot] == 0)
                        continue;

                    var cost = (Increase(candidate), forces[candidate.Slot]);

                    if (cost.CompareTo(bestCost) < 0)
                    {
                        bestCost = cost;
                        best = candidate;
                    }
                }

                assigned[o] = best;
                Change(best, 1);

                if (best != current)
                    changes++;
            }

            if (changes == 0)
                break;
        }

        var masks = new uint[k];

        foreach (var a in assigned)
            masks[a.Slot] |= 1u << a.Assignment.PunchIndex;

        return new ComponentPlan(
            selected,
            assigned.Select(a => a.Assignment).ToArray(),
            masks,
            moments.Max(m => Math.Abs(m)),
            moments.Sum(m => m * m),
            forces.Sum(f => (long)f * f),
            forces.Count(f => f == 1),
            forces.Count(f => f <= 3),
            forces.Count(f => f >= 29),
            forces.Max());

        long Increase((int Slot, PhaseAssignment Assignment) a)
        {
            long x = positions[a.Assignment.PunchIndex];
            return x * (2 * moments[a.Slot] + x);
        }

        void Change((int Slot, PhaseAssignment Assignment) a, int sign)
        {
            moments[a.Slot] += sign * positions[a.Assignment.PunchIndex];
            forces[a.Slot] += sign;
        }
    }

    /// <summary>
    /// Zachowuje najlepsze warianty składowej według różnych kryteriów mechanicznych.
    /// </summary>
    public List<ComponentPlan> ShortlistComponentPlans(IEnumerable<ComponentPlan> plans, long periodTicks, int count = 2)
    {
        var all = plans.ToArray();

        if (all.Length == 0)
            return new();

        var cutCompatible = all.Where(p => p.Assignments.Any(a =>
            _periodPlanner.FindKnifePositionTicks(a.PhaseTicks, periodTicks).HasValue)).ToArray();

        var chosen = new List<ComponentPlan>();

        chosen.AddRange(all.OrderBy(p => (p.SumSquaredMomentTicks, p.PeakMomentTicks, p.SumSquaredForce)).Take(count));

        if (cutCompatible.Length < all.Length)
            chosen.AddRange(cutCompatible.OrderBy(p => (p.SumSquaredMomentTicks, p.PeakMomentTicks, p.SumSquaredForce)).Take(1));

        chosen.AddRange(all.OrderBy(p => (p.PeakMomentTicks, p.SumSquaredMomentTicks, p.SumSquaredForce)).Take(count));

        if (cutCompatible.Length < all.Length)
            chosen.AddRange(cutCompatible.OrderBy(p => (p.PeakMomentTicks, p.SumSquaredMomentTicks, p.SumSquaredForce)).Take(1));

        chosen.Add(all.MinBy(p => (p.SumSquaredForce, p.PeakMomentTicks, p.SumSquaredMomentTicks))!);
        chosen.Add(all.MinBy(p => (p.SinglePunchCycles, p.TinyCycles, p.HeavyCycles,
            p.PeakMomentTicks, p.SumSquaredMomentTicks, p.SumSquaredForce))!);

        return chosen.Distinct().ToList();
    }

    /// <summary>
    /// Wybiera najlepszy poprawny okres o zadanej liczbie taktów.
    /// Priorytety: maksymalny moment, suma kwadratów momentów, rozkład siły.
    /// </summary>
    public List<SimulationStep>? SelectBestPeriod(DetailConfig detail, IReadOnlyList<List<ComponentPlan>> pools,
    int phaseCount, IReadOnlyList<ComponentPlan>? reference = null)
    {
        if (phaseCount <= 0 || pools.Count == 0 || pools.Any(p => p.Count == 0))
            return null;

        long periodTicks = PositionMath.ToTicks(detail.Length) + PositionMath.ToTicks(_machine.BladeWidth);
        long maxDisplacement = PositionMath.ToTicks(_machine.MaxDisplacement);

        var selected = new ComponentPlan[pools.Count];
        (long Peak, long H, long B) bestScore = (long.MaxValue, long.MaxValue, long.MaxValue);

        Dictionary<long, List<PhaseAssignment>>? bestPackages = null;

        var limits = reference == null ? default : (
            Peak: reference.Max(p => p.PeakMomentTicks),
            H: reference.Sum(p => p.SumSquaredMomentTicks),
            KB: reference.Sum(p => p.PhaseIndices.Length) * reference.Sum(p => p.SumSquaredForce),
            Singles: reference.Sum(p => p.SinglePunchCycles),
            Tiny: reference.Sum(p => p.TinyCycles),
            Heavy: reference.Sum(p => p.HeavyCycles));

        Visit(0, phaseCount);

        return bestPackages == null ? null : _periodPlanner.CreatePeriod(detail, bestPackages, periodTicks);

        void Visit(int componentIndex, int remaining)
        {
            if (componentIndex == pools.Count)
            {
                if (remaining != 0)
                    return;

                var score = (Peak: selected.Max(p => p.PeakMomentTicks),
                    H: selected.Sum(p => p.SumSquaredMomentTicks), B: selected.Sum(p => p.SumSquaredForce));

                if (score.CompareTo(bestScore) >= 0)
                    return;

                if (reference != null &&
                    (score.Peak > limits.Peak || score.H > limits.H || phaseCount * score.B > limits.KB ||
                    selected.Sum(p => p.SinglePunchCycles) > limits.Singles ||
                    selected.Sum(p => p.TinyCycles) > limits.Tiny ||
                    selected.Sum(p => p.HeavyCycles) > limits.Heavy))
                    return;

                var assignments = selected.SelectMany(p => p.Assignments).ToArray();
                var phases = assignments.Select(a => a.PhaseTicks).Distinct().ToArray();

                if (phases.Length != phaseCount)
                    return;

                if (!phases.Any(p => _periodPlanner.FindKnifePositionTicks(p, periodTicks).HasValue))
                    return;

                if (PhasePackagePlanner.FindLargestGap(phases, periodTicks).Span > maxDisplacement)
                    return;

                bestScore = score;
                bestPackages = assignments.GroupBy(a => a.PhaseTicks).ToDictionary(g => g.Key, g => g.ToList());

                return;
            }

            foreach (var plan in pools[componentIndex])
            {
                int k = plan.PhaseIndices.Length;

                if (k > remaining)
                    continue;

                selected[componentIndex] = plan;
                Visit(componentIndex + 1, remaining - k);
            }
        }
    }

    private static IEnumerable<int[]> ExchangePhases(ComponentCoverage coverage, int[] selected, bool replace)
    {
        int variants = replace ? selected.Length : 1;

        for (int v = 0; v < variants; v++)
        {
            var retained = replace ? selected.Where((_, i) => i != v).ToArray() : selected;
            var used = retained.ToHashSet();

            BigInteger covered = retained.Aggregate(BigInteger.Zero, (mask, p) => mask | coverage.Phases[p].OperationMask);
            BigInteger missing = coverage.FullMask & ~covered;

            for (int p = 0; p < coverage.Phases.Length; p++)
            {
                if (used.Contains(p))
                    continue;

                if ((coverage.Phases[p].OperationMask & missing) != missing)
                    continue;

                yield return retained.Append(p).OrderBy(i => i).ToArray();
            }
        }
    }

    private List<ComponentPlan> BuildComponentPool(ComponentCoverage coverage, ComponentPlan original, long periodTicks, int width)
    {
        int k0 = original.PhaseIndices.Length;
        var cache = new Dictionary<BigInteger, ComponentPlan?>();
        var results = new Dictionary<int, List<ComponentPlan>>();

        int minCycles = Math.Max(1, k0 - 3);
        int maxCycles = Math.Min(k0 + 4, Math.Min(coverage.OperationIds.Length, coverage.Phases.Length));

        for (int k = minCycles; k <= maxCycles; k++)
        {
            // Pokrycia budowane od zera w pobliżu liczby bazowej.
            if (k <= k0 + 1)
                Test(GenerateCoverSets(coverage, _machine, k, width));

            // Wymiana fazy w rozwiązaniu bazowym.
            if (k == k0)
                Test(ExchangePhases(coverage, original.PhaseIndices, true));

            // Dodanie fazy do najlepszych wariantów poprzedniego budżetu.
            if (k > k0 && results.TryGetValue(k - 1, out var previous))
            {
                foreach (var plan in previous.Take(3))
                    Test(ExchangePhases(coverage, plan.PhaseIndices, false));
            }

            var plans = GetPlans(k);

            if (plans.Count == 0)
                continue;

            // Poprawa położenia jednej fazy.
            foreach (var plan in ShortlistComponentPlans(plans, periodTicks, 1).Take(k <= k0 + 1 ? 3 : 1))
                Test(ExchangePhases(coverage, plan.PhaseIndices, true));

            results[k] = ShortlistComponentPlans(GetPlans(k), periodTicks, 2);

            if (k == k0)
                results[k] = results[k].Prepend(original).Distinct().ToList();
        }

        return results.Values.SelectMany(p => p).ToList();

        void Test(IEnumerable<int[]> covers)
        {
            foreach (var cover in covers)
            {
                BigInteger key = cover.Aggregate(BigInteger.Zero, (mask, i) => mask | (BigInteger.One << i));

                if (!cache.ContainsKey(key))
                    cache[key] = BuildComponentPlan(coverage, _machine, cover);
            }
        }

        List<ComponentPlan> GetPlans(int cycles)
        {
            var plans = cache.Values.OfType<ComponentPlan>().Where(p => p.PhaseIndices.Length == cycles).ToList();

            if (cycles == k0)
                plans.Add(original);

            return plans;
        }
    }

    private ComponentPlan BuildReferencePlan(ComponentCoverage coverage, Dictionary<long, List<PhaseAssignment>> packages)
    {
        var indices = Enumerable.Range(0, coverage.Phases.Length)
            .Where(i => packages.ContainsKey(coverage.Phases[i].PhaseTicks)).ToArray();

        var groups = indices.Select(i => packages[coverage.Phases[i].PhaseTicks]).ToArray();

        var positions = Enumerable.Range(0, _machine.MaxPunches)
            .Select(i => PositionMath.ToTicks(_machine.GetPhysicalPunchPosition(i))).ToArray();

        var moments = groups.Select(g => g.Sum(a => positions[a.PunchIndex])).ToArray();
        var forces = groups.Select(g => g.Count).ToArray();
        var masks = groups.Select(g => g.Aggregate(0u, (mask, a) => mask | (1u << a.PunchIndex))).ToArray();

        return new ComponentPlan(indices, groups.SelectMany(g => g).ToArray(), masks,
            moments.Max(m => Math.Abs(m)), moments.Sum(m => m * m), forces.Sum(f => (long)f * f),
            forces.Count(f => f == 1), forces.Count(f => f <= 3), forces.Count(f => f >= 29), forces.Max());
    }

    /// <summary>
    /// Generuje warianty okresu od bazowej liczby taktów do K + maxExtraCycles.
    /// </summary>
    public List<BalancedPeriodCandidate> GenerateCandidates(DetailConfig detail, int maxExtraCycles = 3, int width = 64)
    {
        if (maxExtraCycles < 0 || maxExtraCycles > 3)
            throw new ArgumentOutOfRangeException(nameof(maxExtraCycles));

        long periodTicks = PositionMath.ToTicks(detail.Length) + PositionMath.ToTicks(_machine.BladeWidth);

        var catalog = _periodPlanner.BuildCatalog(detail);
        var baseline = _periodPlanner.BuildFeasiblePackages(detail);

        _periodPlanner.BalancePackages(baseline, catalog, PhaseBalanceMode.Moment);

        var components = SplitCatalog(catalog).Select(c => BuildCoverage(c)).ToArray();
        var reference = components.Select(c => BuildReferencePlan(c, baseline)).ToArray();

        var pools = new List<List<ComponentPlan>>();

        for (int i = 0; i < components.Length; i++)
            pools.Add(BuildComponentPool(components[i], reference[i], periodTicks, width));

        var results = new List<BalancedPeriodCandidate>();
        int k0 = baseline.Count;

        for (int k = k0; k <= k0 + maxExtraCycles; k++)
        {
            var peak = SelectBestPeriod(detail, pools, k);
            var guarded = SelectBestPeriod(detail, pools, k, reference);

            results.Add(new BalancedPeriodCandidate(k, peak, guarded));
        }

        return results;
    }

    /// <summary>
    /// Wybiera najkrótszy znaleziony okres spełniający zadany próg momentu.
    /// Przy braku takiego okresu zwraca najlepszy wariant diagnostyczny.
    /// </summary>
    public BalancedRecipeSelection? SelectRecipe(IReadOnlyList<BalancedPeriodCandidate> candidates,
        long targetPeakTicks, bool guardedOnly = false)
    {
        if (targetPeakTicks < 0)
            throw new ArgumentOutOfRangeException(nameof(targetPeakTicks));

        if (candidates.Count == 0)
            return null;

        int k0 = candidates.Min(c => c.Cycles);
        var analyzer = new ToolLoadAnalyzer(_machine);
        var recipes = new List<BalancedRecipeSelection>();

        foreach (var candidate in candidates)
        {
            Add(candidate.Guarded, candidate.Cycles, "Guarded");

            if (!guardedOnly)
                Add(candidate.Peak, candidate.Cycles, "Peak");
        }

        var acceptable = recipes.Where(r => r.TargetReached)
            .OrderBy(r => (r.Cycles, r.PeakMomentTicks, r.SumSquaredMomentTicks, r.SumSquaredForce))
            .FirstOrDefault();

        if (acceptable != null)
            return acceptable;

        return recipes.OrderBy(r => (r.PeakMomentTicks, r.Cycles, r.SumSquaredMomentTicks, r.SumSquaredForce))
            .FirstOrDefault();

        void Add(List<SimulationStep>? steps, int cycles, string mode)
        {
            if (steps == null)
                return;

            var load = analyzer.AnalyzePeriod(steps);
            var moments = load.Cycles.Select(c => PositionMath.ToTicks(c.Moment)).ToArray();

            long peak = moments.Max(m => Math.Abs(m));
            long h = moments.Sum(m => m * m);
            long b = load.Cycles.Sum(c => (long)c.TotalForce * c.TotalForce);

            recipes.Add(new BalancedRecipeSelection(cycles, cycles - k0, mode, steps,
                peak, h, b, peak <= targetPeakTicks));
        }
    }
}