using System;
using System.Collections.Generic;
using System.Text;
using System.Linq; // Wymagane dla metody ToList(), First(), Last()

namespace Z25023_Mostostal_Cięcie.Core;

/// <summary>
/// Serce matematyczne symulatora prasy wykrawającej (Tłocznika Postępowego).
/// Odpowiada za transformacje układów współrzędnych, grupowanie narzędzi (Load Balancing),
/// obliczanie przeplotów (Interleaving) oraz synchronizację cięcia w locie (Flying Shear).
/// </summary>
public class ProductionLogic
{
    private readonly MachineConfig _machine;

    public ProductionLogic(MachineConfig machineConfig)
    {
        _machine = machineConfig;
    }

    /// <summary>
    /// Generuje i waliduje klasyczną recepturę produkcyjną dla WPF i PLC.
    /// Okres rozpoczyna się po poprzednim cięciu i kończy taktem z cięciem.
    /// </summary>
    public (List<SimulationStep> AllSteps, List<SimulationStep> PeriodSteps) GenerateProductionRecipe(DetailConfig detail)
    {
        double knifePosition = CalculateOptimalKnifePosition(detail, out int optimalChunks);
        var allSteps = GenerateProductionSteps(detail, 4, knifePosition, optimalChunks, optimizePackages: true);

        if (allSteps.Count == 0)
            throw new InvalidOperationException("Brak wygenerowanych taktów produkcyjnych.");

        var validator = new ProductionValidator(_machine);
        var cutIndices = Enumerable.Range(0, allSteps.Count).Where(i => allSteps[i].IsCutActive).ToList();

        List<string> Validate(List<SimulationStep> steps)
        {
            var errors = validator.ValidatePeriod(detail, steps);
            errors.AddRange(validator.ValidateDisplacements(detail, steps));
            errors.AddRange(validator.ValidateKnife(detail, steps));

            if (steps.Count == 0 || !steps[^1].IsCutActive)
                errors.Add("Ostatni takt okresu musi zawierać cięcie.");

            return errors;
        }

        // 1. Zachowanie dotychczasowych poprawnych receptur.
        var periodIndices = Enumerable.Range(0, Math.Max(0, cutIndices.Count - 1)).OrderBy(i => Math.Abs(i - 1));

        foreach (int i in periodIndices)
        {
            int start = cutIndices[i] + 1;
            int end = cutIndices[i + 1];

            var periodSteps = allSteps.GetRange(start, end - start + 1);

            if (Validate(periodSteps).Count == 0)
                return (allSteps, periodSteps);
        }

        // 2. Rekonstrukcja kompletnego okresu według faz produkcyjnych.
        long periodTicks = PositionMath.ToTicks(detail.Length) + PositionMath.ToTicks(_machine.BladeWidth);
        long knifeTicks = PositionMath.ToTicks(allSteps[0].CutTargetX);
        long cutAnchor = knifeTicks - PositionMath.ToTicks(_machine.BladeWidth / 2.0);

        var groups = allSteps.GroupBy(step =>
        {
            long phase = PositionMath.PositiveModulo(PositionMath.ToTicks(step.Delta) - cutAnchor, periodTicks);
            return phase == 0 ? periodTicks : phase;
        }).OrderBy(g => g.Key).ToList();

        if (groups[^1].Key != periodTicks || !groups[^1].Any(s => s.IsCutActive))
            throw new InvalidOperationException("Brak prawidłowej fazy cięcia w harmonogramie.");

        var reconstructed = new List<SimulationStep>();
        uint serrationMask = GetSerrationZoneMask();
        long previousPhase = 0;

        foreach (var group in groups)
        {
            uint mask = 0;

            foreach (var step in group)
                mask |= step.PunchesMask;

            long delta = cutAnchor + group.Key;
            long displacement = group.Key - previousPhase;

            long front = group.Min(s => PositionMath.ToTicks(s.FrontPosition) + delta - PositionMath.ToTicks(s.Delta));

            bool isCut = group.Key == periodTicks;
            bool hasStd = (mask & ~serrationMask) != 0;
            bool hasSer = (mask & serrationMask) != 0;

            string info = hasStd && hasSer ? "PUNCH + SERRATION" : hasSer ? "SERRATION" : "PUNCH";

            if (isCut)
                info += " & SYNC CUT";

            reconstructed.Add(new SimulationStep(
                reconstructed.Count + 1,
                PositionMath.ToMillimeters(delta),
                PositionMath.ToMillimeters(displacement),
                PositionMath.ToMillimeters(front),
                mask,
                isCut,
                PositionMath.ToMillimeters(knifeTicks),
                info));

            previousPhase = group.Key;
        }

        // 3. Obowiązkowa walidacja zrekonstruowanej receptury.
        var finalErrors = Validate(reconstructed);

        if (finalErrors.Count > 0)
            throw new InvalidOperationException("Błąd rekonstrukcji okresu:\n" + string.Join("\n", finalErrors));

        return (allSteps, reconstructed);
    }

    /// <summary>
    /// TRANSFORMACJA WSPÓŁRZĘDNYCH: Oblicza absolutną pozycję czoła detalu w nieskończonym strumieniu materiału.
    /// 
    /// Matematyka:
    /// Materiał to ciągła taśma. Każdy wycięty detal zostawia w materiale "rzaz" (szczelinę) o grubości noża (W_noża).
    /// Wzór na pozycję czoła n-tego detalu: X_front(n) = n * (L_detalu + W_noża)
    /// </summary>
    /// <param name="detailIndex">Indeks detalu w partii (0 dla D1, 1 dla D2, itd.)</param>
    public double GetAbsoluteFrontPosition(int detailIndex, DetailConfig detail)
    {
        return detailIndex * (detail.Length + _machine.BladeWidth);
    }

    private void EnsureLegacyLayoutSupported()
    {
        if (_machine.EnableSerration && _machine.ToolLayout != SerrationModuleLayout.SerSerStdStd)
            throw new NotSupportedException("Dotychczasowy generator pakietów nie obsługuje wybranego układu modułów.");
    }

    /// <summary>
    /// GENERATOR MASKI BITOWEJ (PLC): Tłumaczy tablicę dziesiętnych indeksów narzędzi na format 32-bitowy.
    /// Standard stosowany w przemyśle do szybkiej komunikacji ze sterownikiem PLC (np. Siemens SCL).
    /// </summary>
    public uint GeneratePunchMask(IEnumerable<int> activePunches)
    {
        uint mask = 0;
        foreach (var punchIndex in activePunches)
        {
            if (punchIndex >= 0 && punchIndex < _machine.MaxPunches)
            {
                mask |= (1u << punchIndex); // Operacja bitowa OR z przesunięciem (Shift Left)
            }
            else
            {
                throw new ArgumentOutOfRangeException(nameof(punchIndex), $"Indeks stempla {punchIndex} poza zakresem maszyny!");
            }
        }
        return mask;
    }

    /// <summary>
    /// Zwraca maskę bitową wszystkich stempli strefy seratacji.
    /// Przy wyłączonej seratacji zwraca 0.
    /// </summary>
    public uint GetSerrationZoneMask()
    {
        return _machine.GetSerrationZoneMask();
    }

    /// <summary>
    /// BALANSER OBCIĄŻENIA (LOAD BALANCER): Dzieli całkowitą liczbę otworów na pakiety uderzeń.
    /// Zapobiega powstawaniu pakietów resztkowych (np. uderzeń 1-stemplowych), dążąc do równomiernego zużycia narzędzi.
    /// 
    /// Matematyka:
    /// N_chunks = Wymuszona Ilość LUB Ceil(TotalHoles / MaxPunches)
    /// Rozmiar bazowy: BaseSize = Floor(TotalHoles / N_chunks)
    /// Reszta z dzielenia: Remainder = TotalHoles MOD N_chunks (rozdzielana po +1 do pierwszych paczek).
    /// </summary>
    public List<int> CalculateBalancedChunks(int totalHoles, int availablePunches, int forcedChunks = 0)
    {
        if (totalHoles <= 0) return new List<int>();
        // przykład 23 / 10 = 2.3 → Ceil → 3 pakiety
        // Jeśli 'forcedChunks' jest podane i większe od zera, użyj go zamiast wyliczonej liczby pakietów.
        int numberOfChunks = forcedChunks > 0 ? forcedChunks : (int)Math.Ceiling((double)totalHoles / availablePunches);
        if (numberOfChunks <= 0) numberOfChunks = 1;
        if (numberOfChunks > totalHoles) numberOfChunks = totalHoles;

        //Ile otworów w każdym pakiecie: 23 otwory, 3 pakiety → BaseSize = 7, Remainder = 2 → Pakiety: [8, 8, 7]
        int baseSize = totalHoles / numberOfChunks;
        int remainder = totalHoles % numberOfChunks;
        var chunks = new List<int>(numberOfChunks);
        for (int i = 0; i < numberOfChunks; i++) chunks.Add(baseSize + (i < remainder ? 1 : 0));
        return chunks;
    }

    /// <summary>
    /// Wyznacza pozycje otworów standardowych na detalu.
    /// Lewy margines jest stały, a prawy przejmuje resztę podziałki.
    /// Obliczenia wykonywane są w jednostkach 0,01 mm.
    /// </summary>
    public List<double> CalculateHolePositions(DetailConfig detail)
    {
        var positions = new List<double>();

        long length = PositionMath.ToTicks(detail.Length);
        long marginLeft = PositionMath.ToTicks(detail.MarginLeft);
        long marginRight = PositionMath.ToTicks(detail.MarginRight);

        long availableLength = length - marginRight - marginLeft;

        if (availableLength < 0) return positions;

        long pitch = PositionMath.ToTicks(detail.HolePitch);

        if (pitch <= 0) throw new ArgumentException("Skok otworów musi być większy od zera.");

        long numberOfIntervals = availableLength / pitch;
        long numberOfHoles = numberOfIntervals + 1;

        // Prawy margines przejmuje całą resztę podziałki.
        long actualMarginRight = length - marginLeft - numberOfIntervals * pitch;

        for (long i = 0; i < numberOfHoles; i++)
        {
            positions.Add(PositionMath.ToMillimeters(actualMarginRight + i * pitch));
        }

        return positions;
    }

    /// <summary>
    /// SILNIK GŁÓWNY (UNIFIED PIPELINE): Synchronizuje uderzenia w przestrzeni.
    /// Rozwiązuje problem Tłocznika Postępowego: Seratacja (narzędzia lewe) musi zgrać się
    /// z Otworowaniem (narzędzia prawe) na ciągłym strumieniu materiału.
    /// </summary>
    public List<SimulationStep> GenerateProductionSteps(DetailConfig detail, int detailCount, double optimalKnifeX, int forcedChunks, bool optimizePackages = false)
    {
        EnsureLegacyLayoutSupported();
        List<PunchPass>? selectedStandardPasses = null;
        List<PunchPass>? selectedSerrationPasses = null;

        var allGlobalPasses = new List<(PunchPass Pass, double AbsoluteFrontX)>();

        // 6A: Generowanie "surowych" map uderzeń (Passes) dla całej zleconej partii.
        for (int d = 0; d < detailCount; d++)
        {
            double absoluteDetailFrontX = GetAbsoluteFrontPosition(d, detail);
            List<double> standardHoles = CalculateHolePositions(detail);

            if (_machine.EnableSerration)
            {
                var serrationPasses = new List<PunchPass>();
                var standardPasses = new List<PunchPass>();

                // STREFA 1: SERATACJA (Indeksy dynamiczne pobrane z pliku konfiguracyjnego)
                List<double> serrationHoles = CalculateSerrationPositions(detail, standardHoles);
                int effSerration = GetEffectiveMaxPunches(_machine.SerrationPitch, _machine.SerrationMaxPunches);

                List<int> serrChunkSizes = CalculateBalancedChunks(serrationHoles.Count, effSerration, 0);
                int sHoleIndex = 0;
                foreach (int chunkSize in serrChunkSizes)
                {
                    // Elastyczny zakres: od 0 do (SerrationMaxPunches - 1)
                    var passes = CalculatePassesForChunk(serrationHoles.GetRange(sHoleIndex, chunkSize), _machine.SerrationPitch, 0, _machine.SerrationMaxPunches - 1);
                    serrationPasses.AddRange(passes);
                    sHoleIndex += chunkSize;
                }

                // STREFA 2: STANDARD
                int availableStandardPunches = _machine.MaxPunches - _machine.SerrationMaxPunches;
                int effStandard = GetEffectiveMaxPunches(detail.HolePitch, availableStandardPunches);

                List<int> stdChunkSizes = CalculateBalancedChunks(standardHoles.Count, effStandard, forcedChunks);
                int stdHoleIndex = 0;
                foreach (int chunkSize in stdChunkSizes)
                {
                    // Elastyczny zakres: od SerrationMaxPunches do (MaxPunches - 1)
                    var passes = CalculatePassesForChunk(standardHoles.GetRange(stdHoleIndex, chunkSize), detail.HolePitch, _machine.SerrationMaxPunches, _machine.MaxPunches - 1);
                    standardPasses.AddRange(passes);
                    stdHoleIndex += chunkSize;
                }

                if (optimizePackages)
                {
                    if (d == 0)
                    {
                        TryOptimizePasses(standardPasses, serrationPasses, detail, ref optimalKnifeX);

                        selectedStandardPasses = standardPasses;
                        selectedSerrationPasses = serrationPasses;
                    }
                    else
                    {
                        standardPasses = selectedStandardPasses!;
                        serrationPasses = selectedSerrationPasses!;
                    }
                }

                // Przekazanie wykrawania do globalnego harmonogramu.
                foreach (var pass in standardPasses)
                {
                    allGlobalPasses.Add((pass, absoluteDetailFrontX));
                }

                // Przekazanie seratacji do globalnego harmonogramu.
                foreach (var pass in serrationPasses)
                {
                    allGlobalPasses.Add((pass, absoluteDetailFrontX));
                }
            }
            else
            {
                // TRYB KLASYCZNY: Cała maszyna (Indeksy 0 - 31) działa nad standardowymi otworami.
                int effStandard = GetEffectiveMaxPunches(detail.HolePitch, _machine.MaxPunches);
                List<int> stdChunkSizes = CalculateBalancedChunks(standardHoles.Count, effStandard, forcedChunks);
                int stdHoleIndex = 0;
                foreach (int chunkSize in stdChunkSizes)
                {
                    var passes = CalculatePassesForChunk(standardHoles.GetRange(stdHoleIndex, chunkSize), detail.HolePitch, 0, _machine.MaxPunches - 1);
                    foreach (var p in passes) allGlobalPasses.Add((p, absoluteDetailFrontX));
                    stdHoleIndex += chunkSize;
                }
            }

            // Kontrola pełnego okresu produkcyjnego przed generowaniem taktów.
            if (d == 0)
            {
                long periodTicks = PositionMath.ToTicks(detail.Length) + PositionMath.ToTicks(_machine.BladeWidth);

                var phases = allGlobalPasses.Select(item => PositionMath.ToTicks(
                    CalculateMachineDelta(0, item.Pass.ReferenceHoleX, item.Pass.ReferencePunchIndex)));

                if (!HasValidCyclicDisplacements(phases, periodTicks))
                    throw new InvalidOperationException("Nie znaleziono harmonogramu spełniającego ograniczenie maksymalnego przesuwu materiału.");
            }
        }

        // 6B: KRYTYCZNE SORTOWANIE GLOBALNE (Zabezpieczenie przed cofaniem maszyny)
        // Matematyka: Grupowanie po absolutnej pozycji maszyny: Math.Round(Δ_maszyny, 2).
        // Rozwiązuje problem wyprzedzania się kroków z różnych stref i detali.
        var groupedPasses = allGlobalPasses
            .GroupBy(item => Math.Round(CalculateMachineDelta(item.AbsoluteFrontX, item.Pass.ReferenceHoleX, item.Pass.ReferencePunchIndex), 2))
            .OrderBy(g => g.Key)
            .ToList();

        var steps = new List<SimulationStep>();
        double lastAbsoluteDelta = 0;
        int currentStep = 1;
        double detailTotalLength = detail.Length + _machine.BladeWidth;

        // 6C: Kompresja zgrupowanych uderzeń w konkretne ramki (Steps) dla sterownika PLC
        uint serrationZoneMask = GetSerrationZoneMask();
        foreach (var group in groupedPasses)
        {
            uint combinedMask = 0;
            bool isMicrostep = true;
            double currentMaterialDelta = group.Key;

            // Jeśli uderzenie seratacji i standardowe zgrało się idealnie w tym samym mikrokroku, złącz maski bitowe
            foreach (var item in group)
            {
                combinedMask |= GeneratePunchMask(item.Pass.ActivePunchIndices);
                if (!item.Pass.IsMicrostep) isMicrostep = false;
            }

            double stepDisplacement = currentMaterialDelta - lastAbsoluteDelta;
            if (currentStep == 1) stepDisplacement = 0.0; // Rozruch maszyny
            lastAbsoluteDelta = currentMaterialDelta;

            // Weryfikacja synchronizacji noża (cięcie z odrzutem/rzazem)
            bool isCutActive = false;
            if (!isMicrostep)
            {
                double absoluteMaterialUnderKnife = currentMaterialDelta - optimalKnifeX;
                double shifted = absoluteMaterialUnderKnife + (_machine.BladeWidth / 2.0);

                // Modulo cięcia: najbliższa wielokrotność długości całkowitej detalu.
                double multiple = Math.Round(shifted / detailTotalLength);
                double nearestKerfShifted = multiple * detailTotalLength;

                if (Math.Abs(shifted - nearestKerfShifted) < 0.1) isCutActive = true;
            }

            // Rozpoznawanie aktywnych stref narzędzia
            bool hasSerration = (combinedMask & serrationZoneMask) != 0;

            bool hasStandard = (combinedMask & ~serrationZoneMask) != 0;

            // Określenie rodzaju wykonywanej operacji
            string info;

            if (hasStandard && hasSerration)
            {
                info = "PUNCH + SERRATION";
            }
            else if (hasSerration)
            {
                info = "SERRATION";
            }
            else
            {
                info = "PUNCH";
            }

            if (isMicrostep)
            {
                info = "MULTISTEP " + info;
            }

            if (isCutActive)
            {
                info += " & SYNC CUT";
            }

            steps.Add(new SimulationStep(
                StepNumber: currentStep++,
                Delta: currentMaterialDelta,
                StepDisplacement: stepDisplacement,
                FrontPosition: group.First().AbsoluteFrontX,
                PunchesMask: combinedMask,
                IsCutActive: isCutActive,
                CutTargetX: optimalKnifeX,
                Info: info
            ));
        }

        return steps;
    }

    private double? FindKnifeForPhases(List<long> cutPhases, long periodTicks, double originalKnifeX)
    {
        long halfBlade = PositionMath.ToTicks(_machine.BladeWidth / 2.0);

        long shearMin = PositionMath.ToTicks(_machine.ShearMin);

        long shearMax = PositionMath.ToTicks(_machine.ShearMax);

        long originalKnife = PositionMath.ToTicks(originalKnifeX);

        long originalPhase = PositionMath.PositiveModulo(originalKnife - halfBlade, periodTicks);

        // Preferujemy zachowanie dotychczasowej
        // pozycji gilotyny, jeśli jest to możliwe.
        if (originalKnife >= shearMin && originalKnife <= shearMax && cutPhases.Contains(originalPhase))
        {
            return originalKnifeX;
        }

        // Szukamy nowej pozycji gilotyny.
        foreach (long phase in cutPhases)
        {
            long knife = shearMin + PositionMath.PositiveModulo(phase + halfBlade - shearMin, periodTicks);

            if (knife <= shearMax)
            {
                return PositionMath.ToMillimeters(knife);
            }
        }

        return null;
    }


    /// <summary>
    /// [7] KINEMATYKA MASZYNY (WYZNACZANIE DELTY): Równanie transformacji osi.
    /// 
    /// Matematyka:
    /// Układ maszyny zakłada punkt 0.0 na IDEALNYM ŚRODKU (indeks 15.5).
    /// Oś współrzędnych stempla względem zera: X_masz_stempla = (Indeks - 15.5) * Skok_Maszyny
    /// Współrzędna absolutna otworu w materiale: X_abs_otworu = X_front + X_otworu_w_detalu.
    /// Aby stempel trafił w otwór, czoło materiału (Δ_maszyny) musi zostać wciągnięte na pozycję:
    /// Δ_maszyny = X_abs_otworu + X_masz_stempla
    /// </summary>
    private double CalculateMachineDelta(double absoluteDetailFrontX, double holeXOnDetail, int punchIndex)
    {
        return absoluteDetailFrontX + holeXOnDetail + _machine.GetPhysicalPunchPosition(punchIndex);
    }

    private record PunchPass(List<int> ActivePunchIndices, double ReferenceHoleX, int ReferencePunchIndex, bool IsMicrostep);
    private record PassPlacement(PunchPass Pass, int Shift, long PhaseTicks, uint Mask);
    private record PassConnection(int StandardIndex, int SerrationIndex, PassPlacement Standard, PassPlacement Serration);

    /// <summary>
    /// Generuje wszystkie dopuszczalne położenia całego pakietu w obrębie jego strefy. Nie zmienia geometrii wykonywanych otworów.
    /// </summary>
    private List<PassPlacement> GeneratePassPlacements(PunchPass pass, int minPunch, int maxPunch, DetailConfig detail)
    {
        var placements = new List<PassPlacement>();

        if (pass.ActivePunchIndices.Count == 0)
            return placements;

        long periodTicks = PositionMath.ToTicks(detail.Length) + PositionMath.ToTicks(_machine.BladeWidth);

        int currentMin = pass.ActivePunchIndices.Min();
        int currentMax = pass.ActivePunchIndices.Max();

        int minShift = minPunch - currentMin;
        int maxShift = maxPunch - currentMax;

        for (int shift = minShift; shift <= maxShift; shift++)
        {
            // Przesuwamy wszystkie stemple pakietu.
            var shiftedIndices = pass.ActivePunchIndices.Select(i => i + shift).ToList();

            var shiftedPass = new PunchPass(
                ActivePunchIndices: shiftedIndices,
                ReferenceHoleX: pass.ReferenceHoleX,
                ReferencePunchIndex: pass.ReferencePunchIndex + shift,
                IsMicrostep: pass.IsMicrostep);

            // Wyznaczamy nową pozycję materiału.
            double delta = CalculateMachineDelta(0, shiftedPass.ReferenceHoleX, shiftedPass.ReferencePunchIndex);

            long deltaTicks = PositionMath.ToTicks(delta);

            long phaseTicks = PositionMath.PositiveModulo(deltaTicks, periodTicks);

            placements.Add(new PassPlacement(
                Pass: shiftedPass,
                Shift: shift,
                PhaseTicks: phaseTicks,
                Mask: GeneratePunchMask(shiftedIndices)));
        }

        return placements;
    }

    /// <summary>
    /// Wyszukuje wszystkie możliwe połączenia całych pakietów wykrawania i seratacji.
    /// </summary>
    private List<PassConnection> FindPassConnections(List<PunchPass> standardPasses, List<PunchPass> serrationPasses, DetailConfig detail)
    {
        var connections = new List<PassConnection>();

        var standardPlacements = standardPasses.Select(pass => GeneratePassPlacements(pass, _machine.SerrationMaxPunches, _machine.MaxPunches - 1, detail)).ToList();

        var serrationPlacements = serrationPasses.Select(pass => GeneratePassPlacements(pass, 0, _machine.SerrationMaxPunches - 1, detail)).ToList();

        for (int i = 0; i < standardPlacements.Count; i++)
        {
            for (int j = 0; j < serrationPlacements.Count; j++)
            {
                foreach (var standard in standardPlacements[i])
                {
                    foreach (var serration in serrationPlacements[j])
                    {
                        if (standard.PhaseTicks != serration.PhaseTicks)
                        {
                            continue;
                        }

                        if ((standard.Mask & serration.Mask) != 0)
                        {
                            continue;
                        }

                        connections.Add(new PassConnection(
                            StandardIndex: i,
                            SerrationIndex: j,
                            Standard: standard,
                            Serration: serration));
                    }
                }
            }
        }

        return connections;
    }

    /// <summary>
    /// Wybiera maksymalną liczbę niezależnych
    /// połączeń pakietów standardowych i seratacji.
    /// </summary>
    private List<PassConnection> SelectBestConnections(List<PassConnection> connections, int standardCount, int serrationCount)
    {
        // Lista możliwych połączeń każdego pakietu STD.
        var adjacency = connections.GroupBy(c => c.StandardIndex).ToDictionary(g => g.Key, g => g.OrderBy(c => Math.Abs(c.Standard.Shift) + Math.Abs(c.Serration.Shift)).ToList());

        // Każdy pakiet seratacji może mieć maksymalnie jednego partnera.
        var matchedSerration = new PassConnection?[serrationCount];

        bool TryMatch(int standardIndex, bool[] visited)
        {
            if (!adjacency.TryGetValue(standardIndex, out var candidates))
            {
                return false;
            }

            foreach (var connection in candidates)
            {
                int serrationIndex = connection.SerrationIndex;

                if (visited[serrationIndex])
                    continue;

                visited[serrationIndex] = true;

                var previous = matchedSerration[serrationIndex];

                // Pakiet SER jest wolny lub możemy znaleźć inne połączenie dla jego dotychczasowego partnera.
                if (previous == null || TryMatch(previous.StandardIndex, visited))
                {
                    matchedSerration[serrationIndex] = connection;

                    return true;
                }
            }

            return false;
        }

        // Szukamy połączenia dla każdego pakietu STD.
        for (int i = 0; i < standardCount; i++)
        {
            var visited = new bool[serrationCount];

            TryMatch(i, visited);
        }

        return matchedSerration.OfType<PassConnection>().OrderBy(c => c.StandardIndex).ToList();
    }

    private bool TryOptimizePasses(List<PunchPass> standardPasses, List<PunchPass> serrationPasses, DetailConfig detail, ref double knifeX)
    {
        var connections = FindPassConnections(standardPasses, serrationPasses, detail);

        var selected = SelectBestConnections(connections, standardPasses.Count, serrationPasses.Count);

        if (selected.Count == 0)
            return false;

        long periodTicks = PositionMath.ToTicks(detail.Length) + PositionMath.ToTicks(_machine.BladeWidth);

        long GetPhase(PunchPass pass)
        {
            double delta = CalculateMachineDelta(0, pass.ReferenceHoleX, pass.ReferencePunchIndex);

            return PositionMath.PositiveModulo(PositionMath.ToTicks(delta), periodTicks);
        }

        // Rzeczywista liczba taktów bazowych.
        int originalCycles = standardPasses.Concat(serrationPasses).Select(GetPhase).Distinct().Count();

        // Pracujemy na kopiach list.
        var newStandard = standardPasses.ToList();
        var newSerration = serrationPasses.ToList();

        foreach (var connection in selected)
        {
            newStandard[connection.StandardIndex] = connection.Standard.Pass;

            newSerration[connection.SerrationIndex] = connection.Serration.Pass;
        }

        // Grupujemy wszystkie pakiety według fazy.
        var groups = newStandard.Concat(newSerration).GroupBy(GetPhase).OrderBy(g => g.Key).ToList();

        // Optymalizacja musi rzeczywiście zmniejszyć liczbę taktów.
        if (groups.Count >= originalCycles)
            return false;

        // Optymalizacja nie może naruszać maksymalnego przesuwu materiału.
        if (!HasValidCyclicDisplacements(groups.Select(g => g.Key), periodTicks))
            return false;

        // Sprawdzenie konfliktów masek stempli.
        foreach (var group in groups)
        {
            uint combinedMask = 0;

            foreach (var pass in group)
            {
                uint mask = GeneratePunchMask(pass.ActivePunchIndices);

                if ((combinedMask & mask) != 0)
                    return false;

                combinedMask |= mask;
            }
        }

        // Zachowujemy dotychczasową zasadę: cięcie nie może odbywać się w takcie składającym się wyłącznie z mikrokroków.
        var cutPhases = groups.Where(g => g.Any(p => !p.IsMicrostep)).Select(g => g.Key).ToList();

        double? newKnifeX = FindKnifeForPhases(cutPhases,periodTicks,knifeX);

        if (!newKnifeX.HasValue)
            return false;

        // Kontrola, czy dotychczasowa tolerancja synchronizacji nie spowoduje kilku cięć.
        long cutPhase = PositionMath.PositiveModulo(PositionMath.ToTicks(newKnifeX.Value) - PositionMath.ToTicks(_machine.BladeWidth / 2.0), periodTicks);

        foreach (long phase in cutPhases)
        {
            if (phase == cutPhase)
                continue;

            long distance = Math.Abs(phase - cutPhase);

            distance = Math.Min(distance, periodTicks - distance);

            if (distance <= 10)
                return false;
        }

        // Dopiero teraz zatwierdzamy zmiany.
        standardPasses.Clear();
        standardPasses.AddRange(newStandard);

        serrationPasses.Clear();
        serrationPasses.AddRange(newSerration);

        knifeX = newKnifeX.Value;

        System.Diagnostics.Debug.WriteLine($"OPTYMALIZACJA: {originalCycles} -> {groups.Count} taktów | Gilotyna: {knifeX:F2} mm");

        return true;
    }

    /// <summary>
    /// [8] ALGORYTM PRZEPLOTU (INTERLEAVING): Mapowanie fizycznych otworów na uderzenia matrycy.
    /// Posiada Dynamiczny Ogranicznik Kinematyczny zapobiegający ruchom w tył prasy.
    /// 
    /// Matematyka Ogranicznika:
    /// Jeśli proporcja narzędzi wynosi 'ratio', to minimalny stempel dla kolejnego przeplotu (p),
    /// gwarantujący dodatni posuw maszyny, określa wzór: minRequired = Ceil(HighestPunch(p-1) - ratio).
    /// </summary>
    private List<PunchPass> CalculatePassesForChunk(List<double> chunkHoles, double holePitch, int minPunch, int maxPunch)
    {
        var passes = new List<PunchPass>();
        double ratio = holePitch / _machine.Pitch;
        int availablePunches = maxPunch - minPunch + 1;
        double subsetCenterIndex = minPunch + (availablePunches - 1) / 2.0;

        if (FindRationalRatio(ratio, out int A, out int B))
        {
            if (A == 0) A = 1;
            var subHolesList = new List<List<double>>();
            var idealHighest = new int[B];

            // A: Generowanie idealnych przeplotów (każdy uderza możliwie najbliżej środka strefy)
            for (int p = 0; p < B; p++)
            {
                var subHoles = new List<double>();
                for (int i = p; i < chunkHoles.Count; i += B) subHoles.Add(chunkHoles[i]);
                subHolesList.Add(subHoles);

                if (subHoles.Count > 0)
                {
                    int span = (subHoles.Count - 1) * A;
                    // Centrowanie wokół lokalnego środka podzespołu (np. między indeksem 16 a 31 = 23.5)
                    idealHighest[p] = (int)Math.Max(minPunch, Math.Round(subsetCenterIndex + (span / 2.0), MidpointRounding.AwayFromZero));
                    if (idealHighest[p] > maxPunch) idealHighest[p] = maxPunch;
                }
            }

            var actualHighest = new int[B];
            if (subHolesList[0].Count > 0)
            {
                // Pierwszy przeplot uderza bezkarnie w cel (Ideal)
                actualHighest[0] = idealHighest[0];
                passes.Add(CreatePass(subHolesList[0], A, actualHighest[0]));

                // Kolejne przeploty muszą negocjować z Fizyką (Zakaz Cofania)
                for (int p = 1; p < B; p++)
                {
                    if (subHolesList[p].Count > 0)
                    {
                        int minRequired = (int)Math.Ceiling(actualHighest[p - 1] - ratio);
                        actualHighest[p] = Math.Max(idealHighest[p], minRequired); // Negocjacja: co większe (ideał vs twarda fizyka)
                        if (actualHighest[p] > maxPunch) actualHighest[p] = maxPunch;
                        passes.Add(CreatePass(subHolesList[p], A, actualHighest[p]));
                    }
                }
            }
        }
        else
        {
            // Tryb awaryjny mikrokroku (Fallback): Niezidentyfikowany skok. 
            // Maszyna bije jednym centralnym stęplem (krok 1 narzędzia) i przesuwa materiał powoli.
            int centerPunch = (int)Math.Floor(subsetCenterIndex);
            for (int i = 0; i < chunkHoles.Count; i++)
            {
                passes.Add(new PunchPass(new List<int> { centerPunch }, chunkHoles[i], centerPunch, true));
            }
        }
        return passes;
    }

    /// <summary>
    /// Metoda pomocnicza tworząca gotowy zestaw indeksów bitowych dla danego kroku przeplotu.
    /// </summary>
    private PunchPass CreatePass(List<double> holes, int punchStride, int highestPunch)
    {
        var indices = new List<int>();
        for (int i = 0; i < holes.Count; i++)
        {
            indices.Add(highestPunch - i * punchStride); // Indeksy spadają: Prawa strona -> Lewa strona
        }
        return new PunchPass(indices, holes[0], highestPunch, false);
    }

    /// <summary>
    /// PREKALKULATOR GILOTYNY (PREDICTIVE SHEAR): Symuluje ruch maszyny i wylicza dokładny X dla nożyc.
    /// 
    /// Matematyka:
    /// Gilotyna nie może zatrzymywać materiału (strata czasu). Musi zgrywać się z otworowaniem.
    /// Cel Noża (CutTarget) to środek rzazu na granicy detali: X_rzazu = L_detalu + W_noża / 2.
    /// Poszukujemy takiego podziału 'Chunks', by przy M-tej iteracji detalu:
    /// X_noża = Δ_maszyny_w_momencie_bicia_stempla(M) - X_rzazu ∈ [ShearMin, ShearMax].
    /// </summary>
    public double CalculateOptimalKnifePosition(DetailConfig detail, out int optimalChunks)
    {
        EnsureLegacyLayoutSupported();
        List<double> holePositions = CalculateHolePositions(detail);

        int minPunch = _machine.EnableSerration ? _machine.SerrationMaxPunches : 0;
        int maxPunch = _machine.MaxPunches - 1;
        int availablePunches = maxPunch - minPunch + 1;

        int effectiveMaxPunches = GetEffectiveMaxPunches(detail.HolePitch, availablePunches);

        int minChunks = (int)Math.Ceiling((double)holePositions.Count / effectiveMaxPunches);
        if (minChunks <= 0) minChunks = 1;

        int maxPossibleChunks = Math.Max(1, holePositions.Count);
        double detailTotalLength = detail.Length + _machine.BladeWidth;
        double kerfOffset = detail.Length + (_machine.BladeWidth / 2.0);

        long periodTicks = PositionMath.ToTicks(detail.Length) + PositionMath.ToTicks(_machine.BladeWidth);

        for (int testChunks = minChunks; testChunks <= maxPossibleChunks; testChunks++)
        {
            List<int> chunkSizes = CalculateBalancedChunks(holePositions.Count, effectiveMaxPunches, testChunks);

            var allPasses = new List<PunchPass>();
            int holeIndex = 0;
            foreach (int chunkSize in chunkSizes)
            {
                var chunkHoles = holePositions.GetRange(holeIndex, chunkSize);
                holeIndex += chunkSize;
                allPasses.AddRange(CalculatePassesForChunk(chunkHoles, detail.HolePitch, minPunch, maxPunch));
            }

            // Kontrola maksymalnego przesuwu dla kompletnego harmonogramu STD.
            if (!_machine.EnableSerration)
            {
                var phases = allPasses.Select(p => PositionMath.ToTicks(CalculateMachineDelta(0, p.ReferenceHoleX, p.ReferencePunchIndex)));

                if (!HasValidCyclicDisplacements(phases, periodTicks))
                    continue;
            }

            List<double> validPassDeltas = new List<double>();
            foreach (var pass in allPasses)
            {
                if (!pass.IsMicrostep)
                {
                    validPassDeltas.Add(CalculateMachineDelta(0, pass.ReferenceHoleX, pass.ReferencePunchIndex));
                }
            }

            if (validPassDeltas.Count == 0 && allPasses.Count > 0)
            {
                validPassDeltas.Add(CalculateMachineDelta(0, allPasses.Last().ReferenceHoleX, allPasses.Last().ReferencePunchIndex));
            }

            // Rozciągamy badanie posuwu dla M symulowanych detali w przód.
            for (int M = 0; M < 20; M++)
            {
                foreach (double passDelta in validPassDeltas)
                {
                    double currentMachineDelta = passDelta + (M * detailTotalLength);
                    double knifeX = currentMachineDelta - kerfOffset;

                    if (knifeX >= _machine.ShearMin && knifeX <= _machine.ShearMax)
                    {
                        optimalChunks = testChunks;
                        return knifeX;
                    }
                }
            }
        }

        if (!_machine.EnableSerration)
            throw new InvalidOperationException("Nie znaleziono harmonogramu STD spełniającego ograniczenia przesuwu i pozycji gilotyny.");

        // Zabezpieczenie awaryjne dla niewymiarowych/ekstremalnych płaskowników
        optimalChunks = minChunks;
        return Math.Max(_machine.ShearMin, Math.Min(2000.0, _machine.ShearMax));
    }

    /// <summary>
    /// Oblicza faktyczną wydajność strefy biorąc pod uwagę odciążenie wynikające z przeplotów.
    /// Wydajność = (Max_dostępnych_stempli / Zębatka_A) * Przeploty_B
    /// </summary>
    private int GetEffectiveMaxPunches(double holePitch, int availablePunches)
    {
        double ratio = holePitch / _machine.Pitch;
        if (FindRationalRatio(ratio, out int A, out int B))
        {
            if (A == 0) A = 1;
            int maxIntervals = (availablePunches - 1) / A;
            int punchesPerHit = maxIntervals + 1;

            return punchesPerHit * B;
        }
        return availablePunches;
    }

    /// <summary>
    /// ANALIZATOR PRZEKŁADNI (FRACTION DETECTOR): Poszukuje ułamkowego wzorca między skokiem otworów a stempli.
    /// 
    /// Matematyka:
    /// Szuka ułamka A/B ≈ ratio, gdzie B ∈ [1, 20]. Zapewnia to identyfikację skoków takich jak:
    /// 11.1 / 33.3 = 1/3 (A=1, B=3 -> maszyna wykona to w 3 fazach używając co 1 stempla)
    /// 44.4 / 33.3 = 4/3 (A=4, B=3 -> maszyna wykona to w 3 fazach używając co 4 stempla)
    /// </summary>
    private bool FindRationalRatio(double ratio, out int A, out int B, double tolerance = 0.01)
    {
        for (int b = 1; b <= 20; b++)
        {
            double aDouble = b * ratio;
            int a = (int)Math.Round(aDouble);

            if (Math.Abs(aDouble - a) <= tolerance)
            {
                A = a;
                B = b;
                return true;
            }
        }
        A = 1; B = 1;
        return false;
    }

    /// <summary>
    /// Generuje fizyczne pozycje seratacji na jednolitej siatce.
    /// Zachowuje reguły technologiczne marginesów dla typów P i T.
    /// Obliczenia wykonywane są w jednostkach 0,01 mm.
    /// </summary>
    public List<double> CalculateSerrationPositions(DetailConfig detail, List<double> standardPositions)
    {
        var serrations = new List<double>();

        if (standardPositions.Count == 0)
            return serrations;

        long length = PositionMath.ToTicks(detail.Length);
        long pitch = PositionMath.ToTicks(_machine.SerrationPitch);
        long width = PositionMath.ToTicks(_machine.SerrationWidth);

        if (pitch <= 0)
            throw new ArgumentException("Nieprawidłowa podziałka seratacji.");

        // Faza siatki seratacji wynikająca z fizycznego przesunięcia narzędzia.
        long offset = PositionMath.PositiveModulo(-PositionMath.ToTicks(_machine.SerrationToolOffsetX), pitch);

        if (standardPositions.Count > 1)
        {
            long standardPitch = PositionMath.ToTicks(detail.HolePitch);

            if (standardPitch % pitch != 0)
                throw new ArgumentException("Podziałka otworowania nie jest wielokrotnością podziałki seratacji.");
        }

        long anchorFirst = PositionMath.ToTicks(standardPositions.First());
        long anchorLast = PositionMath.ToTicks(standardPositions.Last());

        // Rzeczywiste marginesy otworowania standardowego.
        long actualMarginRight = anchorFirst;
        long actualMarginLeft = length - anchorLast;

        // Progi technologiczne dla typów P i T.
        long baseThreshold = PositionMath.ToTicks(detail.Type == CuttingType.P ? 10.0 : 20.5);

        // Liczba oczek seratacji w marginesach.
        long rightSerrationsCount = actualMarginRight < baseThreshold ? 0 : (actualMarginRight - baseThreshold) / pitch + 1;
        long leftSerrationsCount = actualMarginLeft < baseThreshold ? 0 : (actualMarginLeft - baseThreshold) / pitch + 1;

        // Liczba oczek pomiędzy skrajnymi otworami standardowymi.
        long middleSerrationsCount = (anchorLast - anchorFirst) / pitch;

        // Jednolita siatka seratacji dla całego detalu.
        long firstIndex = -rightSerrationsCount;
        long endIndex = middleSerrationsCount + leftSerrationsCount;

        for (long k = firstIndex; k < endIndex; k++)
        {
            long serrationX = anchorFirst + k * pitch + offset;

            // Kontrola fizycznych krawędzi bez zaokrąglania połowy szerokości oczka.
            if (2 * serrationX >= width && 2 * (length - serrationX) >= width)
            {
                serrations.Add(PositionMath.ToMillimeters(serrationX));
            }
        }

        return serrations;
    }

    /// <summary>
    /// Generuje kompletną listę wymaganych operacji technologicznych dla pojedynczego detalu.
    /// Nie wykonuje planowania taktów ani doboru stempli.
    /// </summary>
    public IReadOnlyList<RequiredOperation> BuildRequiredOperations(DetailConfig detail)
    {
        var operations = new List<RequiredOperation>();
        int operationId = 0;

        // 1. Wykrawanie standardowe
        var standardPositions = CalculateHolePositions(detail);

        foreach (double position in standardPositions)
        {
            operations.Add(new RequiredOperation(
                Id: operationId++,
                Kind: OperationKind.Standard,
                PhysicalX: position));
        }

        // 2. Seratacja
        if (_machine.EnableSerration)
        {
            var serrationPositions = CalculateSerrationPositions(detail, standardPositions);

            foreach (double position in serrationPositions)
            {
                operations.Add(new RequiredOperation(
                    Id: operationId++,
                    Kind: OperationKind.Serration,
                    PhysicalX: position));
            }
        }

        return operations;
    }

    /// <summary>
    /// Sprawdza maksymalny przesuw pomiędzy kolejnymi fazami pełnego okresu produkcyjnego.
    /// </summary>
    private bool HasValidCyclicDisplacements(IEnumerable<long> phases, long periodTicks)
    {
        long maxDisplacementTicks = PositionMath.ToTicks(_machine.MaxDisplacement);

        if (periodTicks <= 0 || maxDisplacementTicks <= 0)
            return false;

        var sortedPhases = phases.Select(p => PositionMath.PositiveModulo(p, periodTicks)).Distinct().OrderBy(p => p).ToList();

        if (sortedPhases.Count == 0)
            return false;

        long previousPhase = sortedPhases.Last() - periodTicks;

        foreach (long phase in sortedPhases)
        {
            long displacement = phase - previousPhase;

            if (displacement <= 0 || displacement > maxDisplacementTicks)
                return false;

            previousPhase = phase;
        }

        return true;
    }
}