using System;
using System.Collections.Generic;
using System.Linq;
using Z25023_Mostostal_Cięcie.Core;

namespace Z25023_Mostostal_Cięcie.Experimental;

/// <summary>
/// Generuje wszystkie fizycznie możliwe fazy taktów oraz przypisania operacji do stempli.
/// </summary>
public class CycleCandidateGenerator
{
    private readonly MachineConfig _machine;

    public CycleCandidateGenerator(MachineConfig machine)
    {
        _machine = machine;
    }

    public IReadOnlyList<CycleCandidate> Generate(DetailConfig detail, IReadOnlyList<RequiredOperation> operations)
    {
        // 1. Walidacja podstawowej konfiguracji maszyny
        if (_machine.MaxPunches <= 0 || _machine.MaxPunches > 32)
        {
            throw new ArgumentException( "Nieprawidłowa liczba stempli maszyny.");
        }

        if (_machine.EnableSerration && (_machine.SerrationMaxPunches <= 0 || _machine.SerrationMaxPunches >= _machine.MaxPunches))
        {
            throw new ArgumentException( "Nieprawidłowy podział stref narzędzia.");
        }

        // 2. Okres produkcyjny - długośc płaskownika + szerokośc noża
        long period = PositionMath.ToTicks(detail.Length) + PositionMath.ToTicks(_machine.BladeWidth);

        if (period <= 0)
        {
            throw new ArgumentException( "Nieprawidłowa długość okresu produkcyjnego.");
        }

        // 3. Słownik wszystkich możliwych faz
        var candidates = new SortedDictionary<long, List<OperationAssignment>>();

        // 4. Analiza wszystkich wymaganych operacji
        foreach (var operation in operations)
        {
            long operationX = PositionMath.ToTicks(operation.PhysicalX);

            int minPunch;
            int maxPunch;

            if (operation.Kind == OperationKind.Serration)
            {
                if (!_machine.EnableSerration)
                {
                    throw new InvalidOperationException("Seratacja jest wyłączona.");
                }

                minPunch = 0;
                maxPunch = _machine.SerrationMaxPunches - 1;
            }
            else
            {
                minPunch = _machine.EnableSerration
                    ? _machine.SerrationMaxPunches
                    : 0;

                maxPunch = _machine.MaxPunches - 1;
            }

            // 5. Sprawdzamy każdy dostępny stempel
            for (int punchIndex = minPunch; punchIndex <= maxPunch; punchIndex++)
            {
                long punchX = PositionMath.ToTicks(_machine.GetPhysicalPunchPosition(punchIndex));

                // Kinematyka dla detalu o indeksie 0
                long rawDelta = operationX + punchX;

                // Faza w obrębie okresu produkcyjnego
                long phase = PositionMath.PositiveModulo(rawDelta, period);

                // Informacja o przesunięciu okresu
                long cycleOffset = (rawDelta - phase) / period;

                if (!candidates.TryGetValue(phase, out var assignments))
                {
                    assignments = new List<OperationAssignment>();
                    candidates.Add(phase, assignments);
                }

                assignments.Add(new OperationAssignment(
                    OperationId: operation.Id,
                    Kind: operation.Kind,
                    PunchIndex: punchIndex,
                    CycleOffset: cycleOffset));
            }
        }

        // 6. Budowa posortowanej listy kandydatów
        return candidates
            .Select(item => new CycleCandidate(
                PhaseTicks: item.Key,
                Assignments: item.Value
                    .OrderBy(a => a.PunchIndex)
                    .ToArray()))
            .ToList();
    }
}
