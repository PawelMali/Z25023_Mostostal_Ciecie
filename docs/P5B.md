# P5B — optymalizacja faz i momentu
Stan: 2026-12-13. Kod: [5c60b28](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/5c60b2833c6e679f2debb4846b4d62682e0feb0e). P5A.1–2 i P5B.1–9 odebrane w uzgodnionym zakresie. Dane źródłowe poza repozytorium: Documents(1).zip, Documents(2).zip, Mostostal_analiza(1).pdf, Mostostal_Python_i_wyniki(1).zip, BalancedPhaseBenchmark.zip i dwa zrzuty skanera.

## P5A i audyt P5.0
Moment: priorytet deltaH, następnie deltaB, maksymalnie 8 zamiast 2 przebiegów, pozostałe tryby bez zmian. Średni RMS 654 przypadków 1365,02 -> 1358,89 (0,45%); 163 poprawione, 491 bez zmian. CV nie jest chronione w Moment. Audyt P5.0 wskazał ograniczenia stałych faz i przewagę zmiany pokryć; 510/654 przypadków z nowymi fazami poniżej obu dolnych granic P/H dla stałych faz. Składowe spójne zamiast sztywnego podziału modulo 3: zależności mogą się łączyć przez redukcję modulo okresu. Katalog zachowuje aliasy stempli. W audycie układ 6 z selektywnym budżetem 1124 taktów osiągnął P=1748,25 przy innych regułach wyboru niż aktualne C#.

## Implementacja
Core/BalancedPhasePlanner.cs: SplitCatalog (BFS), BuildCoverage (BigInteger), GenerateCoverSets (beam 64, ranking pokrycia i momentu, odcięcia pojemności i rozłącznych zbiorów faz), BuildComponentPlan (wymuszone przypisania, zachłanne deltaH, naprawa pustych faz, dwa przebiegi lokalne), ShortlistComponentPlans, ExchangePhases, BuildComponentPool, SelectBestPeriod, GenerateCandidates. Nie jest to przeszukiwanie wyczerpujące; naprawa może nie znaleźć wykonalnego przypisania. Bazowy Moment8 pozostaje w puli. Lokalne pule k0-3…k0+4, pełny okres K…K+3 względem V3. Nie bada pełnych okresów krótszych od K. Globalna synchronizacja gilotyny i limit przesuwu sprawdzane przy łączeniu; CreatePeriod waliduje końcowy okres. Peak: leksykograficzne P,H,B. Guarded: dodatkowo P,H,K*B, F=1, F<=3, F>=29 nie gorsze od Moment8. Wszystkie koszty liczone w tickach/kwadratach ticków; model siły jednostkowej, bez noża. K jest kosztem ekonomicznym, nie udowodnionym minimum.

## Generatory i eksperymenty
ProductionLogic: klasyczny pakietowy, STD i SER/1 w Auto. PhasePackagePlanner: V3, None/Force/Joint/Moment; SER/1–6, Auto SER/2–6. BalancedPhasePlanner: SER/1–6, jawny wybór Peak/Guarded i +0…+3 w WPF; brak wybranego wariantu zgłaszany jawnie. ExpandPeriod, RenderLoopSequence i istniejące wizualizatory bez przebudowy. Experimental: CpSatReferenceOptimizer i CpSatFixedPhaseBalancer w Reference; CpSatPhaseOptimizer, FixedPhaseBalancer, HybridOptimizer, MinCostFlowBalancer; Intervals/CircularArcOptimizer, ArcOptimizer i klasy pomocnicze. Panel eksperymentalny i benchmarki zachowane, SER eksperymentalne tylko układ 1, OR-Tools pozostaje w projekcie. Nie rozwijamy ścieżki M.

## Odbiór
21/21 testów BalancedPhasePlannerTests zgłoszone przez użytkownika, w tym G92 i G96. WPF zaakceptowane przez użytkownika. Release: 5886 wierszy, 654 Moment8 + 2616 Peak + 2307 Guarded OK; 309 NOT_FOUND wyłącznie Guarded z dodatkowymi taktami, 0 ERROR; 67553 taktów, 822975 operacji. Niezależne wcześniejsze sprawdzenie masek opisane w rozmowie; na zamknięciu ponownie przeliczono agregaty z CSV. Średni czas całego zestawu wariantów 182,30 ms, mediana 114,86, P95 647,55, max 1165,96; Moment8 średnio 2,03 ms. Pomiar lokalny Release. Nie sumować powtórzonych CandidateBatchMs.

| Układ | Suma K | P Moment8 | P Guarded K | Średni RMS Moment8 | Średni RMS Guarded K | CV Guarded K % |
|---:|---:|---:|---:|---:|---:|---:|
| 1 | 1150 | 4173,60 | 3746,25 | 2136,77 | 1744,12 | 28,77 |
| 2 | 1117 | 4351,20 | 3829,50 | 2215,54 | 1901,92 | 26,36 |
| 3 | 1178 | 2347,65 | 2042,40 | 921,78 | 480,86 | 22,73 |
| 4 | 1155 | 3046,95 | 2436,45 | 1043,08 | 551,80 | 21,96 |
| 5 | 1235 | 4218,00 | 4218,00 | 1344,31 | 1077,09 | 26,82 |
| 6 | 1072 | 4218,00 | 4162,50 | 491,85 | 391,08 | 26,84 |

Układ 6 Peak: maksymalne P dla wszystkich 109 geometrii z K/K+1/K+2/K+3: 4162,50 / 4162,50 / 4140,30 / 1520,70. Selektywny wybór z Peak+Guarded w zapisanych wynikach, jedna sztuka każdego detalu, budżet <=1124 (P3): minimum P wśród kandydatów 1520,70, następnie minimalizacja H=97,2333 mln (jednostki modelowe²), 1124 takty, 12 taktów jednostemplowych. W ponownym przeliczeniu DP 2026-12-13 średni RMS 188,90, średni CV 29,57%; poprzednie podsumowanie podawało 191,86 i 29,55% przy tym samym P/H, rozstrzygnięcia remisów nie były wówczas zapisane. Nie utożsamiać wyników wyboru offline z automatycznym wyborem w C# ani z limitem mechanicznym. P3: 1124 takty, P=4245,75, średni RMS=2479,90. Wagi zleceń nieznane.

Skaner Balanced układ 6: długości 300…2500 co 25 mm plus 993,994,1104,1193,1492,5; 9 podziałek, wszystkie K…K+3 i oba tryby. P: 846/846 geometrii, 6692 okresy, 76 Guarded NOT_FOUND, 0 błędów, 227,31 s; T: 846/846, 6672 okresy, 96 Guarded NOT_FOUND, 0 błędów, 185,10 s. Razem 1692 geometrie, 13364 poprawne okresy, 172 braki Guarded, zero braków Peak. Skaner sprawdza poprawność technologiczną, nie powtarza kontroli wszystkich ograniczeń Guarded; raporty ze zrzutów użytkownika. Nie wykonano kompilacji przez asystenta. Regresja STD po P5B i kwalifikacja PLC/prasy pozostają otwarte.

## P5C — propozycja następnego etapu
Zamiast dodawać +3 wszędzie, wybór najkrótszego znalezionego wariantu spełniającego jawny próg P, potem P,H,B (B porównywane przy równym K). Jeśli próg nieosiągalny, wskazać najlepszy znaleziony wariant diagnostyczny z flagą niespełnienia. Próg badawczy, bez deklaracji bezpieczeństwa. Na CSV układu 6 przy progu 1748,25: 1104 takty, P=1520,70, średni RMS=239,29, CV=27,66%, 12 jednostemplowych, 0 braków progu; 93 detale K, 8 K+1, 8 K+3. To wynik wyboru najkrótszego, nie optymalizacji sumy H przy pełnym budżecie 1124. Bez zmian generatora i domyślnej polityki WPF przed akceptacją. 
