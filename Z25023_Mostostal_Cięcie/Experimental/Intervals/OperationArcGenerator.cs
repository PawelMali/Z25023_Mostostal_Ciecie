using System;
using System.Collections.Generic;
using Z25023_Mostostal_Cięcie.Core;

namespace Z25023_Mostostal_Cięcie.Experimental;

public class OperationArcGenerator
{
    private readonly MachineConfig _machine;

    public OperationArcGenerator(MachineConfig machine)
    {
        _machine = machine;
    }

    public (ModularPhaseTransform Transform, IReadOnlyList<OperationArc> Arcs) Generate(DetailConfig detail, IReadOnlyList<RequiredOperation> operations)
    {
        if (_machine.MaxPunches <= 0 || _machine.MaxPunches > 32)
            throw new ArgumentException("Nieprawidłowa liczba stempli maszyny.");

        if (_machine.EnableSerration && (_machine.SerrationMaxPunches <= 0 || _machine.SerrationMaxPunches >= _machine.MaxPunches))
            throw new ArgumentException("Nieprawidłowy podział stref narzędzia.");

        long periodTicks = PositionMath.ToTicks(detail.Length) + PositionMath.ToTicks(_machine.BladeWidth);
        long pitchTicks = PositionMath.ToTicks(_machine.Pitch);

        var transform = new ModularPhaseTransform(periodTicks, pitchTicks);
        var arcs = new List<OperationArc>(operations.Count);

        foreach (var operation in operations)
        {
            int firstPunch;
            int punchCount;

            if (operation.Kind == OperationKind.Serration)
            {
                if (!_machine.EnableSerration)
                    throw new InvalidOperationException("Seratacja jest wyłączona.");

                firstPunch = 0;
                punchCount = _machine.SerrationMaxPunches;
            }
            else
            {
                firstPunch = _machine.EnableSerration ? _machine.SerrationMaxPunches : 0;
                punchCount = _machine.MaxPunches - firstPunch;
            }

            long operationX = PositionMath.ToTicks(operation.PhysicalX);
            long firstPunchX = PositionMath.ToTicks(_machine.GetPhysicalPunchPosition(firstPunch));
            long rawDelta = checked(operationX + firstPunchX);

            long residue = transform.GetResidue(rawDelta);
            long startIndex = transform.ToIndex(rawDelta);
            long pointCount = Math.Min(punchCount, transform.RingSize);

            arcs.Add(new OperationArc(operation, residue, startIndex, pointCount, firstPunch, punchCount, rawDelta));
        }

        return (transform, arcs);
    }
}