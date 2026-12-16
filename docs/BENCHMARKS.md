# Benchmarki ścieżki pakietowej P

## Aktualizacja P6.1 — 2026-12-16 (nadrzędna wobec historii)

Stan 2026-12-16: P6.1 zakończony w zakresie prób potwierdzonych przez użytkownika. Aktualna konfiguracja produkcyjna: układ 1 SER–SER–STD–STD, klasyczny ProductionLogic z optimizePackages:true, bez dodatkowego balansowania. Układ 6 i Balanced AutoTarget pozostają kierunkiem badawczym, nie domyślną recepturą PLC. Szczegóły: [P6_1.md](P6_1.md).
Release: STD 109/109, 488 taktów, max K=9, max przesuw 889 mm; SER 109/109, 1124 taktów, max K=27, max przesuw 508 mm. Skaner 4×19 809, zero błędów po poprawce (STD z raportów ekranowych, SER z potwierdzenia użytkownika). Pierwotnie SER P 33, T 29 błędów. Zakres długości 300–2500 mm co 1 mm, dziewięć podziałek, marginesy 30,40 mm. Benchmark nie dowodzi limitu K dla wszystkich możliwych wejść. Metadane Release wskazują fae4c0d, lokalne zmiany przed commitem 439e241.

---

## Aktualizacja P5C–P6 — 2026-12-13

Ponownie odczytano BalancedPhaseBenchmark.zip i odtworzono SelectRecipe dla progu 1750. Układy 3,4,6: odpowiednio 1193/1171/1104 taktów, maksima 1554/1720,50/1520,70, wszystkie 109/109 w progu. Niezależnie przeliczono F/M z 3468 masek, pełna zgodność. P3 z zachowanego CSV: 1124 takty, P=4245,75, RMS średni 2479,90. Szczegółowe tabele i metodyka [P5C_P6.md](P5C_P6.md). Wyniki K+6 zgłoszone wcześniej jako eksperyment Python/mieszany nie zostały odtworzone z surowych danych przy odbiorze; nie są benchmarkiem C#. 25 Passed i WPF potwierdzone lokalnie przez użytkownika; nie wykonywano nowych czasów Release. Przed P8 regresja STD i kwalifikacja.

---

## Aktualizacja P5B — 2026-12-13

RunBalanced / RunBalancedPhaseBenchmarks: 109 geometrii × 6 układów, width=64, K…K+3, Peak/Guarded + Moment8. BalancedPhaseBenchmark.zip (6 CSV + 6 JSON, schema 1) poza repozytorium. 5886 wierszy: 654 Moment8 OK, 2616 Peak OK, 2307 Guarded OK, 309 Guarded NOT_FOUND, 0 ERROR. 67553 taktów, 822975 operacji w poprawnych okresach. Średni CandidateBatchMs 182,30, mediana 114,86, P95 647,55, max 1165,96; Moment8 średnio 2,03 ms. CandidateBatchMs liczyć raz na geometrię/układ. Skaner układu 6: P 846 geometrii, 6692 OK, 76 braków Guarded, 227,31 s; T 846, 6672 OK, 96 braków Guarded, 185,10 s; 0 błędów i braków Peak. Odbiór lokalny użytkownika. Szczegóły tabel i analiz budżetowych [P5B.md](P5B.md). Nie deklarować kwalifikacji wszystkich geometrii, układów, STD po P5B ani fizycznej prasy.

---

**Obowiązuje na gałęzi `Seratacja-Pakiety` od 2026-12-10.** Baza: `Seratacja-BalanceTool`, commit `f9b53c918803240a0fb7d5bc329a9c0e7873e84b`. Etapy M są zamrożone po M4B.2; M4B.3 i dalsze nie są zadaniami tej gałęzi.

P0B: przed/po porównać normalny WPF z `optimizePackages:true` i skaner legacy (obecnie wywołanie bez tej opcji to inna konfiguracja; oznaczać jawnie). Zachować maski, fazy, cięcie, K i znane błędy; nie mieszać porządkowania z poprawą algorytmu. P0C: regresja limitu przesuwu i pełnej geometrii; nie uznawać naruszeń za akceptowalne po zakończeniu P0C.

P2: wspólna baza poprawnego generatora pakietowego po P0C, Release, 109 przypadków STD i 109 SER zgodnie z zachowanym zestawem `docs/benchmarks/Mostostal_regresja_109.csv`. Utrwalić wejścia, efektywną konfigurację, SHA, tryb optymalizacji, czasy i dane taktów (fazy, maski, przesuwy, pozycję noża i CUT). Raportować tylko pełny okres ustalony, bez rozruchu. Nie porównywać różnych trybów legacy bez oznaczenia. Raportować błędy i brak planu, bez usuwania takich przypadków ze statystyk pokrycia. K0 dla porównania układów to poprawna receptura bazowa tego samego detalu dla aktualnego układu S–S–W–W (STD osobno); przy braku K0 jawnie oznaczyć brak wspólnego odniesienia.

Metryki: ToolLayout, CycleCount, CycleCountIncrease, MeanForce, MinForce, MaxForce, ForceStdDev, ForceCV, MaxAbsMoment, RmsMoment, MeanAbsEccentricity, MaxAbsEccentricity, ModuleImbalance (zdefiniować agregację w TOOL_LOAD), SinglePunchCycles, MaxDisplacement, CalculationTimeMs, ValidationErrors, status znalezienia planu. Raportować siły jako względne. P5: sześć układów, te same przypadki i budżety K, porównanie jakości, liczby nieznalezionych planów i czasów. Nie nazywać heurystycznego braku rozwiązania dowodem niewykonalności.

P0A: nie uruchomiono nowych benchmarków ani testów. Historyczne CSV/JSON pozostają bez zmian.

## Stan po P0B

P0B: reorganizacja zakończona w [7fafd98](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/7fafd986a1aaa65d1cd932d1baa952bb6765f5a3). Według listy kontrolnej użytkownika potwierdzono kompilację Release, testy Core, symulacje STD i SER. Nie potwierdzono skanera pakietowego ani benchmarku eksperymentalnego; brak wyników porównania masek, faz, noża i K przed/po oraz liczby Passed. Odbiór organizacyjny; weryfikację różnicową uzupełnić w P0C. Asystent sprawdził drzewo, różnice i wybrane pliki, nie uruchamiał kompilacji.

W [7fafd98](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/7fafd986a1aaa65d1cd932d1baa952bb6765f5a3) dostępny jest również Experimental/OptimizationBenchmark.RunBaseline(reportPath, optimizePackages: true) oraz Experimental/PackageBenchmarkTests.cs w projekcie testowym. Test wymaga Release i zapisuje osobne CSV/JSON schema 2 dla STD/SER; RunBaseline wybiera okres pomiędzy cięciami i raportuje geometrię, przesuwy, cięcie, K, liczby stempli, B, czas oraz statusy. Assert sprawdza istnienie raportu, nie poprawność wszystkich wierszy. Brak pełnych masek/faz i metryk przestrzennych. W P0C wykorzystano benchmark 109+109, przeanalizowano CSV i poprawiono namespace testu. RunBaseline nadal znajduje się w Experimental; ewentualne wydzielenie aktywnego benchmarku w P2.

## P0C — wyniki 2026-12-10

P0C zakończony w uzgodnionym zakresie, kod [d870099](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/d8700991184afb841cda0e79cc6e3543f64b3a5c). W benchmarku Release (OptimizePackages=true, limit 900 mm) 109/109 STD i 109/109 SER poprawnych okresów; zero błędów geometrii, przesuwu i cięcia. STD: 33 naruszenia usunięte, maksymalny przesuw 1043,60 → 889,00 mm, suma taktów 415 → 488. SER: 508,00 mm i 1124 takty bez zmian. Wyniki lokalne przed commitem kodu, metadane b3e69f8. Asystent ponownie przeliczył przekazane CSV i sprawdził zmiany kodu na GitHub. Liczby Passed testów jednostkowych i osobne wyniki ręcznej symulacji nie zostały przekazane. Nie przeprowadzono kompilacji przez asystenta.

| Tryb / seria | OK/109 | Błędy przesuwu | Suma K | Maks. D [mm] | Średni maks. D [mm] | Śr. PlanningMs | Mediana | Maks. |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| STD bazowy | 76 | 33 | 415 | 1043,60 | 727,75 | 0,208 | 0,032 | 13,920 |
| STD P0C.2 | 109 | 0 | 488 | 889,00 | 582,13 | 0,274 | 0,044 | 20,447 |
| STD końcowy | 109 | 0 | 488 | 889,00 | 582,13 | 0,397 | 0,060 | 28,262 |
| SER bazowy | 109 | 0 | 1124 | 508,00 | 409,22 | 0,521 | 0,227 | 20,031 |
| SER P0C.2 | 109 | 0 | 1124 | 508,00 | 409,22 | 0,460 | 0,210 | 16,707 |
| SER końcowy | 109 | 0 | 1124 | 508,00 | 409,22 | 0,694 | 0,314 | 26,136 |

W każdej serii 218/218 poprawnej geometrii i cięcia. STD 13 przypadków 1→2 takty, 20 przypadków 3→6; 76 wcześniej poprawnych bez zmiany K. Wszystkie raportowane kolumny P0C.2 i końcowej serii identyczne poza PlanningMs. Raport nie zawiera pełnych masek/faz, zatem nie jest dowodem bitowej identyczności. PlanningMs to czas generowania i ekstrakcji okresu przed walidacją raportową, nie czas całego testu/WPF. Benchmark nie potwierdza wszystkich konfiguracji ani bezpieczeństwa mechanicznego.

Źródła przekazane w rozmowie (CSV i odpowiadające .csv.json, schema 2; nie dodano surowych plików do repozytorium): PackageBenchmark_STD_20261210_115558_392.csv, SER_20261210_115558_493.csv; STD_20261210_120408_160.csv, SER_20261210_120408_270.csv; STD_20261210_121709_739.csv, SER_20261210_121709_885.csv (wszystkie z prefiksem PackageBenchmark_). Bazowa wersja 48320ab, kolejne b3e69f8 z lokalnymi zmianami; bazowy ProductionLogic na GitHub różnił się od stanu P0B jedynie importem. Release, .NET 10.0.10, 8 procesorów logicznych wg metadanych, MaxDisplacement=900, ShearMin=1906, ShearMax=2790. P2 użyć końcowych wyników jako K0, ponowić pomiar po dodaniu metryk przestrzennych.

## P2 — baza obciążenia, 2026-12-10

P1 i P2 zakończone funkcjonalnie, kod [5367852](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/5367852a2e3bff733d7cf814fef88ca271e5e52d). P1: Core/ToolLoadAnalyzer.cs, CycleLoad, PeriodLoad; 8 Passed zgłoszone przez użytkownika. P2: zakładka Obciążenie narzędzia, UI/ToolLoadVisualizerControl, ToolLoadStepControl, RangeGaugeControl, osobne przewijane panele z GridSplitter, numeracja i indywidualne momenty, czerwony STD, zielony SER, niebieski środek nacisku, wskaźniki i wykresy. Użytkownik zaakceptował wizualizację. RunBaseline rozszerzono do schema 3; 109/109 STD i 109/109 SER OK, 488/1124 taktów, maksymalny przesuw 889/508 mm. Asystent odczytał CSV, niezależnie przeliczył RMS z masek (218/218 zgodnych) i sprawdził commit kodu; nie uruchamiał kompilacji. Metadane raportów wskazują 97356ef z lokalnymi zmianami przed pushem.

| Metryka | STD | SER (układ 1) |
|---|---:|---:|
| OK | 109/109 | 109/109 |
| Suma taktów K | 488 | 1124 |
| Średnia K | 4,48 | 10,31 |
| Średnia ForceCV | 7,04% | 34,31% |
| Średnia RMS momentu [j.s.·mm] | 135,18 | 2479,90 |
| MaxAbsMoment maksimum | 799,20 | 4245,75 |
| Średnia MeanAbsEccentricity [mm] | 18,42 | 204,29 |
| MaxAbsEccentricity maksimum [mm] | 83,25 | 349,65 |
| Średnia MeanModuleImbalance | 11,51 | 28,48 |
| Średnia MeanRelativeModuleImbalance | 19,34% | 20,45% |
| SinglePunchCycles suma | 12 | 22 |
| Średnia PlanningMs | 0,329 | 0,750 |
| MaxDisplacement maksimum [mm] | 889 | 508 |

Średnie są nieważone po 109 detalach. Po taktach: STD 93/488 zerowego momentu, 462/488 z |C|<=50 mm, średnie |C| 20,78 mm; wszystkie momenty nieujemne. SER: 476 tylko SER (średni M=-3257,43, |C|=244,72 mm), 254 tylko STD (+1319,61; 286,33 mm), 394 wspólne (-1865,31; 109,97 mm). Aktywacje modułów SER M1–M4: 5491, 6457, 1925, 1782; 11948 SER i 3707 STD. STD samodzielny: 268,1430,1571,438; 3707 STD. Obecny układ asymetryczny jest głównym podejrzanym, nie dowód mechanicznej optymalności innych układów.

Źródła: PackageBenchmark_STD_20261210_144702_267.csv i PackageBenchmark_SER_20261210_144702_453.csv oraz odpowiadające .csv.json (przekazane w rozmowie, surowe pliki nie dodane do repozytorium). Schema 3, 47 kolumn, UnitPunchForce, IncludeKnifeForce=false, Release, OptimizePackages=true, .NET 10.0.10, 8 procesorów logicznych, Dmax 900 mm, ShearMin/Max 1906/2790. Maski Hex, PhaseTicks, DisplacementTicks, CutFlags pozwalają odtworzyć pełen okres i porównywać regresję bitową. K0 dla P5/P7 = wynik tego samego detalu w układzie 1; kontrola STD oddzielnie. P5: nie odrzucać po cichu nieznalezionych planów, raportować pokrycie; P7 budżety K dopiero po wyborze kandydatów.

## P3 — regresja 2026-12-11

P3 zakończony 2026-12-11 w [18a0df5](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/18a0df5628431680813dcd057456435372406cfa). MachineConfig.ToolLayout (SerrationModuleLayout, wartości 1–6, domyślnie 1) i IsSerrationPunch rozpoznają fizyczne moduły; GetPunchIndices(bool) i GetSerrationZoneMask udostępniają indeksy i maskę. ProductionLogic deleguje maskę, StepVisualizerControl używa IsSerrationPunch w obu miejscach. GetPhysicalPunchPosition, ProductionValidator i ToolLoadAnalyzer korzystają ze wspólnej klasyfikacji. Bez SER nadal 32 STD; w układzie 1 zachowano starszy SerrationMaxPunches. Dla układów 2–6 generator ma tymczasową blokadę w konstruktorze. OptimizationBenchmark.Run, RunArcCover i RunFixedPhaseComparison mają niezależną blokadę eksperymentów; RunBaseline pozostaje ścieżką aktywną. Użytkownik potwierdził 8/8 MachineConfigTests i zmianę WPF. Nie uruchamiano kompilacji przez asystenta. Regresja P2/P3: porównano rzeczywiste CSV, 109+109 OK, 1612/1612 identycznych masek, 46/47 kolumn identycznych w każdym wierszu, jedyne różnice w PlanningMs. Nowe układy nie są jeszcze obsługiwane przez generator.

| Tryb | OK/109 | Suma K | Maksymalny przesuw [mm] | Śr. PlanningMs P2 | Śr. PlanningMs P3 | Śr. RMS momentu |
|---|---:|---:|---:|---:|---:|---:|
| STD | 109 | 488 | 889 | 0,328799 | 0,387626 | 135,179623 |
| SER (1) | 109 | 1124 | 508 | 0,749632 | 0,651106 | 2479,901032 |

Porównanie po kolei wszystkich wierszy CSV: 47 kolumn, 109 różnic PlanningMs w każdym trybie, zero różnic we wszystkich pozostałych polach (w tym PunchMasksHex, PhaseTicks, DisplacementTicks, CutFlags, KnifePosition, metryki obciążenia i statusy). Nie wyciągać wniosków o wydajności z pojedynczego pomiaru. Raporty: PackageBenchmark_STD_20261211_125449_552.csv oraz PackageBenchmark_SER_20261211_125449_746.csv i odpowiadające .csv.json. Porównano do P2 20261210_144702. Metadane P3: schema 3, Release, OptimizePackages=true, UnitPunchForce, IncludeKnifeForce=false, .NET 10.0.10, 8 procesorów logicznych, ToolLayout=1, wersja e2e8b03 z lokalnym kodem P3 przed pushem. Surowe pliki przekazane w rozmowie, nie dodano ich do repozytorium. Zachować P2/P3 jako K0. P4/P5 wymagają osobnego pomiaru nowych układów.

## P4.0 — prototyp Python, 2026-12-11

P4.0 zakończony 2026-12-11. Użytkownik zaakceptował kierunek V3: deterministyczny generator pakietów według faz okresu, bez solverów. Raport Mostostal_P4_0_raport(1).md i archiwum Mostostal_P4_0_prototyp_i_wyniki(1).zip dostarczone w rozmowie. Niezależnie ponownie uruchomiono p4_prototype.py oraz p4_kontrole.py: 2834/2834 wyników, 1308/1308 kontroli i 13/13 prób granicznych zgodnych z archiwum po pominięciu PythonMs. Wyniki i opis matematyczny utrwalono w [P4_0.md](P4_0.md). Nie wykonano kompilacji C# ani pomiarów mechanicznych; pliki źródłowe prototypu i surowe CSV pozostają w archiwum użytkownika. Nie zmieniono kodu produkcyjnego.

| Układ / metoda | OK/109 | Suma K | Śr. CV | Śr. RMS M | Śr. abs C [mm] | Maks. abs C [mm] | F=1 |
|---|---:|---:|---:|---:|---:|---:|---:|
| P3 / 1 | 109 | 1124 | 34,31% | 2479,90 | 204,29 | 349,65 | 22 |
| V3/F / 1 | 109 | 1150 | 28,66% | 2433,17 | 162,37 | 360,75 | 2 |
| V3/F / 2 | 109 | 1117 | 27,12% | 2452,45 | 169,20 | 371,85 | 0 |
| V3/F / 3 | 109 | 1178 | 22,81% | 1541,71 | 112,63 | 341,88 | 3 |
| V3/F / 4 | 109 | 1155 | 21,47% | 1704,47 | 123,04 | 344,66 | 5 |
| V3/F / 5 | 109 | 1235 | 24,51% | 1726,03 | 151,64 | 460,65 | 13 |
| V3/F / 6 | 109 | 1072 | 16,81% | 869,66 | 65,22 | 399,60 | 4 |
| V3/joint / 6 | 109 | 1072 | 36,59% | 496,18 | 47,87 | 399,60 | 26 |
| V1 / 6 | 109 | 1702 | 68,66% | 1128,95 | 214,94 | 516,15 | 319 |
| V2/F / 6 | 109 | 1120 | 15,98% | 1090,52 | 78,07 | 399,60 | 0 |

Średnie nieważone po detalach; RMS w j.s.·mm; K i F=1 sumy. W V3/6/F maksymalny moment 4240,20 vs P3 4245,75, największy przesuw 510,60 mm. 483 takty z oboma skrajnymi STD, 156 taktów na kilku detalach. Dla 12 przypadków p=11,1 RMS 1726,19→1825,38 i K 121→134. Bez lokalnego wyrównania V3/6: K=1072, RMS=548,61, CV=39,98%, 49 jednostemplowych. W P5 odtworzyć trzy rozkłady, nie tylko regułę F. Nie porównywać czasu CPython z Release C#. 16/654 przypadków ekstrakcji okresu z czterech detali niepełnych mimo poprawnego okresu dostępnego w symulacji. Szczegóły i odtworzenie w P4_0.md. K0 pozostaje P3.

## P4.1e — C# Release, układ 6, 2026-12-12

P4.1a–e zakończone 2026-12-12, kod [7e86fd6](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/7e86fd6448008e9853142e3f19a6edc3b52b8eb3). Core/PhasePackagePlanner.cs: PhaseAssignment, PhaseBalanceMode (None/Force/Joint), katalog rzeczywistych przypisań, zachłanne pokrycie, wymuszenie fazy noża w razie potrzeby, naprawa cyklicznych luk, dwa przebiegi lokalnego balansu, gotowy okres z monotoniczną Delta, CUT na końcu i trzy walidacje ProductionValidator. Blokada starego generatora przeniesiona z konstruktora na wejścia planowania. RunBaseline obsługuje opcjonalny phaseBalanceMode, zachowuje 47 kolumn schema 3; StandardChunks puste dla V3. Testy PhasePackagePlannerTests 10/10 Passed zgłoszone przez użytkownika. Benchmark Release układu 6: 327/327 OK, 3216/3216 masek wraz z fazami, przesuwami, nożem i CUT zgodnych z niezależnym ponownym uruchomieniem Python (None 0 przebiegów, Force/Joint 2). Zweryfikowano geometrię i metryki z masek. Nie uruchomiono .NET przez asystenta. WPF, PLC, rozruch i stara ścieżka pozostają bez zmian. Regresja 109+109 starego generatora po P4 jeszcze do wykonania.

| Tryb | OK/109 | Suma K | Operacje | Śr. CV | Śr. RMS M | Śr. abs C [mm] | F=1 | Śr. PlanningMs | Mediana ms | Maks. ms |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| None | 109 | 1072 | 15655 | 39,9831% | 548,6121 | 54,2539 | 49 | 6,6926 | 4,3851 | 95,9993 |
| Force | 109 | 1072 | 15655 | 16,8087% | 869,6566 | 65,2232 | 4 | 6,1429 | 5,4661 | 23,6031 |
| Joint | 109 | 1072 | 15655 | 36,5871% | 496,1758 | 47,8655 | 26 | 4,2120 | 3,1025 | 36,7441 |

Każdy tryb: 3707 STD + 11948 SER, Dmax rzeczywiste 510,60 mm, max abs C 399,60 mm. Porównanie z Python: wszystkie 327 planów identyczne (pełna uporządkowana sekwencja faz, masek, przesuwów, CUT i KnifeTicks), niezależna weryfikacja geometrii oraz RMS/CV/mimośrodu/momentu/MeanD/RelD z masek. Raporty PhasePackageBenchmark_SER_L6_None_20261212_194732_008.csv, Force_20261212_194732_954.csv, Joint_20261212_194733_675.csv (ten sam prefiks) i odpowiadające .csv.json. Metadane: schema3, PhasePackages, SER, ToolLayout=6, Release, .NET 10.0.10, 8 procesorów, UnitPunchForce, IncludeKnifeForce=false, OptimizePackages=false, ApplicationVersion 1.0.0+a214cc25affb71b05e8f5a9788244d330e237e9d (lokalne zmiany przed pushem). Pliki pozostają poza repo. PlanningMs obejmuje wewnętrzną walidację, nieporównywalny bezpośrednio z P3; nie wnioskować o szybkości trybów na podstawie pojedynczych pomiarów. K0 nadal P3. P4.1f: integracja etapami. Najpierw osobny tryb podglądu okresu V3 w WPF (wyraźnie symulacyjny, wybór None/Force/Joint, układ z MachineConfig; zachować ścieżkę STD/1). Nie przedstawiać okresu jako gotowego podprogramu startowego PLC: StartupDisplacement=0 nie dowodzi wykonalności rozruchu. Nie pokazywać czterech detali ani kaskady skończonej partii na podstawie samego okresu. Następnie osobno odtworzyć absolutną skończoną partię z przypisań (dT+h+x_i), sprawdzić rozruch, wygaszanie, FrontPosition i rzeczywiste cięcia/posuwy, również krótkie detale 300 mm. Integracja PLC dopiero po uzgodnieniu kontraktu startu i weryfikacji. Force proponowany jako domyślny tryb porównawczy, nie zatwierdzony produkcyjnie. P4.2 pozostałe układy, P4.3 regresja 1612 masek starej ścieżki, P5 porównanie.


## P4.1f — skaner i WPF

P4.1f zakończony funkcjonalnie 2026-12-12, kod [58ec345](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/58ec34505255feb87c028beae3f10e22e3930ef6). Użytkownik potwierdził WPF i 0 błędów skanera. MainWindow: V3 dla SER w układzie 6, None/Force/Joint (Force domyślny porównawczo), STD i układ 1 pozostają na starym generatorze. GeneratePeriod jest źródłem okresu V3; wspólne RenderLoopSequence dla obu ścieżek. ExpandPeriod odtwarza maski skończonej partii z faz i fizycznych pozycji stempli (dT+h+x_i), dynamicznie dobiera ujemne indeksy odcinków rozruchowych do noża, zaczyna od zsynchronizowanego taktu z CUT i przesuwem 0; StepVisualizerControl rysuje je pomarańczowo. STD także używa ExpandPeriod do kaskady; terminal STD pozostaje na dawnych allSteps. Użytkownik zaakceptował tę wizualizację bez osobnego cięcia przygotowawczego. Kaskada to podgląd, nie kompletna receptura skończonej partii: pierwsza ramka z CUT i stemplem jest taktem symulacyjnym, nie dodatkowym poleceniem PLC; wygaszanie, kompletność wszystkich cięć i przejściowe posuwy nie są niezależnie kwalifikowane. Statystyki i tabela pętli dotyczą wyłącznie okresu ustalonego. Skaner RunLegacyFuzzTestButton_Click działa przez Task.Run, dobiera generator jak WPF, pobiera marginesy, typ, zakres noża, SER i balans z formularza, waliduje geometrię, posuwy, nóż i ostatni CUT. 2201 długości całkowitych 300–2500 mm × 9 podziałek 11,1–99,9 mm = 19809 przypadków, 0 błędów zgłoszone przez użytkownika po poleceniu uruchomienia Release/SER/6/Force; dokładne marginesy, typ, konfiguracja i czas nie zostały przesłane w raporcie. To nie jest niezależnie odtworzony benchmark ani test wszystkich trybów/układów. Asystent sprawdził kod i HEAD, nie kompilował. P4.3 regresja 109+109 starej ścieżki nadal do wykonania.

Decyzja użytkownika 2026-12-12: moment mimośrodowy nadrzędnym kryterium mechanicznym, równomierność siły uzupełniająca, K ograniczeniem ekonomicznym. Maksymalny |M| i RMS M badać oddzielnie; nie uzgadniano jeszcze ostatecznej hierarchii tych dwóch miar ani limitów mechanicznych. Nie mylić M z mimośrodem C=M/F. None/Force/Joint są referencjami, nie docelowym optimum. P4.2 udostępnić i zweryfikować V3 dla sześciu układów, w tym 1 w odrębnej ścieżce porównawczej; P4.3 regresja. P5A minimalizacja momentu przy stałych fazach/K (np. leksykograficzne deltaH, deltaB; badać także szczyty), P5B zmiana zestawu faz przy stałym K, P5C nowe fazy i grupowe przenoszenie operacji z budżetem dodatkowych taktów, P5D porównanie sześciu konfiguracji i fronty Pareto K/MaxAbsMoment/RmsMoment/CV, P6 wybór układu, P7 dalsze strojenie, P8 kwalifikacja. Zachować wspólną bazę K0 starego układu 1, jawnie raportować także K startowe V3 na układ. Budżety K0, K0+1,+2,+3 oraz +floor(10/20/30% K0) to próby, nie limity produkcyjne. Przy dodawaniu faz nie oceniać samego spadku RMS wskutek zwiększenia mianownika K: raportować też H=sum(M²), maksimum, czas i CV. Bez nowych solverów, nie zmieniać STD. Optymalizacja mechaniczna przed wyborem fizycznego układu, zastępuje wcześniejszą kolejność P5–P7.

---

## Odbiór P4.2–P4.3 — 2026-12-12

P4.2–P4.3 zakończone 2026-12-12, kod [90eaf55](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/90eaf55ec3efe913f27d32517930a2d19902b9d5). Bez zmian rdzenia PhasePackagePlanner, ProductionLogic, ProductionValidator i OptimizationBenchmark. WPF: Generator SER Auto (STD i SER/1 legacy, SER/2–6 V3) lub V3 (SER/1–6, STD nadal legacy). ShouldUsePhasePackagePlanner wspólna dla wizualizacji i skanera; ToolLayout z JSON, Force nadal domyślny porównawczo, blokady Experimental bez zmian. Użytkownik potwierdził WPF i skaner po próbach P4.2, bez osobnych logów per układ/tryb. Release: 1962/1962 OK, 20721/20721 masek i uporządkowanych faz, przesuwów, CUT i pozycji noża identycznych z ponownie uruchomionym p4_prototype.py (None sweeps=0, Force 2, Joint 2). Wszystkie okresy przeszły verify(); zgodność RMS/CV/max moment/mean i max mimośrodu z tolerancją numeryczną do 9,1e-13. Regresja P4.3: 218/218 OK, 1612/1612 masek zgodnych z P3; 46/47 kolumn identycznych w każdym wierszu, różni się tylko PlanningMs. Surowe raporty poza repozytorium. Nie kwalifikowano PLC, fizycznej prasy ani stanów przejściowych. Następny etap P5A: minimalizacja momentu przy stałych fazach/K; None, Force, Joint zachować jako referencje. Nie wybierać fizycznego układu przed P5D/P6.

Raporty P4.2: Documents.zip, 18 CSV PhasePackageBenchmark_SER_L{1..6}_{None/Force/Joint}_20261212_2120*.csv i 18 JSON; 109 geometrii każda, 281790 aktywacji, przesuwy 2,60–777,00 mm, średni PlanningMs 2,459 ms. Archiwum Mostostal_P4_0_prototyp_i_wyniki(2).zip zawiera p4_prototype.py i referencję P3. Średnie RMS i CV nieważone po 109 detalach, max |M| w całej serii; siła jednostkowa × mm, bez siły noża.

| Układ | K (każdy tryb) | RMS None | RMS Force | RMS Joint | Max abs M Joint | CV None / Force / Joint |
|---:|---:|---:|---:|---:|---:|---|
| 1 | 1150 | 2270,41 | 2433,17 | 2149,85 | 4173,60 | 47,58% / 28,66% / 34,60% |
| 2 | 1117 | 2401,30 | 2452,45 | 2219,30 | 4351,20 | 46,10% / 27,12% / 34,83% |
| 3 | 1178 | 1342,34 | 1541,71 | 1034,47 | 2525,25 | 50,48% / 22,81% / 34,77% |
| 4 | 1155 | 1441,62 | 1704,47 | 1090,43 | 3046,95 | 48,84% / 21,47% / 35,89% |
| 5 | 1235 | 1493,63 | 1726,03 | 1359,72 | 4218,00 | 51,18% / 24,51% / 45,71% |
| 6 | 1072 | 548,61 | 869,66 | 496,18 | 4218,00 | 39,98% / 16,81% / 36,59% |

Force zwiększa średni RMS względem None w każdym układzie. Układ 6 ma najniższe K i średni RMS, układ 3 niższy szczyt Joint; nie przesądza to o wyborze. P4.3: PackageBenchmark_STD_20261212_213825_851.csv i SER_20261212_213826_045.csv z JSON (schema 3, Release, .NET 10.0.10, ToolLayout=1, OptimizePackages=true, PhaseBalanceMode=null, ApplicationVersion ad40cf8 z lokalnymi zmianami). Porównano z wejscie/PackageBenchmark_STD_20261211_125449_552.csv i SER_20261211_125449_746.csv z archiwum. STD 488 taktów/3707 operacji, SER 1124 taktów/15655 operacji, 10028 identycznych pól po wyłączeniu PlanningMs. K0 nadal P3.

# Archiwum ścieżki M — stan bazowy f9b53c9

Poniższy zapis jest zachowany dla odtwarzalności. Dawne cele, następne etapy, polecenia i statusy odnoszą się wyłącznie do zamrożonej ścieżki M; nie obowiązują w ścieżce P. Historyczne oznaczenia P0/P1 w raportach M oznaczają odpowiednio dopuszczalność i dowód minimum, nie etapy P0/P1 nowej ścieżki.

# Benchmarki, testy i kryteria odbioru

Stan: M4B.2 (ostatni benchmark Release: M4B.2), 2026-12-10. Dokument opisuje metodę odczytaną z kodu oraz przyszły plan testów. Wyniki należy interpretować z uwzględnieniem dostępności źródłowych CSV/JSON; starsze zapisy bez archiwum pozostają historycznymi deklaracjami, nie ponownie zweryfikowanymi pomiarami. Nowych benchmarków podczas M0 nie uruchamiano.

## 1. Aktualny zestaw benchmarkowy

`OptimizationBenchmark.BuildTestCases()` generuje 109 unikalnych przypadków:

- Długości: 300, 993, 994, 1193, 1492,5, 2500 mm.
- Podziałki: 11,1; 22,2; 33,3; 44,4; 55,5; 66,6; 77,7; 88,8; 99,9 mm.
- Typy: P oraz T.
- Marginesy: standardowo 30,4 mm po obu stronach.
- Dodatkowy przypadek: 993 mm, marginesy 30,3 mm, podziałka 33,3 mm, typ T.
- Przypadek 1193 mm, marginesy 30,4 mm, podziałka 33,3 mm, typ T jest również dodawany wprost jako regresja, lecz usuwany jako duplikat przez `Distinct()`.

Liczba przypadków: 6 * 9 * 2 + 1 = 109. Nie jest to pełne pokrycie zakresu technologicznego. Od M1E aktualny przycisk benchmarku używa ustawienia checkboxa seratacji.

## 2. Tryby i obecna metodologia

Od M2C tryb Hybrid bez balansu w Run, schema 3: 39 kolumn, dodatkowo ArcMinimumCycles i ArcSolutionUsed (puste w pozostałych trybach Run). ArcCover pozostaje osobnym schema 1 (21 kolumn).

- `RunBaseline(reportPath, optimizePackages: false/true)`: legacy bez/z optymalizacją pakietów. Symulacja czterech detali i wydzielenie okresu między kolejnymi cięciami; walidacja okresu.
- `Run(reportPath, phaseOnly: false)`: pełny model referencyjny, domyślnie także drugi etap balansu, jeśli potrzebny; balanceReference: false wyłącza drugi solve.
- `phaseOnly: true`: model fazowy; opcjonalne `balanceFixedPhases` i `refineGlobalBalance`.
- Historycznie od M1C `MainWindow.RunFuzzTestButton_Click`: `Run(reportPath, phaseOnly: true)` (opcjonalny balans i unlimited wyłączone); zapis `GeometryBenchmark_*.csv` oraz towarzyszącego JSON konfiguracji. Poprzedni tryb unlimited pozostaje dostępny w kodzie benchmarku.
- W M1E/M1F przycisk przełączał pełną referencję/fazowy przez kod. Od M1G wybiera sześć trybów w ComboBox: Phase, Reference, FixedBalance, GlobalBalance, Unlimited, ReferenceBalance. STD/SER wg checkboxa. JSON schema 2 zapisuje parametry uruchomienia, konfigurację maszyny i wersje.
- Próg klasyfikacji `SLOW`: ponad 2 s. Od M1G PlanningSeconds obejmuje generowanie operacji, kandydatów i optymalizację, TotalSeconds dodatkowo walidację, ValidationSeconds to różnica. Zapis CSV poza czasem przypadku.
- Od M1G P0OK wymaga rozwiązania, pokrycia i walidacji, P1OK dodatkowo CycleCountOptimal. Balans i unlimited nie wpływają na P1. INFEASIBLE, UNKNOWN i MODEL_INVALID rozdzielone; SLOW to poprawny plan z dowodem powyżej 2 s.

Raport CP-SAT zapisuje m.in. parametry detalu, liczbę operacji i kandydatów, liczbę taktów, takty wspólne, pozycję gilotyny, statusy, wynik balansu, czasy, pokrycie operacji, klasyfikację, błędy oraz liczby STD/SER w kolejnych taktach i od M1F ReferenceFallbackUsed. Raport legacy zawiera także minimalny/maksymalny przesuw oraz osobne wyniki walidacji. Od M1G 37 kolumn także przy wyjątku; dodano P0OK, P1OK, PlanningSeconds, ValidationSeconds, TheoreticalMinimumCycles, PeriodTicks, MinDisplacement, MaxDisplacement, PhaseTicks i CutPhaseTicks. Legacy bez zmian.

## 3. Historyczne wyniki i ograniczenia porównania

W poprzednich pracach powstawały raporty fazowe, balansu ustalonych faz, globalnego balansu i trybu bez limitu z 2026-12-07. Raportów CSV nie udało się odczytać w bieżącym etapie, dlatego nie wpisujemy liczbowych statystyk czasowych ani liczby uzyskanych optimum. W szczególności nie twierdzimy, że osiągnięto 109/109 optimum.

Wyniki sprzed wprowadzenia limitu przesuwu 900 mm odnoszą się do niepełnego modelu technologicznego i nie są dowodem optimum dla nowego modelu. Mogą stanowić materiał porównawczy po oznaczeniu wersji modelu i konfiguracji. Po M1 należy utworzyć nowy punkt odniesienia w C#. Kontrolę wykonaną poza aplikacją opisuje sekcja 7.

## 4. Testy obowiązkowe po M0

Testy realizować na małych instancjach z niezależnym oczekiwanym wynikiem oraz pełnym zestawie regresji. Przykładowe przypadki do implementacji:

| Obszar | Przypadki |
|---|---|
| Zakres wejściowy | L = 300 i 2500 oraz wartości spoza zakresu; wszystkie 9 podziałek i wartości niedozwolone; marginesy asymetryczne, stały ML i powiększany MP. |
| Geometria STD | Dokładne wielokrotności podziałki, reszta podziałki, jeden otwór, brak otworów, niezależne oczekiwane współrzędne. |
| Geometria SER | Typ P/T, margines tuż poniżej progu, na progu i ponad progiem; filtr krawędzi 3,5 mm; offset +5,55 i przykładowo +5,50 mm wraz z właściwym znakiem fazy. |
| Konfiguracja | Tryb 32 STD i 16 SER + 16 STD; poprawne pozycje narzędzi; rzeczywisty zakres gilotyny; brak pliku JSON, starszy plik bez nowej właściwości, nieprawidłowa wartość limitu przesuwu. |
| Przesuwy | 0 mm (odrzucony), ujemny (odrzucony), 0,01 mm (dopuszczalny z punktu widzenia limitu), 899,99; 900,00; 900,01 mm (ostatni odrzucony). Także cykliczny odstęp między ostatnią a pierwszą fazą. |
| Dolna granica | Długości 894/894,01 i 1794/1794,01 mm przy rzazie 6 mm i limicie 900 mm. Sprawdzać dolną granicę, nie zakładać, że jest osiągalna w rzeczywistej geometrii. |
| Stemple | Każdy z 32 bitów, wszystkie 32 jednocześnie, prawidłowe strefy, niedozwolone maski w konfiguracji o mniejszej pojemności. |
| Operacje | Brakująca operacja, dodatkowa, powtórzona, konflikt jednego stempla, niepusta faza wymagająca odrębnej operacji. |
| Cięcie | Brak cięcia, dwa cięcia, cięcie bez stempli, błędna pozycja lub faza, pozycja na obu końcach zakresu i tuż poza nim. |
| Optymalność | Małe instancje z niezależną enumeracją; osiągnięcie udowodnionej dolnej granicy; rozwiązanie dopuszczalne bez dowodu; udowodniona niewykonalność; brak rozstrzygnięcia. |
| Rotacja PLC | Cięcie w pierwszej, środkowej i ostatniej fazie; zachowanie przesuwów cyklicznych; pierwszy przesuw niezerowy; suma przesuwów T. |
| Balans | Zmiana przypisań lub faz nie narusza twardych ograniczeń i nie zwiększa optimum taktów. |

Przypadek konstrukcyjny do testowania modelu fazowego: co najmniej jedna faza potrzebna do zachowania odstępu <= Dmax nie wnosi unikalnej operacji do pokrycia. Sprawdzić, czy wszystkie wybrane fazy mogą otrzymać odrębne operacje oraz czy rekonstrukcja nie usuwa faz niezbędnych dla przesuwu. Testować również przypadek, w którym takie przypisanie jest niemożliwe.

## 5. Docelowe metryki

Każdy raport powinien zawierać identyfikator commita/wersji, konfigurację maszyny (w tym limit przesuwu), tryb STD/SER, algorytm i parametry, wersję środowiska/OR-Tools, opis sprzętu oraz warunki pomiaru (np. Release, rozgrzewka, liczba powtórzeń, liczba wątków, seed jeśli stosowany).

Dla każdego przypadku rozdzielać:

- Wynik geometrii, przesuwów, cięcia, niepustych taktów oraz całkowitą dopuszczalność.
- Liczbę taktów, udowodnioną dolną granicę i sposób uzyskania dowodu optimum (solver, osiągnięta granica lub dokładny algorytm).
- Status braku rozwiązania: udowodniona niewykonalność, timeout/brak rozstrzygnięcia, błąd danych lub błąd programu.
- Czasy generowania, modelowania, solvera/algorytmu, odtworzenia harmonogramu, walidacji i całości. Osobno opcjonalny balans.
- Minimalny i maksymalny przesuw (również cykliczny), liczbę operacji, pozycję gilotyny, liczbę taktów wspólnych, obciążenie całkowite i opcjonalne wskaźniki symetrii.

Zbiorczo raportować liczbę poprawnych harmonogramów, udowodnionych minimów, niewykonalności, przypadków nierozstrzygniętych i błędów; medianę, P95, P99, maksimum i liczbę przypadków ponad 2 s. Wyniki porównywać przy identycznej konfiguracji i wymaganiach, nie mylić czasu obliczeń z czasem produkcji.

## 6. Kryteria odbioru

- Żaden niepoprawny technologicznie harmonogram nie może zostać zaakceptowany.
- Każdy akceptowany plan produkcyjny musi mieć udowodnioną minimalną liczbę taktów.
- Opcjonalny balans może pozostać nieoptymalny, ale nie może pogorszyć dopuszczalności ani liczby taktów.
- Niewykonalność musi być udowodniona, jeśli jest tak klasyfikowana; w przeciwnym razie raportować brak rozstrzygnięcia.
- Cel wydajnościowy ok. 2 s nie jest wymogiem odrzucenia dłużej liczonego udowodnionego optimum. Politykę czasu oczekiwania uzgodnić przed wdrożeniem.
- Nie wycofywać algorytmu referencyjnego przed weryfikacją następcy na tych samych wymaganiach.

## 7. Niezależna kontrola po M0

**8 grudnia 2026 r.** Dla parametrów z `1505788` przeliczono 109 różnych przypadków `BuildTestCases()` w Pythonie, w tickach 0,01 mm. Użyto wartości domyślnych z [MACHINE.md](MACHINE.md), SER włączonej i `Dmax = 900 mm`. [Wyniki porównawcze w CSV](benchmarks/Mostostal_regresja_109.csv) zawierają po jednym wierszu na przypadek. Nie uruchamiano WPF ani solvera C#.

| Sprawdzenie | Wynik |
|---|---:|
| Zgodność minimum pokrycia z cięciem, model binarny MILP i algorytm łukowy | 109/109 |
| Odtworzono niepuste fazy, poprawne operacje i jedno cięcie przy zachowaniu limitu | 109/109 |
| Suma liczby taktów dla pojedynczego okresu każdego przypadku | 1027 |
| Największy przesuw w znalezionych wariantach | 533,80 mm |

**Jak powtórzyć sprawdzenie**

1. Wyliczyć geometrię w tickach z długości i marginesów. Wygenerować pary operacja–stempel, pogrupować według dodatniej fazy modulo `T`. Zachować listę dostępnych narzędzi i fazy, dla których istnieje pozycja noża.
2. Zminimalizować liczbę wybranych faz przez MILP (SciPy 1.17.0, HiGHS, zmienne binarne, zerowa względna luka). Wymagać pokrycia każdej operacji i co najmniej jednej fazy z możliwością cięcia. Porównać wynik z niezależnym minimum przedziałowym z [sekcji 9](OPTIMIZATION.md). Obie procedury korzystają z tych samych założeń geometrii.
3. Dla wariantu MILP przydzielić po jednej różnej operacji do każdej wybranej fazy przez skojarzenie. Pozostałe operacje przydzielić pojedynczo. Wybrać jedno dopuszczalne cięcie. Sprawdzić niepuste maski, zgodność operacji i stempli, kolejność fizyczną, granicę okresów oraz zakres i fazę cięcia. Dodatkowo odtworzyć z masek pozycje i porównać ich liczności z ponownie obliczoną geometrią.
4. We wszystkich 109 przypadkach już pierwszy sprawdzony wariant MILP osiągnął dolną granicę i przeszedł kontrole. Wystarcza to do wykazania minimalnej liczby taktów dla tych danych w odtworzonym modelu. Nie gwarantuje powodzenia pierwszego wariantu przy innych parametrach, w szczególności bez SER. W CSV porównywać K i poprawność, dopuszczając inne fazy, maski i maksymalny przesuw przy remisie.

## 8. Regresje, które rozróżniają modele

W poniższych przypadkach obowiązują wartości domyślne maszyny, `Dmax = 900 mm`, rzaz 6 mm, typ T i wyłączona SER. Marginesy są równe. Dla G01 sprawdzamy tylko geometrię. Wszystkie wartości długości w tabeli są w mm.

| ID | L | ML = MP | Podziałka | Oczekiwany wynik |
|---|---:|---:|---:|---|
| G01 | 360,50 | 30,40 | 99,90 | Cztery osie STD na 30,40, 130,30, 230,20 i 330,10. Wykrywa ryzyko `Floor` na `double`. |
| D01 | 894,00 | 440,00 | 33,30 | Jedna operacja, jeden takt i przesuw dokładnie 900,00. Istnieje prawidłowe cięcie. |
| D02 | 894,01 | 440,00 | 33,30 | Jedna operacja i okres 900,01. Dwa niepuste takty są niemożliwe. Pełny model niewykonalny. |
| D03 | 895,00 | 420,00 | 33,30 | Osie STD 441,70 i 475,00. Pokrycie bez limitu wymaga jednego taktu. Pełne minimum to dwa takty. |
| D04 | 895,00 | 440,00 | 33,30 | Jedna operacja i okres 901,00. Brak planu zgodnego z P0. Samodzielne cięcie nie jest rozwiązaniem. |

D01–D04 sprawdzono niezależnie przez enumerację wszystkich 32 lub 32² przypisań. W D03 przykładowe fazy fizyczne 23,55 i 458,35 dają przesuwy 434,80 i 466,20. Dopuszczalna pozycja noża dla fazy 458,35 wynosi 2263,35. Po rotacji kończącej się cięciem pierwszy przesuw wynosi 466,20. Wynik `K = 2` osiąga granicę `ceil(901/900)`.

**Próby ujemne dla przypisań** w małym sztucznym grafie, niezależnie od geometrii maszyny

- Fazy A, B i operacje 1, 2. A może wykonać 1 i 2, B tylko 2. Przydział obu operacji do A opróżnia B. Poprawne przypisanie A→1, B→2 zachowuje obie fazy.
- Fazy A, B, C i operacje 1, 2, 3. A i B mogą wykonać wyłącznie 1. C może wykonać 2 i 3. Mimo pełnego pokrycia nie istnieje przydział obsługujący wszystkie trzy fazy. Odrzucić ten wybór faz, a o całym problemie rozstrzygać po sprawdzeniu pozostałych możliwości.

## 9. Kolejność wykonywania testów

- **M1A–M1D.** Oddzielić zachowanie kodu od oczekiwań technologicznych. Dla prostych zmian wystarczy kompilacja i sprawdzenie ręczne; dla geometrii i harmonogramów wybrać istotne regresje, łącząc podobne przypadki. Starszy JSON i własny limit sprawdzono w M1B. Oryginalny fallback błędnego JSON zachowano świadomie; pełny obieg granicy noża z dwiema cyframi po przecinku pozostaje do potwierdzenia.
- **M1E–M1G.** D01–D04, małe instancje z enumeracją, 109 przypadków SER i osobna seria STD. Wykonywać referencję bez obowiązkowego balansu, osobno mierzyć poprawę lokalną i globalną. Wiersz wyjątku musi mieć tyle samo pól co nagłówek.
- **M2–M3.** Zaplanować 10 000 powtarzalnych lekkich testów geometrii, transformacji faz i walidacji. Zapisać seed oraz parametry pierwszej rozbieżności. Na reprezentatywnym podzbiorze porównać z pełnym CP-SAT, w małych przypadkach także z enumeracją. Nie zakładać, że każda kombinacja parametrów ma rozwiązanie.
- **M4–M6.** Ponawiać walidację po zmianie faz, balansie i rotacji. Przed odbiorem sprawdzić również symulację WPF z błędem i bez dowodu P1. Raport ma rozróżniać wynik poprawny, nierozstrzygnięty, niewykonalny i błąd programu.

## 10. Wyniki testów jednostkowych

### M1A — 2026-12-08

Kod testów: [ba48308](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/ba48308efdce689cd9a2e5c5c6441e9819849e62). Użytkownik uruchomił testy w Visual Studio i zgłosił wynik 2/2 Passed.

| Test | Oczekiwany wynik | Status |
|---|---:|---|
| `ToTicks(5.55)` | 555 | Passed |
| `PositiveModulo(-550, 1110)` | 560 | Passed |

Środowisko: xUnit 2.9.3, `net10.0-windows`, bezpośrednia referencja do aplikacji WPF. Nie zmieniono kodu produkcyjnego. Nie wykonywano nowych benchmarków solverów ani pełnej regresji geometrii. Wynik pochodzi z lokalnego uruchomienia zgłoszonego przez użytkownika, nie z CI. M1A zakończony. Lokalne rozwiązanie Visual Studio zawiera dodatkowe zależności; plik .slnx w repozytorium nie podlega synchronizacji w ramach tego etapu.

### M1B — 2026-12-08

Kod: [a0e297d](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/a0e297d0549e8f52951386d0c838290e2e17b6ea). Użytkownik zgłosił powodzenie obu nowych testów w oddzielnych uruchomieniach.

| Test | Oczekiwany wynik | Status |
|---|---|---|
| `Deserialize_LegacyJson_UsesDefaultMaxDisplacement` | 900 mm; zakres 1906,25–2790,75 mm zachowany | Passed |
| `Deserialize_CustomMaxDisplacement_UsesConfiguredValue` | 750,25 mm | Passed |

Nie potwierdzono jednoczesnego wyniku 4/4 po wszystkich zmianach, uruchomienia WPF ani nowych benchmarków. Nie dodawano testów plikowych Load() ani walidacji konfiguracji. Zachowano dotychczasowe zachowanie awaryjne. Kod F2 i ujednolicony zakres gilotyny zweryfikowano przez odczyt commita. M1B nie wprowadza ograniczenia przesuwu do modeli optymalizacyjnych.

### M1C — 2026-12-08

Kod: [1256c57](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/1256c5738af4d0c9247cc0771afc498d44a71f7e). Użytkownik potwierdził G01 (Passed), 7/7 przypadków parametryzowanych SER (progi P/T, offset +5,55/+5,50, krawędź 3,50/3,49 mm z testowymi offsetami +6,50/+6,51) oraz poprawność symulacji i testów manualnych (marginesy asymetryczne, jeden otwór, brak otworów). Zmian nie kompilowano poza środowiskiem użytkownika. Nie potwierdzono ponownego uruchomienia całego zestawu xUnit.

#### Regresja fazowa C#

Źródło: raport użytkownika `GeometryBenchmark_20261208_100512_754.csv` (109 wierszy danych), odczytany i przeliczony w rozmowie. Tryb `phaseOnly: true`, bez opcjonalnego balansu, SER włączona przez kod przycisku. Raport nie został dodany do repozytorium (commit obejmuje wyłącznie Markdown). Towarzyszący JSON, sprzęt, konfiguracja kompilacji i liczba wątków nie zostały potwierdzone.

| Metryka | Wynik |
|---|---:|
| Przypadki OK | 109/109 |
| CycleCountOptimal = true | 109/109 |
| CoverageOK = true | 109/109 |
| Błędy, brak rozwiązania | 0 |
| Operacje STD / SER | 3707 / 11 948 |
| Operacje łącznie | 15 655 |
| Takty łącznie | 1027 |
| Zakres liczby taktów | 4–18 |
| Suma TotalSeconds | 12,914 s |
| Min / mediana / średnia | 14 / 66 / 118 ms |
| P95 / P99 / maksimum | 413 / 536 / 896 ms |
| Przypadki > 2 s | 0 |

Porównanie po długości, obu marginesach, podziałce i typie z [referencją M0](benchmarks/Mostostal_regresja_109.csv): zgodność liczby operacji STD, SER i taktów we wszystkich 109 przypadkach. Tablice obciążeń mają długość równą liczbie taktów; nie wykazują pustych taktów ani przekroczenia 16 stempli w żadnej strefie. `TotalSeconds` nie obejmuje końcowej walidacji i zapisu CSV; suma nie jest pomiarem czasu całego uruchomienia. Wynik optimum dotyczy obecnego modelu fazowego. CSV nie zawiera wszystkich współrzędnych, masek ani przesuwów; nie potwierdza pełnego P0, w szczególności limitu Dmax. Nie badano tu balansu, pełnego modelu referencyjnego ani kompletnej serii bez SER. M1C odebrany; kolejne zadanie: M1D.

### M1D — 2026-12-08

Kod: [2bd32d5](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/2bd32d565ec5a644da81df2864d131b6ca8dab38) (HEAD po scaleniu: `a84ac7a`). Użytkownik potwierdził kolejno 3/3, 8/8 i 22/22 Passed w klasie `ProductionValidatorTests`. Dane testowe harmonogramów wyliczono niezależnie od solvera i generatora operacji.

| Grupa | Liczba przypadków | Wynik |
|---|---:|---|
| Przesuw cykliczny, limit 900/900,01/950 mm | 3 | Passed |
| Bit 31 przy 32/31 stemplach | 2 | Passed |
| Wszystkie 32 bity | 1 | Passed |
| Pusty takt i samodzielne cięcie | 2 | Passed |
| Jednotaktowe D01/D02 | 2 | Passed |
| Brakująca, nadmiarowa i powielona operacja | 3 | Passed |
| Niedodatni przesuw, rozbieżność z deltami i suma T | 4 | Passed |
| Liczba cięć, pozycja, nieruchomość i zakres gilotyny | 5 | Passed |
| **Razem** | **22** | **Passed** |

Przypadek cykliczny: L=927,31 mm, ML=440,01 mm, MP=450 mm, podziałka 33,3 mm, SER wyłączona, T=933,31 mm. Otwory 454,00 i 487,30 mm, stempel 16, delty 470,65 i 503,95 mm, przesuwy 900,01 i 33,30 mm, gilotyna 2373,57 mm. Przy Dmax=900 mm jedyny błąd dotyczy przesuwu przez granicę okresu; przy Dmax=900,01 mm plan jest poprawny.

Ręczna symulacja WPF i benchmark fazowy bez opcjonalnego balansu: OK według użytkownika. Nie przekazano nowego CSV ani JSON, dlatego nie przypisujemy M1D wyniku 109/109 ani statystyk czasu lub liczby taktów z M1C. Nie uruchamiano testów poza środowiskiem użytkownika; nie potwierdzono ponownego wykonania pełnego zestawu xUnit. Brak osobnego testu odwróconej kolejności delt; test samodzielnego cięcia sprawdza ValidatePeriod, nie wywołuje ValidateKnife. Wszystkie jednostkowe harmonogramy M1D dotyczą STD; SER sprawdzano w M1C i ścieżce benchmarkowej.

M1D odebrany w uzgodnionym zakresie. Dmax jest egzekwowany przez walidator, ale nie przez solwery. D01–D04 w pełnym modelu pozostają do weryfikacji M1E.

### M1E — 2026-12-08

Kod końcowy: [af5713a](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/af5713a03608ac59a1f5216bd04f0e2388c7d7c5). Użytkownik potwierdził kolejno 4/4, 7/7 i 12/12 Passed, po wzmocnieniu granicy ponownie 12/12. Testy: D01–D04 (4), RefineBalance z niepoprawnym/poprawnym wejściem i budżetem (3), wymuszone fazy z odstępem 900,01 mm wewnątrz i na granicy okresu przy limitach 900/900,01 (4), rzeczywisty balans z alternatywą naruszającą przesuw (1). Nie potwierdzono wykonania pełnego zestawu xUnit.

Przeanalizowane lokalne raporty CSV (bez opcjonalnego balansu; po 109 przypadków):

| Raport | Dowód P1 | Suma taktów | Suma TotalSeconds | Mediana | P95 | P99 | Max | >2 s |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| ReferenceBenchmark_STD_20261208_113710_314.csv | 105/109 | 416 | 88,195 | 0,165 | 4,469 | 10,213 | 10,372 | 10 |
| ReferenceBenchmark_SER_20261208_113856_611.csv | 109/109 | 1027 | 42,901 | 0,263 | 1,248 | 1,429 | 1,536 | 0 |
| ReferenceBenchmark_STD_20261208_114805_661.csv | 109/109 | 416 | 41,860 | 0,140 | 1,384 | 4,806 | 5,380 | 4 |
| ReferenceBenchmark_SER_20261208_114857_011.csv | 109/109 | 1027 | 43,444 | 0,265 | 1,270 | 1,527 | 1,541 | 0 |

Czasy w sekundach, percentyle interpolowane liniowo, suma czasów przypadków (bez walidacji i zapisu). Wszystkie 436 wierszy mają rozwiązanie, bez zgłoszonych błędów pokrycia/walidacji. STD: 3707 operacji; SER: 3707 STD + 11948 SER = 15655 operacji, 549 taktów wspólnych w końcowym raporcie. Cztery przypadki bez dowodu przed zmianą: L 1492,5 i 2500, P 11,1, typ P/T, odpowiednio 6 i 9 taktów. Po wzmocnieniu granicy komponentów wszystkie mają dowód. Suma czasu STD spadła o 52,5%; pojedyncze przebiegi nie są pomiarem powtarzalności. Pozostałe wolne przypadki STD: L 1492,5, podziałki 22,2 i 44,4, typy P/T (2,552–5,380 s), wszystkie z P1. SER zgodny sumarycznie z M0. 

Raporty przekazano w rozmowie, nie dodano ich do repozytorium (polecenie dotyczy Markdown). Brak towarzyszących JSON i fizycznych faz/przesuwów w CSV; poprawność P0 oparta na raportowanej walidacji, nie niezależnym odtworzeniu harmonogramów. Status Feasible może oznaczać dowód P1 bez dowodu balansu; w końcowych raportach po 105 Feasible i 4 Optimal, wszystkie z CycleCountOptimal=true. Klasyfikacja NO_SOLUTION nadal wspólna dla Infeasible i Unknown, do M1G. M1E odebrany; kolejnym etapem jest M1F.

### M1F — 2026-12-08

Kod [b40249d](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/b40249d4cfe2915e352de0cc4b846ff4429189dd). Użytkownik potwierdził 12/12 referencji i 1 celowo nieprzechodzący test fazowy przed zmianą, następnie 13/13 po skojarzeniu i Dmax, 15/15 po fallbacku, ponownie 15/15 po dodaniu diagnostyki. Trzy testy fazowe obejmują zachowanie faz potrzebnych do przesuwu oraz dwa przypadki braku skojarzenia (Infeasible i minimum pełne większe niż minimum relaksacji). Pełnego zestawu xUnit nie potwierdzono.

Porównanie końcowych raportów M1E z M1F (109 przypadków na tryb, bez opcjonalnego balansu, sekundy TotalSeconds):

| Raport | Dowód P1 | Suma K | Suma czasu | Mediana | P95 | P99 | Max | >2 s | Fallback |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| ReferenceBenchmark_STD_20261208_114805_661.csv | 109/109 | 416 | 41,860 | 0,140 | 1,384 | 4,806 | 5,380 | 4 | n/d |
| PhaseBenchmark_STD_20261208_123112_886.csv | 109/109 | 416 | 7,728 | 0,045 | 0,183 | 0,237 | 0,251 | 0 | 0 |
| ReferenceBenchmark_SER_20261208_114857_011.csv | 109/109 | 1027 | 43,444 | 0,265 | 1,270 | 1,527 | 1,541 | 0 | n/d |
| PhaseBenchmark_SER_20261208_123125_563.csv | 109/109 | 1027 | 12,748 | 0,068 | 0,410 | 0,441 | 0,449 | 0 | 0 |

Porównanie według długości, obu marginesów, podziałki i typu: 218/218 identycznych K i liczby operacji. Wszystkie wiersze fazowe CoverageOK=true, Classification=OK, CycleCountOptimal=true, ReferenceFallbackUsed=false, brak błędów walidacji. Statusy: STD 107 Feasible i 2 Optimal, SER 108 Feasible i 1 Optimal. Obciążenia: 3707 STD na tryb i 11948 SER w trybie SER; długości sekwencji, sumy operacji, niepustość i liczba taktów wspólnych zgodne z kolumnami. Takty wspólne SER: 551 zamiast 549, zmiana w 31 przypadkach, bez zmiany K. Nie optymalizowano balansu.

Model fazowy szybszy w 109/109 STD i 99/109 SER; sumarycznie 5,42x STD i 3,41x SER. Suma 218 przypadków spadła z 85,304 do 20,476 s (4,17x, 76,0%). Względem pierwszego M1E (131,096 s) przyspieszenie 6,40x. Wszystkie 218 przypadków poniżej celu 2 s. Czasy dotyczą pojedynczych przebiegów, bez końcowej walidacji/zapisu CSV; brak danych o rozgrzewce, sprzęcie, konfiguracji kompilacji, wątkach i towarzyszących JSON. Nie dodano CSV do repozytorium (commit tylko Markdown). Raport nie zawiera fizycznych faz/przesuwów: P0 na podstawie walidatora i spójności zapisanych danych, nie niezależnego odtworzenia harmonogramu. Nie gwarantuje wydajności dla innych konfiguracji. M1F odebrany; M1G ma ujednolicić raportowanie i pomiary. M2 pozostaje alternatywą do zbadania.

### M1G — 2026-12-08

Kod [82efb9d](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/82efb9d5f56f630b48b1cb0a511548ad42fe2ba7). Wprowadzono niezależną klasyfikację P0/P1, 37 kolumn dla każdego statusu i wyjątku, pomiary wraz z walidacją, fazy i przesuwy oraz wybór sześciu trybów w WPF. D01–D04 i celowy wyjątek podziałki 0 w raportach PhaseBenchmark_STD_20261208_124854_875.csv (29 kolumn), _132314_373.csv (37 kolumn, stoper zatrzymany zbyt wcześnie), _132614_356.csv (37 kolumn, poprawiony czas): 2 OK, 2 INFEASIBLE, 1 ERROR; bez fallbacku. D01: T=900, K=1, przesuw 900; D03: T=901, K=2. Nie dodano testów xUnit i nie zgłoszono ponownego pełnego uruchomienia xUnit po M1G.

Końcowe raporty (bez balansu, 109 przypadków każdy, czasy w sekundach, TotalSeconds obejmuje walidację):

| Raport | P0/P1 | K | Suma | Mediana | P95 | P99 | Max | >2 s | Max przesuw [mm] |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| PhaseBenchmark_STD_20261208_133036_686.csv | 109/109 | 416 | 7,447127 | 0,044172 | 0,174025 | 0,205003 | 0,206033 | 0 | 899,30 |
| PhaseBenchmark_SER_20261208_133049_270.csv | 109/109 | 1027 | 13,017608 | 0,071507 | 0,415832 | 0,443071 | 0,496068 | 0 | 555,00 |
| ReferenceBenchmark_STD_20261208_133136_912.csv | 109/109 | 416 | 41,803404 | 0,135778 | 1,494803 | 4,430504 | 4,866753 | 4 | 899,10 |
| ReferenceBenchmark_SER_20261208_133223_363.csv | 109/109 | 1027 | 45,148744 | 0,290066 | 1,279489 | 1,508423 | 1,588543 | 0 | 555,00 |

Sumy PlanningSeconds/ValidationSeconds: Phase STD 7,418208/0,028919, SER 13,000367/0,017241; Reference STD 41,796834/0,006570, SER 45,130610/0,018135. Faza 20,464735 s vs referencja 86,952149 s (4,25x, redukcja 76,5%). 436/436 P0OK i P1OK, 432 OK i 4 SLOW, 0 błędów, 0 fallbacków w 218 fazowych. 218/218 par zgodnych po K, liczbie operacji i TheoreticalMinimumCycles. STD 3707 operacji i 416 taktów; SER 15655 operacji i 1027 taktów, wspólne 549 fazowy / 545 referencja. K równe granicy w 79 STD i 37 SER (116/218). Niezależny odczyt CSV i przeliczenie w Pythonie potwierdziły wszystkie 37 pól w każdym wierszu, długość T, liczbę i zakres faz, dodatnie cykliczne przesuwy i sumę T, limit 900, min/max przesuw, fazę cięcia i kongruencję noża oraz zakres 1906–2790, niepustość, pojemność i sumy obciążeń, zgodność czasów. Nie ma masek ani identyfikatorów przypisań w CSV; pełną poprawność geometryczną ocenia walidator C#.

Metadane z jedynego dostarczonego PhaseBenchmark_SER_20261208_133049_270.csv.json: schema 2, Phase/SER, opcjonalny balans i unlimited wyłączone, Debug, OR-Tools 9.15.6755.0, runtime 10.0.10, 8 procesorów logicznych, ApplicationVersion 1.0.0+56bbfeb4763f1a5d90c6e2e3f975e7817d81359f (HEAD przed commitem M1G, nie identyfikuje lokalnego diff), T=L+6, Dmax=900, nóż 1906–2790, 32 stemple, SER 16, Pitch 33,3, offset SER 5,55. Pozostałe JSON nie dostarczone. W pierwotnym commicie raporty nie były dodane; w M2B zarchiwizowano dwa raporty Phase M1G, zob. [archiwum](benchmarks/README_M2B.md). Pojedyncze przebiegi bez kontrolowanej rozgrzewki, powtórzeń i pomiaru Release; brak potwierdzenia pozostałych czterech trybów balansu. Legacy bez zmian. M1G i M1 odebrane; następny M2A.

### M2A — 2026-12-08

Kod [0ecf57c](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/0ecf57c54164ec3f9a478559ef408772d9d06d7c). Użytkownik potwierdził najpierw 3 Passed, potem 7 Passed dla nowych testów M2A. Testy znajdują się w `Z25023_Mostostal_Ciecie.Tests/Optimization/`.

| Klasa testowa | Przypadki | Zakres | Wynik zgłoszony |
|---|---:|---|---|
| ModularPhaseTransformTests | 3 | T/s=99900/3330, 100000/3330, 3330/3330; N=30, 10000, 1; trzy wybrane klasy reszt, wszystkie indeksy, transformacja odwrotna, krok narzędzia, zawijanie indeksu | 3/3 Passed |
| OperationArcGeneratorTests | 4 | L=993/994, STD/SER, typ T, marginesy 30,4 mm i podziałka otworów 33,3 mm; pełna równość krotek PhaseTicks i OperationAssignment (Id, Kind, PunchIndex, CycleOffset), unikalność i przynależność punktów łuku | 4/4 Passed |

Dla STD L=993 liczba punktów łuku jest mniejsza niż liczba dostępnych stempli (30 vs 32), z zachowaniem przypisań alternatywnych. W trybie SER obie strefy mają po 16 stempli, uwzględniono offset wynikający z domyślnej MachineConfig. Nie potwierdzono ponownego wykonania pełnego zestawu xUnit ani benchmarku łukowego. Nie uruchamiano testów samodzielnie poza środowiskiem użytkownika. Nie przypisujemy M2A wyniku 109/109 ani statystyk czasowych; generator nie jest jeszcze podłączony do benchmarku lub WPF. Wynik M1G pozostaje punktem odniesienia. M2A odebrany; kolejnym etapem jest M2B — dokładne minimum pokrycia z cięciem i weryfikacja małą enumeracją.

### M2B — 2026-12-08

Kod [685c32e](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/685c32e037c5c60bd2e23b39f27f15945732fcd7). Testy M2B: 5 liniowych, 6 kołowych, 1 grupowania, 6 z cięciem, 1 niezależnej enumeracji 300 instancji (ziarno 12345, N=1/4/5, okres 2N, skok 2). Wszystkie zgłoszone jako Passed przez użytkownika; łącznie z 7 M2A: 26 przypadków xUnit. Nie uruchamiano testów samodzielnie poza środowiskiem użytkownika.

Raporty oryginalne (21 kolumn) i porównawcze Phase M1G (37 kolumn): [opis i pliki](benchmarks/README_M2B.md). RunArcCover: PlanningSeconds obejmuje BuildRequiredOperations, OperationArcGenerator, SolveWithCut i BuildPhysicalPhases. ValidationSeconds obejmuje niezależne porównanie przypisań z CycleCandidateGenerator, pokrycia, synchronizacji cięcia oraz Dmax. Zapis CSV poza TotalSeconds. COVER_OK nie wymaga DisplacementOK i nie potwierdza pełnego P0/P1. Porównanie przypadek do przypadku po Length, MarginLeft, MarginRight, Pitch, Type, osobno STD/SER.

| Metryka | STD | SER |
|---|---:|---:|
| Przypadki | 109 | 109 |
| COVER_OK / AssignmentsOK | 109/109 | 109/109 |
| Operacje | 3707 | 15655 |
| Suma LB_arc | 401 | 1027 |
| Suma pełnego K Phase M1G | 416 | 1027 |
| LB_arc = K* | 94 | 109 |
| DisplacementOK | 48 | 109 |
| Max przesuw [mm] | 1132,2 | 510,6 |
| Błędy | 0 | 0 |
| Suma PlanningSeconds [s] | 0,0652793 | 0,0776417 |
| Suma ValidationSeconds [s] | 0,2253351 | 0,3208747 |
| Suma TotalSeconds [s] | 0,2906144 | 0,3985164 |
| Mediana planowania [ms] | 0,1603 | 0,5871 |
| P95 planowania [ms] | 1,2762 | 1,6434 |
| Max planowania [ms] | 24,0365 | 4,3917 |
| Phase M1G PlanningSeconds [s] | 7,4182078 | 13,0003667 |
| LB_arc > / = / < LB_CP | 28 / 68 / 13 | 72 / 37 / 0 |
| max(LB_arc, LB_CP) = K* | 107 | 109 |

Suma planowania 0,142921 vs 20,4185745 s (~143x); to relaksacja vs pełne rozwiązanie, nie porównanie dwóch pełnych optymalizatorów. 157 przypadków z poprawnym przesuwem i LB_arc=K*, 46 z LB_arc=K* lecz Dmax naruszonym, 15 z LB_arc<K*. Tylko dwa przypadki (L=1193, marginesy 30,4, HolePitch=77,7, typ P/T, STD) pozostają z max granic 3 i K*=4. Niezależnie przeliczono 218 okresów, liczbę faz, dodatnie cykliczne przesuwy, ich sumę, raportowany max i DisplacementOK, fazę cięcia i kongruencję noża, zakres 1906–2790 oraz spójność pomiarów. Porównano 218 kluczy z oryginalnymi Phase M1G. Brak fizycznych masek i gotowych przydziałów w CSV. Brak JSON ArcCover; nie można potwierdzić identycznych konfiguracji/warunków pomiaru, jednorazowe przebiegi. M2C ma ustalić skuteczność pełnej ścieżki.


### M2C — 2026-12-09

Kod [813a409](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/813a4098005e00ea8f134d05720d31f71ad4dc2b). 11 nowych przypadków xUnit: 2 rekonstrukcji STD/SER, 4 Arc D01–D04, 4 Hybrid D01–D04, 1 wzmocnienia granicy dla L=1193 i pitch=44,4 (Phase/Reference). Użytkownik potwierdził Passed, 37 przypadków M2 łącznie. Wydzielenie PhaseCycleBuilder bez nowego testu. Nie uruchamiano testów samodzielnie poza środowiskiem użytkownika.

[Archiwum czterech CSV i czterech JSON](benchmarks/README_M2C.md). Wszystkie 436 wierszy mają 39 kolumn. Dane ponownie odczytano z obiektów Git i przeliczono, porównano K po kluczu geometrycznym, sprawdzono cykliczne przesuwy i kongruencję noża.

| Metryka | Phase STD | Hybrid STD | Phase SER | Hybrid SER |
|---|---:|---:|---:|---:|
| Przypadki | 109 | 109 | 109 | 109 |
| P0OK / P1OK | 109/109 | 109/109 | 109/109 | 109/109 |
| Suma taktów | 416 | 416 | 1027 | 1027 |
| Suma operacji | 3707 | 3707 | 15655 | 15655 |
| ArcSolutionUsed=True | nie dotyczy | 48 | nie dotyczy | 109 |
| ReferenceFallbackUsed=True | 0 | 0 | 0 | 0 |
| TheoreticalMinimumCycles=Cycles | 79 | 107 | 37 | 109 |
| Suma PlanningSeconds [s] | 10,8471787 | 4,3038453 | 15,8187948 | 0,1851071 |
| Suma TotalSeconds [s] | 10,8803002 | 4,3108722 | 15,8360398 | 0,2035177 |
| Max PlanningSeconds [ms] | 1274,0436 | 238,5686 | 779,0401 | 5,9977 |
| Max TotalSeconds [ms] | 1295,8041 | 238,6605 | 779,3832 | 6,2730 |
| Suma BalanceScore | 117659 | 119383 | 16492 | 18981 |

Przyspieszenie sumy PlanningSeconds 5,94x (STD 2,52x, SER 85,46x), 218/218 par z identycznym K. Bez CP-SAT 157/218 (72,0%). Połączona granica równa K w 216/218. Wszystkie wyniki z jednej serii Debug, bez powtórzeń, bez balansu; JSON ApplicationVersion wskazuje c93f971, bazę lokalnego kodu przed commitem M2C. Nie jest to dowód gwarancji 2 s ani dowód poprawności w całym zakresie. M3A: testy różnicowe i kontrolowany Release, warm-up, powtórzenia, mediany/P95/P99/max, pomiar alokacji, trudne przypadki, diagnostyka fallbacku. W dokumentacji M1F i części M1G nie zarchiwizowano wszystkich raportów; dokładne historyczne liczby z brakujących plików nie są niezależnie potwierdzone. Nie używać ich jako nowych pomiarów.


### Niezależna weryfikacja M2C — 2026-12-09

Źródło: [Audyt M2C z 9 grudnia 2026](audits/AUDIT_M2C_20261209.md) (§4–7), [weryfikacja_m2c.py](audits/weryfikacja_m2c.py). Audyt wykonany poza repozytorium, bez uruchamiania WPF/xUnit. Weryfikator korzysta z biblioteki standardowej Python 3.10+; odczytuje oryginalne CSV (kontrola Git SHA, więc nie konwertować zakończeń wierszy) i JSON:

```text
python docs/audits/weryfikacja_m2c.py docs/benchmarks
```

Weryfikacja konstruktywna 436/436 wierszy: niezależna geometria, fizyczne fazy i przypisania, odtworzenie masek zgodnych z obciążeniami, Dmax i cięcie. Dowód istnienia, nie potwierdzenie identyczności indywidualnych masek aplikacji. 203/218 LB_arc=K, max trzech granic=K w 216/218. Dla pozostałych dwóch STD (L=1193, marginesy 30,4, pitch=77,7, P/T) enumeracja 955860 trójek na przypadek: 64 pokrywające operacje, 32 dopuszczające cięcie, 0 spełniających Dmax. K=4 zweryfikowane konstruktywnie. W rezultacie wszystkie 218 minimów potwierdzone niezależnie od deklaracji CP-SAT.

109 etykiet STD to 55 różnych geometrii (P/T nie zmienia STD), SER 109. Obecny zestaw ma zatem 164 różne geometrie w obu trybach. 61 STD z Phase to 4,240318 s z 4,4889524 s łącznego planowania Hybrid (ok. 94,5%). 46 z nich ma LB_arc=K, lecz zapisany wybór faz nie spełnia Dmax; 15 wymaga większego K. Nie wynika z tego, że wszystkie warianty pokrycia naruszają Dmax. CSV nie rejestruje konkretnego powodu null w Arc. Największy potencjalny zysk należy najpierw profilować na ścieżce STD z CP-SAT. Szybka SER nie uzasadnia sama w sobie przebudowy generatora.

### Plan M3 po audycie — aktualizacja po M3A.3

- M3A.1 zamknięty analitycznie, testu Dmax 900→901 ani testów arbitralnej LB nie dodano: kontrakt stałej konfiguracji i kontrolowanej instancji planowania. M3A.2 zamknięty w uzgodnionym zakresie wspólnej walidacji wyniku; dane produktu waliduje aplikacja nadrzędna, bez nowych testów jednostkowych.
- M3A.3 zakończony w wykonanym zakresie (szczegóły niżej); 110 porównań z Reference bez LB_arc, niezależna mała enumeracja STD, 10 000 prób przypisań łukowych i celowany fallback Phase.
- M3A.4: x64 Release bez debuggera, SHA i konfiguracja, cold/warm, liczba prób, seed/workery, naprzemienne lub losowe bloki pomiarowe. Raport mediany, P95, P99 z odpowiednią liczebnością, maksimum i wszystkich >2 s; zachować surowe wiersze z błędami. Protokół audytu jest punktem odniesienia, nakład powtórzeń dostosować do kosztu i wiarygodności statystyki. Mierzyć zarządzane alokacje; szczegółową pamięć natywną tylko przy zidentyfikowanej potrzebie. Pomiar przygotowania, Arc, LB, rekonstrukcji, budowy modelu i solve obu CP oraz końcowej P0; osobno I/O i opóźnienie UI. Referencję bez LB uruchomić także jako dłuższą serię dowodową.
- M3B: wspólny budżet/anulowanie i jawna polityka po przekroczeniu 2 s; brak P1 nie jest wynikiem gotowym do produkcji. Nie zastępować celu <2 s samym percentylem. Dopuszczalne optymalizacje dopiero po profilu, z powtarzalną korzyścią i niezależnym potwierdzeniem P0/P1. Nie zmieniać historycznych CSV.

Kryteria szczegółowe w ROADMAP.md; audyt nie zastępuje kwalifikacji gotowej receptury ani odbioru technologicznego.


### M3A.1 i M3A.2 — 2026-12-09

Kod M3A.2: [f118866](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/f1188663af978f2df021a3d6b76c63061a06964d). Użytkownik potwierdził lokalną weryfikację kolejnych trzech kroków (wydzielenie ValidateResult, kontrole przed maską, wspólne wyjście Hybrid) jako OK. Nie dostarczono nowych CSV/JSON ani dokładnych liczników testów; nie dopisujemy wyników 218/218 czy nowych czasów na podstawie samego potwierdzenia. Historyczny punkt odniesienia M2C pozostaje bez zmian. Nie dodano nowych testów xUnit. M3A.1 oceniony na podstawie kodu i kontraktu użytkownika, nie wykonania regresji zmiany Dmax.

Od tego commita Run wywołuje publiczny ProductionValidator.ValidateResult zamiast prywatnej kopii; CheckOperationCoverage pozostaje osobno. Hybrid wykonuje tę samą fizyczną kontrolę również przed zwróceniem każdego HasSolution, więc PlanningSeconds obejmuje końcowe P0 w Hybrid, a ValidationSeconds zewnętrzną powtórną kontrolę plus coverage. TotalSeconds obejmuje obie; nie zmieniono 39 kolumn schema 3. Błąd wewnętrznej walidacji Hybrid jest wyjątkiem i klasyfikacją ERROR w benchmarku, nie Infeasible ani zwykłym VALIDATION_ERROR z kontroli zewnętrznej. Dla Phase/Reference walidacja pozostaje zewnętrzna w Run. Przy porównaniu M2C–M3A.4 odnotować różnicę zakresu i nie traktować jej automatycznie jako regresji czasu solvera.

Plan po M3A.2 (zrealizowany poniżej): najpierw automatyczne, deterministyczne porównania Hybrid z pełnym Reference bez LB_arc i bez balansu. Sprawdzić rzeczywiste P0 i dowód P1, porównywać K i rozstrzygnięcia, nie dokładny wybór faz. Stopniowo rozszerzyć o reprezentatywne dane i niezależną małą enumerację, nie powielać ręcznie istniejących przypadków. Testy spoza kontraktu produktu nie są głównym celem; wymuszone sztuczne grafy/fallback wyraźnie oddzielić od rzeczywistych zleceń.


### M3A.3 — 2026-12-09

Kod testów [3e562b4](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/3e562b48d3c49161e6d2a13ca0c016b8fe0711c0), tylko trzy pliki w Z25023_Mostostal_Ciecie.Tests/Optimization. Zgłoszone wyniki użytkownika:

| Test | Nowe przypadki xUnit | Zakres | Wynik |
|---|---:|---|---|
| HybridOptimizerTests.Optimize_MatchesIndependentReference | 10 | 5 geometrii (300, 993, 994, 1193, 2500 mm), STD/SER | 10/10 Passed |
| HybridOptimizerTests.Optimize_RandomGeometry_MatchesIndependentReference | 2 | 50 STD + 50 SER, seed 25023; L 300–2500 mm, marginesy 10–100 mm, 9 podziałek, P/T | 2/2 Passed, 100 porównań |
| HybridOptimizerTests.Optimize_MatchesExhaustiveSearch | 6 | STD, 1–3 otwory, długości 894 / 894,01 / 895 / 993 / 1800 / 2500 mm, niezależne przypisania do 32 stempli | 6/6 Passed |
| OperationArcGeneratorTests.Generate_RandomGeometry_PreservesPhysicalAssignments | 1 | seed 25024, 10 000 prób (5000 z SER włączoną, 5000 STD); co piąty okres wielokrotnością 3330 ticków, jedna operacja na detal | Passed, 622 ms |
| CpSatPhaseOptimizerTests.Optimize_WhenMatchingFails_UsesReferenceModel | 0 | 2 istniejące instancje, dodano asercję ReferenceFallbackUsed | Passed wg zgłoszenia ostatniego kroku |
| CpSatPhaseOptimizerTests.Optimize_WhenTimeLimitExceeded_UsesReferenceModel | 1 | L=895, ML=MP=420, P=33,3, maxSeconds:0, fallback do Reference, K=2 i P0/P1 | Passed wg zgłoszenia ostatniego kroku |

20 nowych instancji xUnit, 2 rozszerzone. W obu trybach porównania losowego użyto tego samego seedu i zakresu; marginesy 10–100 mm są tylko doborem testowym. W enumeracji stałe: rzaz 600 ticków, półrzaz 300, Dmax 90000, gilotyna 190600–279000, pozycje narzędzi (2*i-31)*1665; w próbach łuków dodatkowo offset SER 555 ticków. 110 porównań pełnych dotyczy wykonalnych zleceń, z Reference bez LB_arc i bez balansu (limit Reference 60 s wyłącznie w teście); oba wyniki muszą mieć P1, równe K, fizyczne P0 i zgodną liczbę przypisań. Współdzielą generator operacji/kandydatów i walidator, więc nie są całkowicie niezależnym dowodem geometrii. Niezależna enumeracja sześciu detali STD (1–3 otworów, wszystkie przypisania fizycznych stempli) obejmuje także niewykonalność; wykorzystuje stałe parametry domyślnej maszyny, niezależne ticki i wzory faz, Dmax oraz cięcie. Próby 10 000 dotyczą pojedynczej wylosowanej operacji na detal, a nie pełnego harmonogramu ani niezależnego wyznaczenia wszystkich osi STD/SER; potwierdzają fizyczne przypisania, offsety i unikalne fazy łuku. Nie są dowodem poprawności dla całej dziedziny wejść. Celowane testy awaryjne dotyczą Phase (w tym dotychczasowe sztucznie zawężone kandydatury); nie potwierdzono osobnego nowego testu bezpośredniego konfliktu stempli w Hybrid. Nie mnożymy testów bez wykazanej potrzeby; pozostałe ryzyka rozpatrzyć przy profilowaniu i integracji, nie deklarować ich jako przebadanych.

622 ms to zgłoszony czas jednego testu (średnio 62,2 µs na próbę wraz z generowaniem danych), nie kontrolowany benchmark ani czas planowania. Brak nowych CSV/JSON wydajnościowych. Kod produkcyjny bez zmian; nie uruchamiano testów samodzielnie poza środowiskiem użytkownika.

M3A.4 — najpierw punkt odniesienia w Release na istniejącym benchmarku Phase i Hybrid, STD/SER bez balansu i debuggera, z zachowaniem CSV/JSON i konfiguracji. Następnie kontrolowane powtórzenia cold/warm oraz profil etapów i wymuszonej ścieżki awaryjnej; zakres telemetrii dobrać do wyników, nie przebudowywać solverów przed pomiarem. PlanningSeconds Hybrid od M3A.2 obejmuje wewnętrzną fizyczną P0, TotalSeconds również zewnętrzną kontrolę benchmarku. Raportować P0/P1, K, medianę/P95/P99 z liczebnością, maksimum i wszystkie przekroczenia 2 s, rozróżniać Unknown/ERROR od Infeasible. Cel <2 s pozostaje bez zmian.


## M3A.4 — bazowy Release przed balansowaniem

## Wyniki
Każda seria: 109 etykiet; STD ma 109 unikalnych pełnych etykiet P/T, 55 geometrii bez P/T. SER 109 pełnych etykiet. P0/P1/CoverageOK True, Classification OK dla 436/436 wierszy; żadnych przekroczeń 2 s, błędów ani fallbacków Reference. Porównanie 218 par po pełnym wejściu: jednakowe K, N, liczba kandydatów i okres. STD: suma K=416, N=3707; SER: K=1027, N=15655. Zweryfikowano raportowane fazy, cykliczne odstępy 0<D<=900 mm, minimum/maksimum odstępu, zakres noża, kongruencję cięcia, liczby obciążeń i sumy operacji. CSV nie zawiera pełnych przypisań/masek — nie jest niezależnym dowodem wszystkich fizycznych operacji ani P1 dla dowolnego wejścia.

| Tryb | Suma Total [s] | Średnia [ms] | Mediana [ms] | P95 [ms] | P99 [ms] | Max [ms] | Suma Planning [s] | Suma Validation [s] | Suma Solver [s] |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Phase STD | 9.0268322 | 82.815 | 59.074 | 208.912 | 240.763 | 252.865 | 9.0003509 | 0.0264813 | 8.250983 |
| Phase SER | 15.3517823 | 140.842 | 88.148 | 477.261 | 601.279 | 702.491 | 15.3416556 | 0.0101267 | 14.8334277 |
| Hybrid STD | 3.7414160 | 34.325 | 14.920 | 128.862 | 180.618 | 235.328 | 3.7374453 | 0.0039707 | 3.5124829 |
| Hybrid SER | 0.0945717 | 0.868 | 0.702 | 2.023 | 3.050 | 3.682 | 0.0848735 | 0.0096982 | 0 |

Kwantyle liniowe, n=109 na serię (nie rozkład wielokrotnych pomiarów jednej instancji). TotalSeconds obejmuje benchmarkową walidację, PlanningSeconds Hybrid od M3A.2 również wewnętrzną P0. Łącznie Phase 24.3786145 s, Hybrid 3.8359877 s (6.355×); STD 2.413×, SER 162.330×. Maksimum Hybrid STD: L=2500, ML=MP=30.4, P=55.5, typ P; SER: L=2500, ML=MP=30.4, P=11.1, typ P. Pozostały orientacyjny budżet do 2 s w zmierzonym maksimum: 1764.6725 ms STD, 1996.318 ms SER — nie gwarancja. Hybrid: 48/109 STD i 109/109 SER ścieżka łukowa, 61 STD Phase, 0 Reference.

## Obciążenie przed balansowaniem

Dla każdego taktu n=StandardLoads+SerrationLoads. Sumy kosztu B=Σn² i dolnej granicy idealnie równego rozkładu liczone per detal i następnie sumowane. Dla N=qK+r: LB=(K-r)q²+r(q+1)². Granica nie uwzględnia ograniczeń geometrii, nie przesądza osiągalności. Stary BalanceScore ma inną definicję i nie jest porównywalny.

| Tryb | Takty | n=1 | n≤3 | Detale z n=1 | Detale z rozstępem ≤1 | Suma B | Suma LB |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Phase STD | 416 | 31 | 94 | 25 | 46 | 58937 | 53819 |
| Phase SER | 1027 | 13 | 70 | 8 | 3 | 288137 | 262313 |
| Hybrid STD | 416 | 38 | 108 | 28 | 47 | 63069 | 53819 |
| Hybrid SER | 1027 | 23 | 90 | 16 | 6 | 292597 | 262313 |
| Hybrid razem | 1443 | 61 | 198 | 44 | 53 | 355666 | 316132 |

Histogram Hybrid (przedziały tylko opisowe): 1–4:279; 5–8:238; 9–12:84; 13–16:413; 17–20:214; 21–24:83; 25–28:42; 29–32:90. Przykłady: STD 993/30.3/30.3/33.3 T: [28,1], K=2, N=29. STD 1193/30.4/30.4/11.1 P/T: [2,2,32,32,32,3], K=6, N=103. SER 1193/30.4/30.4/11.1 T: STD [0,0,0,3,2,2,16,16,16,16,16,16], SER [16,16,16,3,0,0,16,16,16,3,2,0], K=12, N=207. Wyrównanie idealne jest tylko granicą, nie potwierdzonym harmonogramem.


Surowe pliki, konfiguracja, SHA i ograniczenia: [README_M3A4.md](benchmarks/README_M3A4.md). M3A.4 zamknięty w ograniczonym zakresie, bez nowych zmian kodu; szczegółowe profilowanie po balansowaniu.


## Plan benchmarków M4 i M3B

Uzgodniona kolejność: M3A.4 (bazowy Release, zakończony) → M4A.1 (zakończony) → M4A.2 (zakończony) → M4B.1 (zakończony) → M4B.2 (zakończony) → M4B.3–M4B.5 → M3B.1 → M3B.2 → M5A/M5B → M6. Szczegółowe profilowanie, powtórzenia i decyzje wydajnościowe po wdrożeniu balansu; nie rozwijać minimalizacji K bez zmierzonej potrzeby. Uzgodniono miękki budżet 100 ms dla pojedynczego MCF wraz z LB, budową, odtworzeniem i walidacją; po przekroczeniu zachować bazę. Natywne Solve() nie ma udostępnionego limitu czasu/anulowania w C# v9.15. Produkcyjny wspólny termin/anulowanie w M3B.1. Cel całego procesu <2 s bez zmian; P0/P1 obowiązkowe, dowód optimum balansu opcjonalny.

Zatwierdzony B=Σ(STD_i+SER_i)² raportować osobno od starego BalanceScore. Dla każdej instancji P0/P1 i K, B przed/po, globalna LB i LB przy ustalonych fazach z poprawną semantyką, minimum/rozstęp obciążeń, takty n=1 i n≤3 (statystyki, nie progi), czas MCF, przeszukiwania faz, CP-SAT i walidacji, status/źródło dowodu oraz przyczyna zakończenia. Porównanie MCF z pełnym CP-SAT przy tej samej funkcji celu i identycznych fazach; oddzielić globalne szukanie faz od dokładnego przepływu. W M3B kontrolowany Release, cold/warm, powtórzenia, seed/workers, alokacje w potrzebnym zakresie, max i przekroczenia 2 s, fallback/anulowanie, raport kompletnej ścieżki z balansem. Szczegóły [BALANCING.md](BALANCING.md). Wyniki M4B i M3B nie zostały jeszcze zmierzone.

## M4A.2 — 2026-12-09

M4A.1 zakończony: zatwierdzono B=Σ(STD_i+SER_i)² jako jedyny główny cel opcjonalnego balansu (minimalizacja wariancji przy stałym N i K). M4A.2 zakończony w zakresie implementacji i benchmarku, kod [1757073](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/175707382e9b63b251589d8e01ec6110c082718b), 5/5 Passed według użytkownika, 218/218 P0/P1, 59/218 silniejszych granic geometrycznych, 54/218 bazowych planów z dowodem globalnego optimum B. Wyniki i ograniczenia: [README_M4A2.md](benchmarks/README_M4A2.md). M4B.1 zakończony w zakresie implementacji i trzech regresji, kod [1dab317](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/1dab3170b88a756534f3ddf60a7dd91e657719e7), HEAD po merge [363c956](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/363c956ce69777a5addc1711bd49bef3ba10c9fd). Użytkownik potwierdził 3/3 Passed: B 785→421, 637→625, 386→384; optimum ustalonych faz we wszystkich, globalne w A i C. Szczegóły: [README_M4B1.md](benchmarks/README_M4B1.md).

Schema 4 dla Run: `TotalLoadBalanceScore`, `IdealBalanceLowerBound`, `GeometricBalanceLowerBound`, `BalanceLowerBoundSeconds`. Granice tylko dla P0/P1; sprawdzane LB_ideal ≤ LB_geo ≤ B. TotalSeconds bez narzutu granic; czas łączny liczony per wiersz jako suma TotalSeconds i BalanceLowerBoundSeconds. ArcCover nadal schema 1. Brak zmian starej punktacji i ścieżki planowania. Dane Release: 109 STD i 109 SER, 12/47 silniejszych granic; globalne optimum B w bazie 48/6 przypadkach (idealna LB 46/6). Średnie czasy LB 0,620/0,188 ms, maks. 16,854/1,520 ms; maks. sumy czasu 203,785/3,654 ms. Brak przekroczeń 2 s w tej pojedynczej serii. Pełne surowe CSV+JSON i ograniczenia: [README_M4A2.md](benchmarks/README_M4A2.md).

## M4B.2 — porównanie ustalonych faz

M4B.2 zakończony w zakresie pięciu testów i benchmarku, kod [31969b0](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/31969b0cd71a7790982bb27e714b7ef3ee421213). 5/5 Passed według użytkownika; 872/872 P0/P1, 436/436 par o zgodnym optimum ustalonych faz; zero timeoutów w serii 100 ms. MCF średnio 0,578 ms vs CP-SAT 6,622 ms (11,47×), maks. 2,657 ms w tej serii. 104/218 globalnych dowodów, 114/218 pozostaje bez dowodu; B 355640→350944, LB 319724. MCF wybrany jako docelowy balancer ustalonych faz, CP-SAT jako referencja; integracja dopiero M4B.5. [Raport M4B.2](benchmarks/README_M4B2.md).
Nie wykonano osobnej regresji wymuszonego łańcucha przeprzypisań ani kontrolowanych powtórzeń/serii wielowątkowej; test konfliktu syntetyczny, timeout sprawdzony przy zerowym budżecie. Benchmark nie gwarantuje <2 s ani osiągalności LB. Metadane wskazują 58c3a5f (lokalna implementacja przed commitem 31969b0).
Nowy `RunFixedPhaseComparison` raportuje wspólny plan Hybrid, dwa wyniki solverów, P0/P1, zachowanie faz, B i LB, rozkłady, czasy i statusy. `FixedPhaseBenchmarkTests` pomijany domyślnie (Fact Skip); ręcznie zdjąć Skip i uruchomić wyłącznie w Release. EndToEndSeconds = BaselineSeconds + BalanceSeconds, bez dodatkowej walidacji wyników i zapisu CSV. Dwie serie mogą mieć różne fazy STD (21/109).
