"""Niezależna kontrola czterech archiwalnych CSV M2C. Python 3.10+, biblioteka standardowa.
Uruchomienie: python weryfikacja_m2c.py <katalog docs/benchmarks>
Program czyta archiwum. Nie uruchamia aplikacji C# i niczego nie zapisuje.
"""
import argparse
import csv
import hashlib
import json
from collections import Counter, defaultdict
from decimal import Decimal
from itertools import combinations
from math import ceil, gcd
from pathlib import Path

CSV_BLOBS = {
    ("Phase", "STD"): "d3f42f31c4888a7c2bd7bd4ea04cb25257a2f883",
    ("Phase", "SER"): "e68dabbd776167ebaa2813094c6958ea20645cd3",
    ("Hybrid", "STD"): "135d27d36cedc2b54afe4a81704e907996515190",
    ("Hybrid", "SER"): "a2a1523d53df55b6f494725f7a24b476da89b0c9",
}
KEY = ("Length", "MarginLeft", "MarginRight", "Pitch", "Type")


def check(ok, message):
    if not ok:
        raise ValueError(message)


def ticks(value):
    scaled = Decimal(str(value)) * 100
    check(scaled == int(scaled), f"Poza siatką: {value}")
    return int(scaled)


def integers(row, field):
    return [int(x) for x in row[field].split(",")]


def read_archive(folder, solver, mode):
    path, = folder.glob(f"{solver}Benchmark_{mode}_20261209*.csv")
    data = path.read_bytes()
    blob = hashlib.sha1(b"blob " + str(len(data)).encode() + b"\0" + data).hexdigest()
    check(blob == CSV_BLOBS[solver, mode], f"Inna wersja CSV: {path.name}")
    meta = json.loads(path.with_suffix(".csv.json").read_text(encoding="utf-8-sig"))
    machine = meta["MachineConfig"]
    expected = dict(ShearMin=1906, ShearMax=2790, BladeWidth=6, Pitch=33.3, MachineCenterIndex=15.5,
                    MaxPunches=32, SerrationPitch=11.1, SerrationWidth=7, SerrationMaxPunches=16,
                    SerrationToolOffsetX=5.55, MaxDisplacement=900, EnableSerration=(mode == "SER"))
    check(all(machine[k] == v for k, v in expected.items()), "Nieobsługiwany profil maszyny")
    check(meta["BuildConfiguration"] == "Debug" and meta["BenchmarkMode"] == solver, "Inne metadane")
    with path.open(encoding="utf-8-sig", newline="") as stream:
        reader = csv.DictReader(stream, delimiter=";")
        check(len(reader.fieldnames) == 39, "Inny schemat")
        rows = list(reader)
    indexed = {tuple(r[k] for k in KEY): r for r in rows}
    check(len(indexed) == len(rows) == 109, "Powtórzony lub brakujący przypadek")
    return indexed


def tool_x(punch, ser):
    return (2 * punch - 31) * 1665 + (555 if ser and punch < 16 else 0)


def geometry(key, ser):
    length, ml, mr, pitch = map(ticks, key[:4])
    period = length + 600
    std = list(range(length - ml, mr - 1, -pitch))[::-1]
    operations = [(0, x) for x in std]
    if ser:
        threshold = 1000 if key[4] == "P" else 2050
        # Idziemy od prawej krawędzi do lewej po siatce produktu.
        for x in range((std[0] - 555) % 1110, length + 1, 1110):
            if min(x, length - x) < 350:
                continue
            if x < std[0] and std[0] < threshold + (std[0] - 1 - x) // 1110 * 1110:
                continue
            if x > std[-1] and length - std[-1] < threshold + (x - std[-1] - 1) // 1110 * 1110:
                continue
            operations.append((1, x))
    assignments = defaultdict(dict)
    choices = []
    for op, (kind, x) in enumerate(operations):
        punches = range(16) if kind else range(16 if ser else 0, 32)
        possible = set()
        for punch in punches:
            phase = (x + tool_x(punch, ser)) % period
            check(punch not in assignments[phase], "Konflikt fizyczny w geometrii archiwum")
            assignments[phase][punch] = op
            possible.add(phase)
        choices.append(possible)
    return period, operations, assignments, choices


def can_cut(phase, period):
    return 190600 + (phase + 300 - 190600) % period <= 279000


def verify_witness(row, ser, period, operations, assignments):
    phases = integers(row, "PhaseTicks")
    k = int(row["Cycles"])
    check(phases == sorted(set(phases)) and len(phases) == k and all(0 <= f < period for f in phases), "Fazy")
    cut = integers(row, "CutPhaseTicks")
    knife = ticks(row["KnifePosition"])
    check(len(cut) == 1 and cut[0] in phases and 190600 <= knife <= 279000 and
          (cut[0] + 300 - knife) % period == 0, "Cięcie")
    gaps = [b - a for a, b in zip([phases[-1] - period] + phases[:-1], phases)]
    check(0 < min(gaps) <= max(gaps) <= 90000 and sum(gaps) == period, "Przesuw cykliczny")
    check((min(gaps), max(gaps)) == (ticks(row["MinDisplacement"]), ticks(row["MaxDisplacement"])), "Ekstrema")
    check((int(row["Operations"]), int(row["Candidates"]), int(row["PeriodTicks"])) ==
          (len(operations), len(assignments), period), "Rozmiar instancji")
    masks = [0] * k
    for kind, field in enumerate(("StandardLoads", "SerrationLoads")):
        loads = integers(row, field)
        check(len(loads) == k and min(loads) >= 0, "Liczby stempli na fazę")
        slots = [j for j, load in enumerate(loads) for _ in range(load)]
        ids = [op for op, (op_kind, _) in enumerate(operations) if kind == op_kind]
        check(len(slots) == len(ids), "Liczba miejsc dla operacji")
        # Każde miejsce należy do konkretnej fazy. Alternatywy stempli tej samej operacji
        # są równoważne dla tego skojarzenia, po sprawdzeniu braku konfliktów fizycznych.
        by_phase = [{op: punch for punch, op in assignments[f].items()} for f in phases]
        options = {op: [s for s, j in enumerate(slots) if op in by_phase[j]] for op in ids}
        owners = {}

        def place(op, visited):
            for slot in options[op]:
                if slot in visited:
                    continue
                visited.add(slot)
                if slot not in owners or place(owners[slot], visited):
                    owners[slot] = op
                    return True
            return False

        for op in sorted(ids, key=lambda x: len(options[x])):
            check(place(op, set()), "Brak skojarzenia dla obciążeń z CSV")
        for slot, op in owners.items():
            j = slots[slot]
            bit = 1 << by_phase[j][op]
            check(not (masks[j] & bit), "Podwójne użycie stempla")
            masks[j] |= bit
    actual = Counter((int(ser and p < 16), (f - tool_x(p, ser)) % period)
                     for f, m in zip(phases, masks) for p in range(32) if m & (1 << p))
    check(all(masks) and actual == Counter(operations), "Geometria z masek")


def arc_lower_bound(period, assignments, choices):
    # Jawna orbita fizycznych faz. Ta implementacja nie używa odwrotności modularnej.
    stride = 3330
    divisor = gcd(period, stride)
    ring = period // divisor
    groups = defaultdict(list)
    for s in choices:
        residues = {f % divisor for f in s}
        check(len(residues) == 1, "Operacja w wielu klasach")
        groups[residues.pop()].append(s)
    sum_free = 0
    cut_costs = []
    for residue, sets in groups.items():
        labels = {}
        phase = residue
        for index in range(ring):
            if phase in assignments:
                labels[phase] = index
            phase = (phase + stride) % period
        arcs = []
        for s in sets:
            indices = {labels[f] for f in s}
            if len(indices) == ring:
                start = 0
            else:
                start, = [i for i in indices if (i - 1) % ring not in indices]
            check(all((start + j) % ring in indices for j in range(len(indices))), "Luka w łuku")
            arcs.append((start, len(indices)))

        def count_with_point(z):
            intervals = []
            for start, count in arcs:
                a = (start - z) % ring
                if a and a + count <= ring:
                    intervals.append((a + count - 1, a))
            previous, result = -1, 1
            for b, a in sorted(intervals):
                if a > previous:
                    previous, result = b, result + 1
            return result

        free = min(count_with_point(labels[f]) for f in min(sets, key=len))
        sum_free += free
        cuts = [count_with_point(i) for f, i in labels.items() if can_cut(f, period)]
        if cuts:
            cut_costs.append(min(cuts) - free)
    return sum_free + min(cut_costs)


def component_bound(operations, choices, assignments, ser):
    unseen = set(range(len(operations)))
    total = 0
    while unseen:
        group = {unseen.pop()}
        frontier = list(group)
        seen_phases = set()
        while frontier:
            op = frontier.pop()
            for f in choices[op] - seen_phases:
                seen_phases.add(f)
                neighbors = set(assignments[f].values()) & unseen
                unseen -= neighbors
                group.update(neighbors)
                frontier.extend(neighbors)
        ns = sum(operations[i][0] for i in group)
        nd = len(group) - ns
        total += max(ceil(nd / (16 if ser else 32)), ceil(ns / 16), ceil(len(group) / 32))
    return total


def exclude_three(period, operations, assignments):
    full = (1 << len(operations)) - 1
    covers = {f: sum(1 << op for op in set(d.values())) for f, d in assignments.items()}
    cuts = {f for f in covers if can_cut(f, period)}
    counters = [0, 0, 0, 0]
    for a, b, c in combinations(sorted(covers), 3):
        counters[0] += 1
        if covers[a] | covers[b] | covers[c] != full:
            continue
        counters[1] += 1
        if not (a in cuts or b in cuts or c in cuts):
            continue
        counters[2] += 1
        if max(b - a, c - b, period + a - c) <= 90000:
            counters[3] += 1
    check(counters[-1] == 0, "Istnieje trójka wymagająca dalszej analizy")
    return counters


def summarize(rows, label):
    def total(field):
        return sum(Decimal(r[field]) for r in rows)

    times = sorted(Decimal(r["TotalSeconds"]) * 1000 for r in rows)
    quantiles = [times[ceil(len(times) * q / 100) - 1] for q in (50, 95, 99, 100)]
    print(label, "N =", len(times), "K =", total("Cycles"), "plan [s] =", total("PlanningSeconds"),
          "łącznie [s] =", total("TotalSeconds"), "P50/P95/P99/max [ms] =", *quantiles)
    print("  Flagi:", dict(Counter((r["P0OK"], r["P1OK"], r["ReferenceFallbackUsed"]) for r in rows)))


def main(folder):
    for mode in ("STD", "SER"):
        ser = mode == "SER"
        hybrid = read_archive(folder, "Hybrid", mode)
        phase = read_archive(folder, "Phase", mode)
        check(hybrid.keys() == phase.keys(), "Różne instancje")
        summarize(phase.values(), "Phase " + mode)
        summarize(hybrid.values(), "Hybrid " + mode)
        counts = Counter()
        for key, row in hybrid.items():
            try:
                period, ops, assignments, choices = geometry(key, ser)
                k = int(row["Cycles"])
                check(k == int(phase[key]["Cycles"]), "Różne K")
                for result in (row, phase[key]):
                    verify_witness(result, ser, period, ops, assignments)
                arc = arc_lower_bound(period, assignments, choices)
                lower = max(arc, component_bound(ops, choices, assignments, ser), ceil(period / 90000))
                check((arc, lower) == (int(row["ArcMinimumCycles"]), int(row["TheoreticalMinimumCycles"])), "Granice")
                check(lower <= k, "Sprzeczne granice")
                counts["ArcSolutionUsed"] += row["ArcSolutionUsed"] == "True"
                counts["LB_arc=K"] += arc == k
                if lower == k:
                    counts["LB=K"] += 1
                else:
                    check(lower == 3 and k == 4, "Przypadek poza zakresem enumeracji")
                    print("  Trójki", key, exclude_three(period, ops, assignments))
                    counts["enumeracja"] += 1
            except Exception as error:
                raise RuntimeError(f"{mode}, przypadek {key}") from error
        print("  Dowody i ścieżki:", dict(counts))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("benchmarks", type=Path, help="Katalog z CSV i JSON M2C")
    main(parser.parse_args().benchmarks)
