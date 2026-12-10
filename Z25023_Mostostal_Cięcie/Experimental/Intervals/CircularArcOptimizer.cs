using System;
using System.Collections.Generic;
using System.Linq;
using Z25023_Mostostal_Cięcie.Core;

namespace Z25023_Mostostal_Cięcie.Experimental;

public class CircularArcOptimizer
{
    /// <summary>
    /// Wyznacza minimalny zbiór punktów pokrywających przedziały liniowe.
    /// </summary>
    public IReadOnlyList<long> SolveLinear(IReadOnlyList<(long Start, long End)> intervals)
    {
        if (intervals.Any(i => i.Start > i.End))
            throw new ArgumentException("Nieprawidłowy przedział liniowy.");

        var points = new List<long>();
        long? lastPoint = null;

        foreach (var interval in intervals.OrderBy(i => i.End))
        {
            // Ostatni wybrany punkt pokrywa bieżący przedział.
            if (lastPoint.HasValue && lastPoint.Value >= interval.Start)
                continue;

            // Wybieramy najwcześniejszy prawy koniec.
            lastPoint = interval.End;
            points.Add(interval.End);
        }

        return points;
    }

    /// <summary>
    /// Wyznacza minimalny zbiór punktów pokrywających łuki jednej klasy reszty.
    /// </summary>
    public IReadOnlyList<long> SolveCircular(ModularPhaseTransform transform, IReadOnlyList<OperationArc> arcs)
    {
        if (arcs.Count == 0)
            return Array.Empty<long>();

        long residue = arcs[0].Residue;

        if (arcs.Any(a => a.Residue != residue))
            throw new ArgumentException("Łuki muszą należeć do jednej klasy reszty.");

        if (arcs.Any(a => a.PointCount <= 0 || a.PointCount > transform.RingSize || a.StartIndex < 0 || a.StartIndex >= transform.RingSize))
            throw new ArgumentException("Nieprawidłowa geometria łuku.");

        // Wybieramy najkrótszy łuk, aby ograniczyć liczbę wariantów.
        var anchor = arcs.OrderBy(a => a.PointCount).First();

        IReadOnlyList<long>? best = null;

        foreach (long point in anchor.GetIndices(transform))
        {
            var result = SolveWithFixedPoint(transform, arcs, point);

            if (best == null || result.Count < best.Count)
                best = result;

            // Jeden punkt to najmniejszy możliwy wynik dla niepustego zbioru.
            if (best.Count == 1)
                break;
        }

        return best!;
    }

    /// <summary>
    /// Rozwiązuje problem pokrycia przy obowiązkowym punkcie okręgu.
    /// </summary>
    private IReadOnlyList<long> SolveWithFixedPoint(ModularPhaseTransform transform, IReadOnlyList<OperationArc> arcs, long fixedPoint)
    {
        var intervals = new List<(long Start, long End)>();

        foreach (var arc in arcs)
        {
            // Łuk jest już pokryty przez obowiązkowy punkt.
            if (arc.ContainsIndex(fixedPoint, transform))
                continue;

            // Przesuwamy początek układu współrzędnych do obowiązkowego punktu.
            long start = PositionMath.PositiveModulo(arc.StartIndex - fixedPoint, transform.RingSize);
            long end = checked(start + arc.PointCount - 1);

            intervals.Add((start, end));
        }

        var linearPoints = SolveLinear(intervals);
        var result = new List<long> { fixedPoint };

        // Powrót do pierwotnych indeksów okręgu.
        foreach (long point in linearPoints)
        {
            result.Add(PositionMath.PositiveModulo(checked(point + fixedPoint), transform.RingSize));
        }

        result.Sort();

        return result;
    }

    /// <summary>
    /// Wyznacza minimalne pokrycie niezależnych klas reszt.
    /// </summary>
    public IReadOnlyList<ArcGroupResult> SolveGroups(ModularPhaseTransform transform, IReadOnlyList<OperationArc> arcs)
    {
        var results = new List<ArcGroupResult>();

        foreach (var group in arcs.GroupBy(a => a.Residue).OrderBy(g => g.Key))
        {
            var selectedIndices = SolveCircular(transform, group.ToArray());

            results.Add(new ArcGroupResult(group.Key, selectedIndices));
        }

        return results;
    }

    /// <summary>
    /// Odtwarza wybrane fazy w fizycznej kolejności produkcyjnej.
    /// </summary>
    public IReadOnlyList<long> BuildPhysicalPhases(ModularPhaseTransform transform, IReadOnlyList<ArcGroupResult> groups)
    {
        return groups.SelectMany(g => g.SelectedIndices.Select(i => transform.ToPhase(g.Residue, i))).OrderBy(p => p).ToArray();
    }

    /// <summary>
    /// Wyznacza najniższą dopuszczalną pozycję gilotyny dla podanej fazy.
    /// </summary>
    private static long? FindKnifePosition(long phaseTicks, long periodTicks, long shearMinTicks, long shearMaxTicks, long halfBladeTicks)
    {
        long knifePosition = checked(shearMinTicks + PositionMath.PositiveModulo(checked(phaseTicks + halfBladeTicks - shearMinTicks), periodTicks));

        return knifePosition <= shearMaxTicks ? knifePosition : null;
    }

    /// <summary>
    /// Wyznacza dokładne minimum pokrycia łuków z obowiązkową fazą cięcia.
    /// </summary>
    public ArcCoverResult? SolveWithCut(ModularPhaseTransform transform, IReadOnlyList<OperationArc> arcs, long shearMinTicks, long shearMaxTicks, long halfBladeTicks)
    {
        if (shearMinTicks > shearMaxTicks)
            throw new ArgumentException("Nieprawidłowy zakres gilotyny.");

        var groups = SolveGroups(transform, arcs).ToArray();

        // 1. Sprawdzamy, czy istniejące minimum umożliwia cięcie.
        foreach (var group in groups)
        {
            foreach (long index in group.SelectedIndices)
            {
                long phase = transform.ToPhase(group.Residue, index);
                long? knifePosition = FindKnifePosition(phase, transform.PeriodTicks, shearMinTicks, shearMaxTicks, halfBladeTicks);

                if (knifePosition.HasValue)
                    return new ArcCoverResult(groups, phase, knifePosition.Value);
            }
        }

        // 2. Grupujemy łuki według klas reszt.
        var arcsByResidue = arcs.GroupBy(a => a.Residue).ToDictionary(g => g.Key, g => g.ToArray());

        int bestExtraCycles = int.MaxValue;
        int bestGroupIndex = -1;
        IReadOnlyList<long>? bestIndices = null;
        long bestCutPhase = 0;
        long bestKnifePosition = 0;

        // 3. Szukamy najtańszego wariantu wymuszenia cięcia.
        for (int i = 0; i < groups.Length; i++)
        {
            var group = groups[i];
            var groupArcs = arcsByResidue[group.Residue];

            var candidateIndices = groupArcs.SelectMany(a => a.GetIndices(transform)).Distinct();

            foreach (long index in candidateIndices)
            {
                long phase = transform.ToPhase(group.Residue, index);
                long? knifePosition = FindKnifePosition(phase, transform.PeriodTicks, shearMinTicks, shearMaxTicks, halfBladeTicks);

                if (!knifePosition.HasValue)
                    continue;

                var selectedIndices = SolveWithFixedPoint(transform, groupArcs, index);
                int extraCycles = selectedIndices.Count - group.MinimumCycles;

                if (extraCycles >= bestExtraCycles)
                    continue;

                bestExtraCycles = extraCycles;
                bestGroupIndex = i;
                bestIndices = selectedIndices;
                bestCutPhase = phase;
                bestKnifePosition = knifePosition.Value;

                // Nie istnieje rozwiązanie o ujemnym koszcie cięcia.
                if (bestExtraCycles == 0)
                    break;
            }

            if (bestExtraCycles == 0)
                break;
        }

        // 4. Żadna dostępna faza nie umożliwia cięcia.
        if (bestGroupIndex == -1)
            return null;

        // 5. Zastępujemy wyłącznie grupę realizującą cięcie.
        groups[bestGroupIndex] = new ArcGroupResult(groups[bestGroupIndex].Residue, bestIndices!);

        return new ArcCoverResult(groups, bestCutPhase, bestKnifePosition);
    }
}
