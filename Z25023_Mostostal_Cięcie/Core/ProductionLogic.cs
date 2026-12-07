using System;
using System.Collections.Generic;
using System.Text;
using System.Linq; // Wymagane dla metody ToList(), First(), Last()
using Z25023_Mostostal_Cięcie.Core.Optimization;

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
        if (!_machine.EnableSerration)
            return 0u;

        return GeneratePunchMask(
            Enumerable.Range(0, _machine.SerrationMaxPunches));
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
    /// WYZNACZANIE WSPÓŁRZĘDNYCH OTWORÓW: Oblicza idealne rozmieszczenie otworów na detalu (względem jego własnego zera).
    /// 
    /// Matematyka:
    /// Aby zachować fizyczny margines krawędzi (nie przeciąć obwodu detalu), środek stempla (TCP) 
    /// musi być odsunięty o promień narzędzia: r = PunchWidth / 2.0.
    /// 
    /// Bezpieczny Margines = M + r.
    /// Przestrzeń Robocza (L_dost) = L_detalu - (M_prawy + r) - (M_lewy + r).
    /// Ilość Otworów (N) = Floor(L_dost / P_otworu) + 1.
    /// Pozycja i-tego otworów: X(i) = (M_prawy + r) + (i * P_otworu).
    /// </summary>
    public List<double> CalculateHolePositions(DetailConfig detail)
    {
        var positions = new List<double>();

        double centerMarginRight = detail.MarginRight;
        double centerMarginLeft = detail.MarginLeft;
        double availableLength = Math.Round(detail.Length - centerMarginRight - centerMarginLeft, 2);

        if (availableLength < 0) return positions;
        if (detail.HolePitch <= 0) throw new ArgumentException("Skok otworów musi być większy od zera.");

        int numberOfIntervals = (int)Math.Floor(availableLength / detail.HolePitch);
        int numberOfHoles = numberOfIntervals + 1;

        //for (int i = 0; i < numberOfHoles; i++)
        //{
        //    positions.Add(centerMarginRight + (i * detail.HolePitch));
        //}

        // NOWA LOGIKA: Baza odwrócona. Sztywny jest lewy margines (na końcu detalu względem kierunku X maszyny).
        // Najbardziej lewy otwór znajdzie się na pozycji: (Length - MarginLeft).
        // Najpierw wyliczamy, o ile musi przesunąć się prawy margines, by przejąć całą resztę (remainder).
        double actualMarginRight = detail.Length - centerMarginLeft - (numberOfIntervals * detail.HolePitch);

        for (int i = 0; i < numberOfHoles; i++)
        {
            // Startujemy od wyliczonego, powiększonego prawego marginesu
            positions.Add(actualMarginRight + (i * detail.HolePitch));
        }

        return positions;
    }

    /// <summary>
    /// SILNIK GŁÓWNY (UNIFIED PIPELINE): Synchronizuje uderzenia w przestrzeni.
    /// Rozwiązuje problem Tłocznika Postępowego: Seratacja (narzędzia lewe) musi zgrać się
    /// z Otworowaniem (narzędzia prawe) na ciągłym strumieniu materiału.
    /// </summary>
    public List<SimulationStep> GenerateProductionSteps(DetailConfig detail, int detailCount, double optimalKnifeX, int forcedChunks)
    {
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

                // Optymalizacja seratacji względem zaplanowanego
                // wykrawania standardowego.
                var optimizedSerrationPasses = OptimizeSerrationPasses(serrationPasses, standardPasses, detail, d, detailCount, optimalKnifeX);

                // Przekazanie wykrawania do globalnego harmonogramu.
                foreach (var pass in standardPasses)
                {
                    allGlobalPasses.Add((pass, absoluteDetailFrontX));
                }

                // Przekazanie zoptymalizowanej seratacji.
                foreach (var pass in optimizedSerrationPasses)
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
        // Pozycja stempla względem zera maszyny (indeks 0-31)
        double punchAxisPosition = _machine.GetPhysicalPunchPosition(punchIndex);
        // Absolutna pozycja otworu w materiale
        double absoluteHolePosition = absoluteDetailFrontX + holeXOnDetail;
        // Delta maszyny: ile materiału musi zostać wciągnięte, aby stempel trafił w otwór
        return absoluteHolePosition + punchAxisPosition;
    }

    /// <summary>
    /// Poszukuje stempla seratacji, który może wykonać
    /// wymagane nacięcie w istniejącym takcie wykrawania.
    /// Uwzględnia również sąsiednie detale.
    /// </summary>
    private int FindMatchingSerrationPunch(double serrationX, List<double> standardDeltas, double detailTotalLength, int detailIndex, int detailCount)
    {
        const double tolerance = 0.000001;

        int bestPunch = -1;
        double bestDetailShift = double.PositiveInfinity;
        double bestCenterDistance = double.PositiveInfinity;

        double centerIndex = (_machine.SerrationMaxPunches - 1) / 2.0;

        for (int punchIndex = 0; punchIndex < _machine.SerrationMaxPunches; punchIndex++)
        {
            double candidateDelta = CalculateMachineDelta( 0, serrationX, punchIndex);

            foreach (double standardDelta in standardDeltas)
            {
                double difference = candidateDelta - standardDelta;

                // Sprawdzenie synchronizacji również
                // z poprzednim lub kolejnym detalem.
                double detailShift = Math.Round(difference / detailTotalLength);

                double error = Math.Abs(difference - detailShift * detailTotalLength);

                if (error > tolerance)
                    continue;

                // Sprawdzamy, czy detal docelowy rzeczywiście
                // istnieje w symulowanej partii.
                double targetDetailIndex = detailIndex + detailShift;

                if (targetDetailIndex < 0 || targetDetailIndex >= detailCount)
                {
                    continue;
                }

                double shiftDistance = Math.Abs(detailShift);

                double centerDistance = Math.Abs(punchIndex - centerIndex);

                // Preferujemy synchronizację w obrębie tego
                // samego detalu, a następnie środek narzędzia.
                if (shiftDistance < bestDetailShift || (shiftDistance == bestDetailShift && centerDistance < bestCenterDistance))
                {
                    bestPunch = punchIndex;
                    bestDetailShift = shiftDistance;
                    bestCenterDistance = centerDistance;
                }
            }
        }

        return bestPunch;
    }

    /// <summary>
    /// Przenosi możliwe nacięcia seratacji do istniejących
    /// taktów wykrawania standardowego.
    /// Pozostałe nacięcia zachowują pierwotne takty.
    /// </summary>
    private List<PunchPass> OptimizeSerrationPasses(List<PunchPass> serrationPasses, List<PunchPass> standardPasses, DetailConfig detail, int detailIndex, int detailCount, double optimalKnifeX)
    {
        if (standardPasses.Count == 0 || serrationPasses.Count == 0)
        {
            return serrationPasses;
        }

        var optimizedPasses = new List<PunchPass>();

        double detailTotalLength = detail.Length + _machine.BladeWidth;

        // Lista zaplanowanych pozycji wykrawania standardowego.
        var standardDeltas = standardPasses.Select(pass => CalculateMachineDelta(0, pass.ReferenceHoleX, pass.ReferencePunchIndex) ).ToList();

        foreach (var pass in serrationPasses)
        {
            double originalDelta = CalculateMachineDelta(0, pass.ReferenceHoleX, pass.ReferencePunchIndex);

            // Absolutna pozycja materiału dla aktualnego detalu.
            double absoluteDelta = Math.Round(detailIndex * detailTotalLength + originalDelta, 2);

            // Sprawdzenie synchronizacji gilotyny.
            // Zgodnie z istniejącą logiką GenerateProductionSteps().
            double shifted = absoluteDelta - optimalKnifeX + _machine.BladeWidth / 2.0;
            double nearestKerf = Math.Round(shifted / detailTotalLength) * detailTotalLength;
            bool isSynchronizedCut = !pass.IsMicrostep && Math.Abs(shifted - nearestKerf) < 0.1;

            // Nie optymalizujemy taktu, w którym
            // może zostać wykonane cięcie gilotyną.
            if (isSynchronizedCut)
            {
                optimizedPasses.Add(pass);
                continue;
            }

            var remainingPunches = new List<int>();
            var candidatePasses = new List<PunchPass>();

            foreach (int punchIndex in pass.ActivePunchIndices)
            {
                // Odtworzenie fizycznego punktu seratacji
                // na podstawie pierwotnego taktu.
                double serrationX = originalDelta - _machine.GetPhysicalPunchPosition(punchIndex);

                int matchingPunch = FindMatchingSerrationPunch(serrationX, standardDeltas, detailTotalLength, detailIndex, detailCount);

                if (matchingPunch >= 0)
                {
                    candidatePasses.Add(new PunchPass(
                        new List<int> { matchingPunch },
                        serrationX,
                        matchingPunch,
                        true));
                }
                else
                {
                    remainingPunches.Add(punchIndex);
                }
            }

            // Akceptujemy optymalizację tylko wtedy,
            // gdy możemy przenieść cały pakiet seratacji.
            if (remainingPunches.Count == 0)
            {
                optimizedPasses.AddRange(candidatePasses);
            }
            else
            {
                // Nie udało się wyeliminować całego taktu.
                // Zachowujemy pierwotny, zrównoważony pakiet.
                optimizedPasses.Add(pass);
            }
        }

        return optimizedPasses;
    }

    private record PunchPass(List<int> ActivePunchIndices, double ReferenceHoleX, int ReferencePunchIndex, bool IsMicrostep);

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
    /// </summary>
    public List<double> CalculateSerrationPositions(DetailConfig detail, List<double> standardPositions)
    {
        var serrations = new List<double>();

        if (standardPositions.Count == 0)
            return serrations;

        double pitch = _machine.SerrationPitch;
        double offset = _machine.SerrationOffset;
        double radius = _machine.SerrationWidth / 2.0;

        if (!double.IsFinite(pitch) || pitch <= 0)
        {
            throw new ArgumentException("Nieprawidłowa podziałka seratacji.");
        }

        if (standardPositions.Count > 1)
        {
            double ratio = detail.HolePitch / pitch;

            if (!double.IsFinite(ratio) ||
                Math.Abs(ratio - Math.Round(ratio)) > 0.000001)
            {
                throw new ArgumentException("Podziałka otworowania nie jest wielokrotnością podziałki seratacji.");
            }
        }

        double anchorFirst = standardPositions.First();
        double anchorLast = standardPositions.Last();

        // Rzeczywiste marginesy otworowania standardowego
        double actualMarginRight = anchorFirst;
        double actualMarginLeft = detail.Length - anchorLast;

        // Progi technologiczne dla typów P i T
        double baseThreshold = detail.Type == CuttingType.P
            ? 10.0
            : 20.5;

        // Dodajemy seratacje od prawej strony
        int rightSerrationsCount = actualMarginRight < baseThreshold
            ? 0
            : (int)Math.Floor(
                (actualMarginRight - baseThreshold) / pitch) + 1;

        // Lewa strona
        int leftSerrationsCount = actualMarginLeft < baseThreshold
            ? 0
            : (int)Math.Floor(
                (actualMarginLeft - baseThreshold) / pitch) + 1;

        // Liczba punktów seratacji pomiędzy skrajnymi
        // otworami standardowymi
        int middleSerrationsCount = (int)Math.Round(
            (anchorLast - anchorFirst) / pitch);

        // Jednolita siatka seratacji dla całego detalu
        int firstIndex = -rightSerrationsCount;
        int endIndex = middleSerrationsCount + leftSerrationsCount;

        for (int k = firstIndex; k < endIndex; k++)
        {
            double physicalX = anchorFirst + k * pitch + offset;

            // Kontrola fizycznych krawędzi detalu
            if (physicalX >= radius &&
                physicalX <= detail.Length - radius)
            {
                serrations.Add(physicalX);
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
}