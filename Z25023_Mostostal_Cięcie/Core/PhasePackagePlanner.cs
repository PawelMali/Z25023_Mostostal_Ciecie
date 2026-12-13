namespace Z25023_Mostostal_Cięcie.Core;

/// <summary>
/// Legalna możliwość wykonania wymaganej operacji.
/// </summary>
public readonly record struct PhaseAssignment(
    int OperationId,
    int PunchIndex,
    long PhaseTicks,
    long CycleOffset
);

public enum PhaseBalanceMode
{
    None,
    Force,
    Joint,
    Moment
}

public class PhasePackagePlanner
{
    private readonly MachineConfig _machine;

    public PhasePackagePlanner(MachineConfig machine)
    {
        _machine = machine;
    }

    /// <summary>
    /// Buduje katalog wszystkich legalnych przypisań operacji do faz i stempli.
    /// </summary>
    public List<PhaseAssignment> BuildCatalog(DetailConfig detail)
    {
        var logic = new ProductionLogic(_machine);
        var operations = logic.BuildRequiredOperations(detail);

        long periodTicks = PositionMath.ToTicks(detail.Length) + PositionMath.ToTicks(_machine.BladeWidth);

        var standardPunches = _machine.GetPunchIndices(false).ToArray();
        var serrationPunches = _machine.GetPunchIndices(true).ToArray();

        var punchPositions = Enumerable.Range(0, _machine.MaxPunches)
            .Select(i => PositionMath.ToTicks(_machine.GetPhysicalPunchPosition(i))).ToArray();

        var catalog = new List<PhaseAssignment>();

        foreach (var operation in operations)
        {
            long operationTicks = PositionMath.ToTicks(operation.PhysicalX);
            var punches = operation.Kind == OperationKind.Serration ? serrationPunches : standardPunches;

            foreach (int i in punches)
            {
                long deltaTicks = operationTicks + punchPositions[i];
                long phaseTicks = PositionMath.PositiveModulo(deltaTicks, periodTicks);
                long cycleOffset = (deltaTicks - phaseTicks) / periodTicks;

                catalog.Add(new PhaseAssignment(operation.Id, i, phaseTicks, cycleOffset));
            }
        }

        return catalog;
    }

    public Dictionary<long, List<PhaseAssignment>> BuildInitialPackages(DetailConfig detail)
    {
        return BuildInitialPackages(BuildCatalog(detail));
    }

    private Dictionary<long, List<PhaseAssignment>> BuildInitialPackages(
        IReadOnlyList<PhaseAssignment> catalog, HashSet<long>? allowedFirstPhases = null)
    {
        var punchPositions = Enumerable.Range(0, _machine.MaxPunches)
            .Select(i => PositionMath.ToTicks(_machine.GetPhysicalPunchPosition(i))).ToArray();

        var candidates = catalog.GroupBy(a => a.PhaseTicks).ToDictionary(
            g => g.Key,
            g => g.GroupBy(a => a.OperationId)
                .Select(o => o.MinBy(a => (Math.Abs(punchPositions[a.PunchIndex]), a.PunchIndex))).ToList());

        var packages = new Dictionary<long, List<PhaseAssignment>>();

        while (candidates.Count > 0)
        {
            var active = candidates.Where(p => packages.Count > 0 || allowedFirstPhases == null || allowedFirstPhases.Contains(p.Key));

            var best = active.MinBy(p => (
                -p.Value.Count,
                Math.Abs(p.Value.Sum(a => punchPositions[a.PunchIndex])),
                p.Key));

            if (best.Value.Count == 0)
                break;

            packages.Add(best.Key, best.Value);
            candidates.Remove(best.Key);

            var assignedIds = best.Value.Select(a => a.OperationId).ToHashSet();

            foreach (var candidate in candidates.Values)
                candidate.RemoveAll(a => assignedIds.Contains(a.OperationId));
        }

        return packages;
    }

    /// <summary>
    /// Generuje pakiety zawierające przynajmniej jedną fazę umożliwiającą cięcie.
    /// </summary>
    public Dictionary<long, List<PhaseAssignment>> BuildCutCompatiblePackages(DetailConfig detail)
    {
        var catalog = BuildCatalog(detail);
        long periodTicks = PositionMath.ToTicks(detail.Length) + PositionMath.ToTicks(_machine.BladeWidth);

        return BuildCutCompatiblePackages(catalog, periodTicks);
    }

    private Dictionary<long, List<PhaseAssignment>> BuildCutCompatiblePackages(IReadOnlyList<PhaseAssignment> catalog, long periodTicks)
    {
        var cutPhases = catalog.Select(a => a.PhaseTicks).Distinct()
            .Where(p => FindKnifePositionTicks(p, periodTicks).HasValue).ToHashSet();

        if (cutPhases.Count == 0)
            throw new InvalidOperationException("Brak fazy umożliwiającej synchronizację gilotyny.");

        var packages = BuildInitialPackages(catalog);

        if (!packages.Keys.Any(cutPhases.Contains))
            packages = BuildInitialPackages(catalog, cutPhases);

        return packages;
    }

    internal static (long Start, long Span) FindLargestGap(IEnumerable<long> phases, long periodTicks)
    {
        var sorted = phases.OrderBy(p => p).ToArray();

        long largestStart = 0;
        long largestSpan = 0;

        for (int i = 0; i < sorted.Length; i++)
        {
            long next = i + 1 < sorted.Length ? sorted[i + 1] : sorted[0] + periodTicks;
            long span = next - sorted[i];

            if (span > largestSpan)
            {
                largestStart = sorted[i];
                largestSpan = span;
            }
        }

        return (largestStart, largestSpan);
    }

    internal long? FindKnifePositionTicks(long phaseTicks, long periodTicks)
    {
        long shearMin = PositionMath.ToTicks(_machine.ShearMin);
        long shearMax = PositionMath.ToTicks(_machine.ShearMax);
        long halfBladeWidth = PositionMath.ToTicks(_machine.BladeWidth / 2.0);

        long knifeTicks = shearMin + PositionMath.PositiveModulo(phaseTicks + halfBladeWidth - shearMin, periodTicks);

        return knifeTicks <= shearMax ? knifeTicks : null;
    }

    /// <summary>
    /// Naprawia nadmierne przesuwy przez przenoszenie operacji do nowych faz.
    /// </summary>
    private void RepairDisplacements(Dictionary<long, List<PhaseAssignment>> packages, IReadOnlyList<PhaseAssignment> catalog, long periodTicks)
    {
        long maxDisplacement = PositionMath.ToTicks(_machine.MaxDisplacement);

        var punchPositions = Enumerable.Range(0, _machine.MaxPunches)
            .Select(i => PositionMath.ToTicks(_machine.GetPhysicalPunchPosition(i))).ToArray();

        var representatives = catalog.GroupBy(a => (a.PhaseTicks, a.OperationId))
            .Select(g => g.MinBy(a => (Math.Abs(punchPositions[a.PunchIndex]), a.PunchIndex))).ToList();

        var assigned = packages.Values.SelectMany(p => p).ToDictionary(a => a.OperationId);

        while (true)
        {
            var (start, span) = FindLargestGap(packages.Keys, periodTicks);

            if (span <= maxDisplacement)
                return;

            var candidates = representatives.Where(a =>
            {
                long distance = PositionMath.PositiveModulo(a.PhaseTicks - start, periodTicks);
                return distance > 0 && distance < span && packages[assigned[a.OperationId].PhaseTicks].Count > 1;
            }).ToList();

            if (candidates.Count == 0)
                throw new InvalidOperationException("Nie znaleziono możliwości naprawy nadmiernego przesuwu.");

            var best = candidates.MinBy(a => (
                Math.Abs(2 * PositionMath.PositiveModulo(a.PhaseTicks - start, periodTicks) - span),
                a.PhaseTicks, a.OperationId, a.PunchIndex));

            var previous = assigned[best.OperationId];

            packages[previous.PhaseTicks].Remove(previous);
            packages.Add(best.PhaseTicks, new List<PhaseAssignment> { best });

            assigned[best.OperationId] = best;
        }
    }

    public Dictionary<long, List<PhaseAssignment>> BuildFeasiblePackages(DetailConfig detail)
    {
        var catalog = BuildCatalog(detail);
        long periodTicks = PositionMath.ToTicks(detail.Length) + PositionMath.ToTicks(_machine.BladeWidth);

        return BuildFeasiblePackages(catalog, periodTicks);
    }

    private Dictionary<long, List<PhaseAssignment>> BuildFeasiblePackages(IReadOnlyList<PhaseAssignment> catalog, long periodTicks)
    {
        var packages = BuildCutCompatiblePackages(catalog, periodTicks);

        RepairDisplacements(packages, catalog, periodTicks);

        return packages;
    }

    /// <summary>
    /// Generuje kompletny i zwalidowany okres produkcyjny.
    /// </summary>
    public List<SimulationStep> GeneratePeriod(DetailConfig detail, PhaseBalanceMode balanceMode = PhaseBalanceMode.None)
    {
        var catalog = BuildCatalog(detail);
        long periodTicks = PositionMath.ToTicks(detail.Length) + PositionMath.ToTicks(_machine.BladeWidth);

        var packages = BuildFeasiblePackages(catalog, periodTicks);

        BalancePackages(packages, catalog, balanceMode);

        return CreatePeriod(detail, packages, periodTicks);
    }

    internal List<SimulationStep> CreatePeriod(DetailConfig detail, Dictionary<long, List<PhaseAssignment>> packages, long periodTicks)
    {
        long? knifeTicks = null;
        long cutPhase = 0;

        // Wybieramy najniższą dopuszczalną nastawę gilotyny.
        foreach (long phase in packages.Keys)
        {
            long? candidate = FindKnifePositionTicks(phase, periodTicks);

            if (candidate.HasValue && (!knifeTicks.HasValue || candidate.Value < knifeTicks.Value))
            {
                knifeTicks = candidate.Value;
                cutPhase = phase;
            }
        }

        if (!knifeTicks.HasValue)
            throw new InvalidOperationException("Brak możliwości synchronizacji gilotyny.");

        // Obracamy okres tak, aby takt z cięciem był ostatni.
        var orderedPhases = packages.Keys.OrderBy(p => p <= cutPhase ? p + periodTicks : p).ToArray();

        long previousPhase = cutPhase;
        long deltaTicks = knifeTicks.Value - PositionMath.ToTicks(_machine.BladeWidth / 2.0);
        double knifePosition = PositionMath.ToMillimeters(knifeTicks.Value);

        var steps = new List<SimulationStep>(packages.Count);

        foreach (long phase in orderedPhases)
        {
            long displacement = PositionMath.PositiveModulo(phase - previousPhase, periodTicks);

            if (displacement == 0)
                displacement = periodTicks;

            deltaTicks += displacement;

            var assignments = packages[phase];
            uint mask = 0;

            foreach (var assignment in assignments)
            {
                uint bit = 1u << assignment.PunchIndex;

                if ((mask & bit) != 0)
                    throw new InvalidOperationException("Powielony stempel w pakiecie fazowym.");

                mask |= bit;
            }

            // Pozycja czoła najwcześniejszego detalu obsługiwanego w danym takcie.
            long cycleIndex = (deltaTicks - phase) / periodTicks;
            long frontTicks = (cycleIndex - assignments.Max(a => a.CycleOffset)) * periodTicks;

            bool isCut = phase == cutPhase;

            steps.Add(new SimulationStep(
                StepNumber: steps.Count + 1,
                Delta: PositionMath.ToMillimeters(deltaTicks),
                StepDisplacement: PositionMath.ToMillimeters(displacement),
                FrontPosition: PositionMath.ToMillimeters(frontTicks),
                PunchesMask: mask,
                IsCutActive: isCut,
                CutTargetX: knifePosition,
                Info: isCut ? "PHASE PACKAGE & SYNC CUT" : "PHASE PACKAGE"));

            previousPhase = phase;
        }

        ValidateGeneratedPeriod(detail, steps);

        return steps;
    }

    private void ValidateGeneratedPeriod(DetailConfig detail, IReadOnlyList<SimulationStep> steps)
    {
        var validator = new ProductionValidator(_machine);

        var errors = validator.ValidatePeriod(detail, steps)
            .Concat(validator.ValidateDisplacements(detail, steps))
            .Concat(validator.ValidateKnife(detail, steps)).ToList();

        if (steps.Count > 0 && !steps[^1].IsCutActive)
            errors.Add("Ostatni takt okresu nie zawiera cięcia.");

        if (errors.Count > 0)
            throw new InvalidOperationException("Niepoprawny okres produkcyjny:\n" + string.Join("\n", errors));
    }

    /// <summary>
    /// Balansuje przypisania operacji bez zmiany wybranych faz produkcyjnych.
    /// </summary>
    internal void BalancePackages(Dictionary<long, List<PhaseAssignment>> packages, IReadOnlyList<PhaseAssignment> catalog, PhaseBalanceMode mode)
    {
        if (mode == PhaseBalanceMode.None)
            return;

        var punchPositions = Enumerable.Range(0, _machine.MaxPunches)
            .Select(i => PositionMath.ToTicks(_machine.GetPhysicalPunchPosition(i))).ToArray();

        var options = catalog.GroupBy(a => a.OperationId).OrderBy(g => g.Key)
            .ToDictionary(g => g.Key, g => g.OrderBy(a => a.PunchIndex).ToArray());

        var assigned = packages.Values.SelectMany(p => p).ToDictionary(a => a.OperationId);
        var moments = packages.ToDictionary(p => p.Key, p => p.Value.Sum(a => punchPositions[a.PunchIndex]));

        // Dwa przebiegi zgodnie z prototypem referencyjnym.
        int maxSweeps = mode == PhaseBalanceMode.Moment ? 8 : 2;

        for (int sweep = 0; sweep < maxSweeps; sweep++)
        {
            int changes = 0;

            foreach (var operation in options)
            {
                var current = assigned[operation.Key];
                long a = current.PhaseTicks;
                long xi = punchPositions[current.PunchIndex];
                long ma = moments[a];
                int fa = packages[a].Count;

                (long Primary, long Secondary) bestDelta = (0, 0);
                PhaseAssignment? best = null;

                foreach (var candidate in operation.Value)
                {
                    long b = candidate.PhaseTicks;

                    if (!packages.TryGetValue(b, out var target))
                        continue;

                    long xj = punchPositions[candidate.PunchIndex];
                    long mb = moments[b];
                    int fb = target.Count;

                    long deltaForce;
                    long deltaMoment;

                    if (a == b)
                    {
                        // Zmiana stempla w obrębie tego samego taktu.
                        deltaForce = 0;
                        deltaMoment = Square(ma - xi + xj) - Square(ma);
                    }
                    else
                    {
                        // Takt źródłowy musi pozostać niepusty.
                        if (fa <= 1)
                            continue;

                        deltaForce = 2L * (fb - fa + 1);
                        deltaMoment = Square(ma - xi) - Square(ma) + Square(mb + xj) - Square(mb);
                    }

                    if (mode == PhaseBalanceMode.Joint && (deltaForce > 0 || deltaMoment > 0))
                        continue;

                    var delta = mode == PhaseBalanceMode.Moment ? (deltaMoment, deltaForce) : (deltaForce, deltaMoment);

                    if (delta.CompareTo(bestDelta) < 0)
                    {
                        bestDelta = delta;
                        best = candidate;
                    }
                }

                if (!best.HasValue)
                    continue;

                var selected = best.Value;

                packages[a].Remove(current);
                packages[selected.PhaseTicks].Add(selected);

                assigned[operation.Key] = selected;

                moments[a] -= xi;
                moments[selected.PhaseTicks] += punchPositions[selected.PunchIndex];

                changes++;
            }

            if (changes == 0)
                break;
        }
    }

    private static long Square(long value)
    {
        return value * value;
    }

    /// <summary>
    /// Odtwarza uderzenia dla skończonej liczby detali na podstawie okresu produkcyjnego.
    /// Metoda służy do wizualizacji, nie do generowania receptury rozruchowej PLC.
    /// </summary>
    public List<SimulationStep> ExpandPeriod(DetailConfig detail, IReadOnlyList<SimulationStep> period, int detailCount, out int startupDetailCount)
    {
        long periodTicks = PositionMath.ToTicks(detail.Length) + PositionMath.ToTicks(_machine.BladeWidth);
        long knifeTicks = PositionMath.ToTicks(period[0].CutTargetX);
        long halfBladeWidth = PositionMath.ToTicks(_machine.BladeWidth / 2.0);
        long cutAnchor = knifeTicks - halfBladeWidth;

        var template = new List<(long DeltaTicks, uint Bit)>();

        // Odtworzenie wszystkich operacji pojedynczego detalu.
        foreach (var step in period)
        {
            long phase = PositionMath.PositiveModulo(PositionMath.ToTicks(step.Delta), periodTicks);

            for (int i = 0; i < _machine.MaxPunches; i++)
            {
                uint bit = 1u << i;
                if ((step.PunchesMask & bit) == 0)
                    continue;

                long punchTicks = PositionMath.ToTicks(_machine.GetPhysicalPunchPosition(i));
                long holeTicks = PositionMath.PositiveModulo(phase - punchTicks, periodTicks);

                template.Add((holeTicks + punchTicks, bit));
            }
        }

        // Początek symulacji: ostatnie cięcie przed lub w pierwszej operacji D1.
        long firstProductionDelta = template.Min(h => h.DeltaTicks);
        long startLimit = Math.Min(firstProductionDelta, cutAnchor - periodTicks);
        long startDelta = startLimit - PositionMath.PositiveModulo(startLimit - cutAnchor, periodTicks);

        startupDetailCount = (int)((cutAnchor - startDelta) / periodTicks);

        var grouped = new SortedDictionary<long, (uint Mask, long FrontTicks)>();

        // Detale o ujemnych indeksach stanowią materiał rozruchowy.
        for (int d = -startupDetailCount; d < detailCount; d++)
        {
            long frontTicks = d * periodTicks;

            foreach (var hit in template)
            {
                long deltaTicks = frontTicks + hit.DeltaTicks;

                if (deltaTicks < startDelta)
                    continue;

                if (grouped.TryGetValue(deltaTicks, out var group))
                    grouped[deltaTicks] = (group.Mask | hit.Bit, Math.Min(group.FrontTicks, frontTicks));
                else
                    grouped.Add(deltaTicks, (hit.Bit, frontTicks));
            }
        }

        var steps = new List<SimulationStep>(grouped.Count);
        long previousDelta = startDelta;

        foreach (var group in grouped)
        {
            long delta = group.Key;
            long displacement = delta - previousDelta;
            long cutOffset = delta - cutAnchor;

            bool isCut = cutOffset % periodTicks == 0
                && cutOffset >= -startupDetailCount * periodTicks
                && cutOffset <= detailCount * periodTicks;

            steps.Add(new SimulationStep(
                StepNumber: steps.Count + 1,
                Delta: PositionMath.ToMillimeters(delta),
                StepDisplacement: PositionMath.ToMillimeters(displacement),
                FrontPosition: PositionMath.ToMillimeters(group.Value.FrontTicks),
                PunchesMask: group.Value.Mask,
                IsCutActive: isCut,
                CutTargetX: period[0].CutTargetX,
                Info: isCut ? "PHASE PACKAGE & SYNC CUT" : "PHASE PACKAGE"));

            previousDelta = delta;
        }

        if (steps.Count == 0 || !steps[0].IsCutActive || steps[0].StepDisplacement != 0)
            throw new InvalidOperationException("Niepoprawny początek symulacji.");

        return steps;
    }
}