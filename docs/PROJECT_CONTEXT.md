# Z25023 Mostostal — pakiety i balans nacisku

**Obowiązuje na gałęzi `Seratacja-Pakiety` od 2026-12-10.** Baza: `Seratacja-BalanceTool`, commit `f9b53c918803240a0fb7d5bc329a9c0e7873e84b`. Etapy M są zamrożone po M4B.2; M4B.3 i dalsze nie są zadaniami tej gałęzi.

## Aktualny cel i stan

Priorytet: ograniczenie mechanicznego mimośrodu i koncentracji nacisku oraz równomierność siły między taktami. Dopuszczalny jest rozsądny wzrost liczby taktów; brak obowiązku dowodu minimum. Wszystkie wymagania technologiczne z [MACHINE.md](MACHINE.md) pozostają twarde. Jednostkowe siły STD/SER to model względny, nie kwalifikacja mechaniczna.

Punkt wyjścia: normalna wizualizacja WPF wywołuje `CalculateOptimalKnifePosition` i `GenerateProductionSteps(..., optimizePackages: true)` z `Core/ProductionLogic.cs`. Od P0C generator kontroluje cykliczny MaxDisplacement; istniejący `ProductionValidator.ValidateDisplacements` niezależnie weryfikuje pełny okres. Nie używać wyników niespełniających ograniczeń jako gotowej receptury.

P0B: reorganizacja zakończona w [7fafd98](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/7fafd986a1aaa65d1cd932d1baa952bb6765f5a3). Według listy kontrolnej użytkownika potwierdzono kompilację Release, testy Core, symulacje STD i SER. Nie potwierdzono skanera pakietowego ani benchmarku eksperymentalnego; brak wyników porównania masek, faz, noża i K przed/po oraz liczby Passed. Odbiór organizacyjny; weryfikację różnicową uzupełnić w P0C. Asystent sprawdził drzewo, różnice i wybrane pliki, nie uruchamiał kompilacji.

P0C zakończony w uzgodnionym zakresie, kod [d870099](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/d8700991184afb841cda0e79cc6e3543f64b3a5c). W benchmarku Release (OptimizePackages=true, limit 900 mm) 109/109 STD i 109/109 SER poprawnych okresów; zero błędów geometrii, przesuwu i cięcia. STD: 33 naruszenia usunięte, maksymalny przesuw 1043,60 → 889,00 mm, suma taktów 415 → 488. SER: 508,00 mm i 1124 takty bez zmian. Wyniki lokalne przed commitem kodu, metadane b3e69f8. Asystent ponownie przeliczył przekazane CSV i sprawdził zmiany kodu na GitHub. Liczby Passed testów jednostkowych i osobne wyniki ręcznej symulacji nie zostały przekazane. Nie przeprowadzono kompilacji przez asystenta.

HasValidCyclicDisplacements normalizuje fazy do okresu L+BladeWidth w tickach, usuwa powtórzenia i sprawdza cykliczne odstępy. CalculateOptimalKnifePosition w STD odrzuca zbyt duże odstępy i próbuje kolejnej liczby pakietów przed wyborem noża; przy wyczerpaniu prób zgłasza wyjątek. TryOptimizePasses odrzuca połączenia naruszające Dmax, GenerateProductionSteps sprawdza fazy pełnego kompletu pakietów (pierwszy detal, STD/SER, także bez optymalizacji). MainWindow.RunSimulationButton_Click odrzuca brak pełnego okresu lub błędy trzech walidatorów przed wyświetleniem receptury. Nie zmieniono formatu PLC. Kontrola dotyczy stanu ustalonego; rozruch i wygaszanie nie są objęte tym dowodem. Bezpośredni odbiorcy ProductionLogic nadal muszą walidować końcowy okres. Nie wdrażamy ogólnej heurystyki naprawy przez przesuwanie/dzielenie pakietów SER: przy braku poprawnego planu zgłaszamy wyjątek, nie dowód niewykonalności. W P4/P5 ponownie sprawdzić Dmax dla nowych układów.

P1 i P2 zakończone funkcjonalnie, kod [5367852](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/5367852a2e3bff733d7cf814fef88ca271e5e52d). P1: Core/ToolLoadAnalyzer.cs, CycleLoad, PeriodLoad; 8 Passed zgłoszone przez użytkownika. P2: zakładka Obciążenie narzędzia, UI/ToolLoadVisualizerControl, ToolLoadStepControl, RangeGaugeControl, osobne przewijane panele z GridSplitter, numeracja i indywidualne momenty, czerwony STD, zielony SER, niebieski środek nacisku, wskaźniki i wykresy. Użytkownik zaakceptował wizualizację. RunBaseline rozszerzono do schema 3; 109/109 STD i 109/109 SER OK, 488/1124 taktów, maksymalny przesuw 889/508 mm. Asystent odczytał CSV, niezależnie przeliczył RMS z masek (218/218 zgodnych) i sprawdził commit kodu; nie uruchamiał kompilacji. Metadane raportów wskazują 97356ef z lokalnymi zmianami przed pushem.

Decyzja użytkownika 2026-12-10: zmiana kolejności. STD bez seratacji pozostaje bazą, bez optymalizacji na tym etapie. Najpierw konfigurowalny układ modułów, następnie generator dla różnych układów, porównanie sześciu układów, wybór i dopiero optymalizacja SER. Konfiguracja 6 (STD–SER–SER–STD) pierwszym kandydatem, nie zatwierdzonym optimum. Dominująca seratacja: 11948 z 15655 aktywacji (76,32%). Ciągłe SER 8..23 pozwala zachować obecny przeplot; STD 0..7 i 24..31 wymaga uwzględnienia fizycznych przerw. Nie wolno traktować listy 16 dostępnych indeksów jak 16 kolejnych pozycji o skoku 33,3 mm. Zachować fizyczne bity PLC.

P3 zakończony 2026-12-11 w [18a0df5](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/18a0df5628431680813dcd057456435372406cfa). MachineConfig.ToolLayout (SerrationModuleLayout, wartości 1–6, domyślnie 1) i IsSerrationPunch rozpoznają fizyczne moduły; GetPunchIndices(bool) i GetSerrationZoneMask udostępniają indeksy i maskę. ProductionLogic deleguje maskę, StepVisualizerControl używa IsSerrationPunch w obu miejscach. GetPhysicalPunchPosition, ProductionValidator i ToolLoadAnalyzer korzystają ze wspólnej klasyfikacji. Bez SER nadal 32 STD; w układzie 1 zachowano starszy SerrationMaxPunches. Dla układów 2–6 generator ma tymczasową blokadę w konstruktorze. OptimizationBenchmark.Run, RunArcCover i RunFixedPhaseComparison mają niezależną blokadę eksperymentów; RunBaseline pozostaje ścieżką aktywną. Użytkownik potwierdził 8/8 MachineConfigTests i zmianę WPF. Nie uruchamiano kompilacji przez asystenta. Regresja P2/P3: porównano rzeczywiste CSV, 109+109 OK, 1612/1612 identycznych masek, 46/47 kolumn identycznych w każdym wierszu, jedyne różnice w PlanningMs. Nowe układy nie są jeszcze obsługiwane przez generator.

P4 do rozpoczęcia: niezależna analiza matematyczna i implementacyjna przed zmianami C#. Priorytet układ 6 (STD–SER–SER–STD), następnie wspólne rozwiązanie dla pozostałych. Nie zakładać, że dzielenie na ciągłe strefy jest najlepsze; rozważyć fizyczne ciągi arytmetyczne, maski przesuwane bitowo, rozkład na klasy reszt, pakiety nieciągłe i deterministyczne przeszukiwanie ograniczone geometrią. W tickach uwzględnić fazy operacji STD/SER i sąsiednich detali modulo L+BladeWidth; nie mylić fazy z fizycznym przesuwem. Sprawdzić ograniczenia pełnego okresu, synchronizację noża, przypisania bez duplikatów i konfliktów. Ocenić złożoność i ryzyko, zachować ścieżkę STD bez SER i układ 1 jako regresję. Bez nowych solverów ogólnego przeznaczenia; dowód minimum K nie jest wymagany. Najpierw legalny generator i pomiary P5, później P7 optymalizacja mechaniczna.

P4.0 zakończony 2026-12-11. Użytkownik zaakceptował kierunek V3: deterministyczny generator pakietów według faz okresu, bez solverów. Raport Mostostal_P4_0_raport(1).md i archiwum Mostostal_P4_0_prototyp_i_wyniki(1).zip dostarczone w rozmowie. Niezależnie ponownie uruchomiono p4_prototype.py oraz p4_kontrole.py: 2834/2834 wyników, 1308/1308 kontroli i 13/13 prób granicznych zgodnych z archiwum po pominięciu PythonMs. Wyniki i opis matematyczny utrwalono w [P4_0.md](P4_0.md). Nie wykonano kompilacji C# ani pomiarów mechanicznych; pliki źródłowe prototypu i surowe CSV pozostają w archiwum użytkownika. Nie zmieniono kodu produkcyjnego.

Następny etap **P4.1a — katalog faz w C#**. P4.1a: przenieść blokadę z konstruktora ProductionLogic na CalculateOptimalKnifePosition i GenerateProductionSteps; nowy Core/PhasePackagePlanner.cs, katalog (ID, fizyczny indeks, faza, przesunięcie okresu) z BuildRequiredOperations i MachineConfig. P4.1b: zachłanne pokrycie operacji, deterministyczne remisy. P4.1c: nóż, naprawa luk Dmax i gotowy okres; niezależna walidacja. P4.1d: odtworzyć obie reguły przypisania z prototypu, bez nowych wag. P4.1e: benchmark C# przed integracją WPF. P4.1f: integracja gotowego okresu z WPF/PLC, osobna rekonstrukcja skończonej partii i rozruchu, kontrola danych startowych. P4.2: pozostałe układy (także układ 1 w porównawczej ścieżce V3); P4.3: pełna regresja starej ścieżki STD/układu 1. Nie zastępować działającego generatora domyślnego na tym etapie.

## Rozdzielenie odpowiedzialności

- Aktywne: MachineConfig, DetailConfig, ProductionLogic, ProductionValidator, SimulationStep, GeneralizedStep, geometria tickowa PositionMath, RequiredOperation/OperationKind, normalna wizualizacja WPF i testy/benchmark pakietów.
- Eksperymentalne: dotychczasowe CP-SAT, algorytmy łukowe, Hybrid, fixed-phase, MCF, ich modele i benchmarki/testy. Zachować historię i odtwarzalność; nie rozwijać w ścieżce P. Granica kodu wydzielona w P0B.
- Użytkownik samodzielnie zmienia kod w Visual Studio; asystent na polecenie aktualizuje Markdown. Nie zmieniać .slnx ani formatu PLC.

Core: PositionMath, RequiredOperation/OperationKind, ProductionLogic i ProductionValidator (ValidatePeriod, ValidateDisplacements, ValidateKnife). Experimental: solvery, modele, OptimizationResultValidator delegujący walidację do Core, OptimizationBenchmark. MainWindow.Experimental.cs wydziela handler, a XAML zawiera rozwijaną sekcję eksperymentalną. Google.OrTools pozostaje w tym samym projekcie. Testy rozdzielone na Core i Experimental; Namespace PackageBenchmarkTests.cs poprawiono w P0C. Normalny WPF nadal używa optimizePackages:true, skaner legacy bez tej opcji. ProductionLogic w P0B zmienił jedynie import; P0C wprowadził kontrolę Dmax.

Dokumenty obowiązujące: [ROADMAP.md](ROADMAP.md), [TOOL_LOAD.md](TOOL_LOAD.md), [MACHINE.md](MACHINE.md), [OPTIMIZATION.md](OPTIMIZATION.md), [BENCHMARKS.md](BENCHMARKS.md), [AI_WORKFLOW.md](AI_WORKFLOW.md), [PROMPTS.md](PROMPTS.md).

---

# Archiwum ścieżki M — stan bazowy f9b53c9

Poniższy zapis jest zachowany dla odtwarzalności. Dawne cele, następne etapy, polecenia i statusy odnoszą się wyłącznie do zamrożonej ścieżki M; nie obowiązują w ścieżce P. Historyczne oznaczenia P0/P1 w raportach M oznaczają odpowiednio dopuszczalność i dowód minimum, nie etapy P0/P1 nowej ścieżki.

# Z25023 Mostostal — optymalizacja cięcia

**Stan na 10 grudnia 2026 r.** M0 zapisano w [commicie 1505788](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/1505788dc62fc77383e609056163171e30d6216b). Środowisko testowe M1A i dwa testy zapisano w [commicie ba48308](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/ba48308efdce689cd9a2e5c5c6441e9819849e62); kod produkcyjny pozostał bez zmian. M1A zakończony. M1B zakończony w uzgodnionym ograniczonym zakresie, kod: [a0e297d](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/a0e297d0549e8f52951386d0c838290e2e17b6ea). M1C zakończony, kod: [1256c57](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/1256c5738af4d0c9247cc0771afc498d44a71f7e). M1D zakończony, kod: [2bd32d5](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/2bd32d565ec5a644da81df2864d131b6ca8dab38). M1E zakończony, kod: [af5713a](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/af5713a03608ac59a1f5216bd04f0e2388c7d7c5). M1F zakończony, kod: [b40249d](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/b40249d4cfe2915e352de0cc4b846ff4429189dd). M1G i cały M1 zakończone, kod: [82efb9d](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/82efb9d5f56f630b48b1cb0a511548ad42fe2ba7). M2A zakończony, kod: [0ecf57c](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/0ecf57c54164ec3f9a478559ef408772d9d06d7c). M2B zakończony, kod: [685c32e](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/685c32e037c5c60bd2e23b39f27f15945732fcd7). M2C i M2 zakończone w zakresie implementacji i obecnego benchmarku, kod: [813a409](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/813a4098005e00ea8f134d05720d31f71ad4dc2b). M3A.1 zakończony analitycznie, M3A.2 zakończony w uzgodnionym zakresie (kod [f118866](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/f1188663af978f2df021a3d6b76c63061a06964d)). M3A.3 zakończony (testy [3e562b4](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/3e562b48d3c49161e6d2a13ca0c016b8fe0711c0)). M3A.4 zakończony w ograniczonym zakresie: [bazowy Release](benchmarks/README_M3A4.md), [commit archiwum 7eb3397](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/7eb339707c17f3253c4565131ff6a46c885e68e5). 436/436 P0/P1, 218/218 zgodnych K, brak przekroczeń 2 s; Hybrid maks. 235,328 ms STD i 3,682 ms SER, 157/218 przypadków bez CP-SAT. Pojedyncze serie, nie gwarancja wydajności. Kod produkcyjny bez zmian. M4A.1 zakończony: zatwierdzono B=Σ(STD_i+SER_i)² jako jedyny główny cel opcjonalnego balansu (minimalizacja wariancji przy stałym N i K). M4A.2 zakończony w zakresie implementacji i benchmarku, kod [1757073](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/175707382e9b63b251589d8e01ec6110c082718b), 5/5 Passed według użytkownika, 218/218 P0/P1, 59/218 silniejszych granic geometrycznych, 54/218 bazowych planów z dowodem globalnego optimum B. Wyniki i ograniczenia: [README_M4A2.md](benchmarks/README_M4A2.md). M4B.1 zakończony w zakresie implementacji i trzech regresji, kod [1dab317](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/1dab3170b88a756534f3ddf60a7dd91e657719e7), HEAD po merge [363c956](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/363c956ce69777a5addc1711bd49bef3ba10c9fd). Użytkownik potwierdził 3/3 Passed: B 785→421, 637→625, 386→384; optimum ustalonych faz we wszystkich, globalne w A i C. Szczegóły: [README_M4B1.md](benchmarks/README_M4B1.md). M4B.2 zakończony w zakresie pięciu testów i benchmarku, kod [31969b0](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/31969b0cd71a7790982bb27e714b7ef3ee421213). 5/5 Passed według użytkownika; 872/872 P0/P1, 436/436 par o zgodnym optimum ustalonych faz; zero timeoutów w serii 100 ms. MCF średnio 0,578 ms vs CP-SAT 6,622 ms (11,47×), maks. 2,657 ms w tej serii. 104/218 globalnych dowodów, 114/218 pozostaje bez dowodu; B 355640→350944, LB 319724. MCF wybrany jako docelowy balancer ustalonych faz, CP-SAT jako referencja; integracja dopiero M4B.5. [Raport M4B.2](benchmarks/README_M4B2.md). Następny etap: [M4B.3](PROMPTS.md#m4b-3).

## Cel projektu

Aplikacja planuje powtarzalną produkcję płaskowników na prasie z podajnikiem materiału, wykonując wykrawanie standardowe (STD), opcjonalną seratację (SER) i zsynchronizowane cięcie (CUT). Celem jest harmonogram dopuszczalny technologicznie o **udowodnionej minimalnej liczbie taktów na detal**. Poprawa regularności i symetrii obciążenia jest opcjonalna i nie może zwiększać liczby taktów.

Przy stałym czasie cyklu maszyny minimalizacja taktów oznacza minimalizację czasu produkcji w stanie ustalonym. Rozruch i zakończenie partii nie są przedmiotem optymalizacji: materiał z tych odcinków jest odrzucany. Optymalizator zwraca jedynie standardowe przesuwy produkcyjne.

## Repozytorium i środowisko

- Repozytorium: `PawelMali/Z25023_Mostostal_Ciecie`.
- Branch roboczy na etapie M0: `Seratacja-Optimizer-v3`.
- Technologie: C#, .NET 10, WPF, Google OR-Tools CP-SAT.
- Repozytorium jest źródłem prawdy o aktualnym kodzie. Dokumentacja M0 opisuje wymagania docelowe, nie oznacza ich implementacji.
- Użytkownik samodzielnie wprowadza zmiany w Visual Studio. Asystent korzysta z GitHub w trybie odczytu; na wyraźne polecenie użytkownika może aktualizować i commitować dokumentację Markdown.

## Aktualna struktura kodu

Ścieżki względem katalogu projektu `Z25023_Mostostal_Cięcie/`:

| Plik | Odpowiedzialność |
|---|---|
| `Core/MachineConfig.cs` | Konfiguracja maszyny i rzeczywiste położenia narzędzi. |
| `Core/DetailConfig.cs` | Długość, marginesy, podziałka, typ detalu. |
| `Core/ProductionLogic.cs` | Geometria produktu, generator operacji, legacy: pakiety, przeploty i synchronizacja. |
| `Core/ProductionValidator.cs` | Kontrola geometrii, przesuwów i cięcia na podstawie masek PLC. |
| `Optimization/PositionMath.cs` | Współrzędne całkowitoliczbowe w jednostkach 0,01 mm. |
| `Optimization/CycleCandidateGenerator.cs` | Fazy i dopuszczalne przypisania operacji do narzędzi. |
| `Optimization/CpSatPhaseOptimizer.cs` | Uproszczony model wyboru faz, odtwarzanie przypisań. |
| `Optimization/Reference/CpSatReferenceOptimizer.cs` | Model z przypisaniami i cięciem. `Optimize` i `RefineBalance` egzekwują cykliczny Dmax od M1E. |
| `Optimization/FixedPhaseBalancer.cs` | Optymalizacja przypisań w ustalonych fazach. |
| `Optimization/OptimizationBenchmark.cs` | Benchmarki, raporty CSV i walidacja harmonogramów. |
| `MainWindow.xaml.cs` | Symulacja WPF, prezentacja pętli, wizualizacje i uruchamianie benchmarków. |

Normalna symulacja WPF nadal korzysta z algorytmu legacy. Nowe algorytmy działają w ścieżce benchmarkowej. Nie usuwać legacy ani solverów referencyjnych przed zweryfikowaniem następców. Nie zmieniać formatu danych PLC.

## Stan po M0

- Potwierdzono geometrię produktu i maszyny, warunki sterowania oraz hierarchię celów.
- Zidentyfikowano brak twardego ograniczenia przesuwu do 900 mm w obecnych optymalizatorach i walidatorze.
- Obecny próg kary za mały pakiet (8 przy 16 narzędziach) nie ma uzasadnienia technologicznego; docelowa funkcja B została zatwierdzona w M4A.1, ale dotychczasowe solwery nadal stosują starą miarę.
- Wymagany dowód minimalnej liczby taktów, a nie globalnego optimum balansu. CP-SAT nie jest obowiązkową technologią algorytmu produkcyjnego.
- Docelowy czas obliczeń: około 2 s lub mniej (cel wydajnościowy, nie uzasadnienie zwrócenia nieudowodnionego optimum).
- Globalna poprawa balansu już istnieje w `CpSatReferenceOptimizer.RefineBalance`. Przed tworzeniem osobnej klasy sprawdzić, czy wystarczy dostosować tę metodę.
- W niezależnej analizie w Pythonie dla 109 przypadków z SER znaleziono plany spełniające limit i osiągające dolną granicę. To dane porównawcze, a uruchomienie C# i OR-Tools w Visual Studio pozostaje zadaniem M1. Zobacz [metodę i ograniczenia](BENCHMARKS.md#7-niezależna-kontrola-po-m0).
- Algorytm przedziałowy będzie badany jako źródło dolnej granicy i kandydata na harmonogram. Jeśli po odtworzeniu przypisań i sprawdzeniu wszystkich warunków P0 plan osiąga tę granicę, mamy dowód minimum.

## Stan po M1A

- Dodano projekt `Z25023_Mostostal_Ciecie.Tests` (xUnit 2.9.3, `net10.0-windows`), bezpośrednio odwołujący się do projektu aplikacji WPF przez `ProjectReference`.
- Nie wydzielano logiki do osobnej biblioteki i nie zmieniono kodu produkcyjnego.
- `Optimization/PositionMathTests.cs`: dwa testy z niezależnymi wartościami oczekiwanymi. Użytkownik potwierdził 2/2 Passed w Visual Studio.
- Kod projektu testowego zweryfikowano na GitHub w [ba48308](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/ba48308efdce689cd9a2e5c5c6441e9819849e62); testów nie uruchamiano ponownie poza środowiskiem użytkownika.
- Lokalne rozwiązanie Visual Studio obejmuje więcej zależności niż rozwiązanie zapisane w tym repozytorium. Zgodnie z decyzją użytkownika nie synchronizujemy pliku `.slnx` i nie traktujemy jego zawartości jako kryterium odbioru. Weryfikujemy projekty `.csproj`, kod i wyniki testów.
- M1A zakończony. Przejść do [M1B](PROMPTS.md#m1b). Pełna regresja geometrii i solverów pozostaje zadaniem dalszych etapów.

## Stan po M1B

- Kod [a0e297d](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/a0e297d0549e8f52951386d0c838290e2e17b6ea): dodano `MachineConfig.MaxDisplacement` (double, domyślnie 900 mm). Starszy JSON bez pola zachowuje wartość domyślną; własna wartość jest odczytywana.
- `MachineConfig.Load()` zachowano bez zmian na decyzję użytkownika. Nie dodano odrębnej walidacji limitu ani rozróżnienia błędów odczytu, deserializacji i niepoprawnych wartości. Fallback do domyślnych wartości pozostaje znanym ryzykiem. Nie zmieniamy architektury konfiguracji wybiórczo.
- Konstruktor `MainWindow` używa F2 oraz wartości domyślnych z `MachineConfig` zamiast historycznego zakresu. Symulacja i oba benchmarki pobierają zakres gilotyny z UI; benchmarki nadal wymuszają SER. Każda ścieżka ładuje konfigurację przez istniejące Load().
- Dwa nowe testy deserializacji zgłoszone przez użytkownika jako Passed (pojedyncze uruchomienia). Nie potwierdzono ponownego uruchomienia całego zestawu, pełnego obiegu JSON–UI ani symulacji/benchmarków po zmianie.
- Limit jest dostępny w konfiguracji, lecz nie jest jeszcze egzekwowany przez solvery i walidator. Przed wykorzystaniem limitu w obliczeniach należy zapewnić dodatnią, reprezentowalną wartość w tickach i nie akceptować błędnego harmonogramu.
- Uzgodniono minimalne zmiany zgodne ze stylem projektu, bez zbędnej refaktoryzacji i osobnych testów każdej drobnej zmiany. Weryfikacja ręczna dla prostych zmian, wybrane regresje dla geometrii i algorytmów oraz istniejące benchmarki.

## Stan po M1C

- Kod [1256c57](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/1256c5738af4d0c9247cc0771afc498d44a71f7e): `CalculateHolePositions()` i `CalculateSerrationPositions()` obliczają geometrię na `long` w tickach 0,01 mm, konwertując wynik do dotychczasowego `List<double>`. Zachowano stały lewy margines, progi P/T, fazę wynikającą z fizycznego offsetu i filtr krawędzi bez zaokrąglania połowy szerokości SER.
- `BuildRequiredOperations()`, `MachineConfig`, `PositionMath`, generator faz, solvery, walidator i format PLC bez zmian. Legacy zachowany; jego dalsza arytmetyka nie została przeniesiona na ticki.
- Użytkownik potwierdził test G01, 7/7 przypadków granicznych SER oraz testy manualne i symulację. Nie potwierdzono ponownego uruchomienia całego zestawu xUnit.
- Benchmark fazowy bez opcjonalnego balansu: 109/109 OK, wszystkie `CycleCountOptimal = true`, 15 655 operacji (3707 STD, 11 948 SER), 1027 taktów; zgodność per przypadek z referencją M0. Szczegóły w [BENCHMARKS.md](BENCHMARKS.md#m1c--2026-12-08).
- Przycisk nowego benchmarku zapisuje `GeometryBenchmark_*.csv` i towarzyszący JSON, wywołując `Run(reportPath, phaseOnly: true)`. Nie zmieniono solverów; limit 900 mm nadal nie jest egzekwowany. Raport nie pozwala niezależnie odtworzyć wszystkich faz/przesuwów.
- M1C zakończony w uzgodnionym zakresie. Następny etap: M1D — walidacja harmonogramu.

## Stan po M1D

- Kod [2bd32d5](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/2bd32d565ec5a644da81df2864d131b6ca8dab38), połączony z dokumentacją M1C w commicie `a84ac7a`. Zmieniono wyłącznie `Core/ProductionValidator.cs` i dodano `Z25023_Mostostal_Ciecie.Tests/Core/ProductionValidatorTests.cs`.
- `ValidateDisplacements()` egzekwuje `MaxDisplacement` w tickach, również dla pierwszego przesuwu (granica okresu) i harmonogramu jednotaktowego. Równość z limitem jest dopuszczalna. Zachowano kontrole dodatniości, kolejności delt, zgodności przesuwów i sumy okresu. Niedodatni limit jest odrzucany lokalnie, a konwersja wartości niereprezentowalnych zachowuje dotychczasowe wyjątki `PositionMath.ToTicks()`.
- `ValidatePeriod()` odrzuca puste takty, samodzielne cięcie oraz bity poza `MaxPunches`; obsługuje maskę wszystkich 32 bitów bez przesunięcia o 32. Zachowano porównanie liczności operacji STD/SER na podstawie masek PLC. `ValidateKnife()` i istniejące wywołania wszystkich trzech metod bez zmian.
- Użytkownik potwierdził 22/22 Passed w klasie ProductionValidatorTests, ręczną symulację WPF i benchmark fazowy OK. Brak nowego CSV, szczegółowych statystyk i potwierdzenia pełnego zestawu xUnit. Nie wykonano osobnego testu odwróconej kolejności delt. Szczegóły: [BENCHMARKS.md](BENCHMARKS.md#m1d--2026-12-08).
- Solwery, legacy, geometria, format PLC i MachineConfig.Load() bez zmian. Walidator odrzuca niepoprawne wyniki, lecz nie gwarantuje ich niewygenerowania; twardy limit w modelach pozostaje zadaniem M1E/M1F. Blokada przekazania błędnego planu w aplikacji pozostaje zadaniem M5.
- Następny etap: M1E — pełny model referencyjny, wspólne ograniczenie dla Optimize i RefineBalance.

## Stan po M1E

- Kod [af5713a](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/af5713a03608ac59a1f5216bd04f0e2388c7d7c5): wspólna metoda `AddDisplacementConstraints` w pełnym modelu, klauzule boolowskie następnika w fizycznym porządku faz; dla T <= Dmax brak dodatkowych klauzul. Dolna granica to maksimum granicy przesuwu i sumy granic po niezależnych komponentach operacji (`BuildOperationComponents`).
- `RefineBalance` sprawdza poprawność planu wejściowego względem kandydatów, przypisań, przesuwów i cięcia przed wcześniejszym zwrotem; błędny plan zwraca Unknown bez dowodu. Dowód minimum poprawnego wejścia zakłada wiarygodne pochodzenie flagi CycleCountOptimal. Funkcja celu balansu bez zmian; `Optimize(..., balance: false)` pomija drugi solve. Status Infeasible i Unknown pozostają rozdzielone.
- Użytkownik potwierdził 12/12 Passed w CpSatReferenceOptimizerTests. Końcowe benchmarki bez balansu: STD 109/109 i SER 109/109 z dowodem P1, bez błędów walidacji; odpowiednio 416 i 1027 taktów. Szczegóły w [BENCHMARKS.md](BENCHMARKS.md#m1e--2026-12-08). Cztery przypadki STD przekroczyły 2 s, żaden SER.
- Benchmark WPF wybiera STD/SER według checkboxa, zapisuje ReferenceBenchmark i JSON konfiguracji; wywołuje pełną referencję bez balansu. Raport nie zawiera faz/przesuwów; JSON nie przekazano do analizy. Pełnego zestawu xUnit i odbioru na maszynie nie potwierdzono.
- Model fazowy, geometria, walidator, legacy i PLC bez zmian. Następny etap: M1F — cykliczny Dmax, zachowanie wszystkich wybranych faz przez skojarzenie, bezpieczny fallback i dowód po rekonstrukcji.

## Stan po M1F

- Kod [b40249d](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/b40249d4cfe2915e352de0cc4b846ff4429189dd): wspólne ograniczenie cyklicznego Dmax i granica komponentów z referencją, dodatkowa granica K <= liczba operacji. Model fazowy wybiera fazy przez CP-SAT, następnie skojarzenie Kuhna zapewnia odrębną operację każdej wybranej fazie, a pozostałe operacje są przydzielane zachłannie przy braku konfliktów stempli. Żadna wybrana faza nie znika.
- P0 względem kandydatów sprawdzany przez IsValidIncumbent przed przeniesieniem dowodu minimum relaksacji lub osiągniętej dolnej granicy. Fallback do pełnego modelu na Unknown, brak skojarzenia, błędną rekonstrukcję lub brak dowodu P1; Infeasible relaksacji jest dowodem niewykonalności pełnego problemu. Poprawny plan fazowy zostaje zachowany, jeśli fallback nie poprawia K ani nie potwierdza jego minimum. Domyślne limity pierwszych solve: fazowy 1,5 s, fallback 10 s; unlimited bez limitu obu. Ścieżka awaryjna może przekroczyć cel 2 s i pominąć opcjonalny balans. Konflikty stempli w danych wejściowych nadal zgłaszane jako wyjątek.
- Użytkownik potwierdził 15/15 Passed (12 referencja, 3 fazowy); dwa przypadki fallbacku obejmują niewykonalność i poprawne rozwiązanie o większym K niż minimum relaksacji. Benchmarki bez opcjonalnego balansu: STD 109/109 oraz SER 109/109 z P1, identyczne K w każdym przypadku względem M1E, 0 błędów walidacji, 0 fallbacków. Czasy sumaryczne 7,728 i 12,748 s, maks. 0,251 i 0,449 s. Szczegóły: [BENCHMARKS.md](BENCHMARKS.md#m1f--2026-12-08).
- Przycisk benchmarku WPF uruchamia model fazowy bez balansu i zapisuje PhaseBenchmark_STD/SER oraz JSON konfiguracji. Dodano ReferenceFallbackUsed do wyniku i CSV. Nie zmieniano geometrii, walidatora, legacy ani PLC. Pełnego zestawu xUnit, konfiguracji JSON oraz odbioru na maszynie nie potwierdzono. Dalsza integracja produkcyjna i blokada niepoprawnego planu pozostają w M5.
- Następny etap: M1G — spójna klasyfikacja P0/P1/balansu, statusów, kolumn CSV, czasy obejmujące walidację, konfiguracja i identyfikator wersji. M2 pozostaje w planie jako badanie alternatywy, nie konieczny następca CP-SAT; nie zmieniono zakresu ani kolejności etapów.

## Stan po M1G

- Kod [82efb9d](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/82efb9d5f56f630b48b1cb0a511548ad42fe2ba7): benchmark CP-SAT z niezależnym P0OK (pokrycie i walidacja) oraz P1OK (P0 i dowód liczby taktów), rozróżnia INFEASIBLE, UNKNOWN, MODEL_INVALID, COVERAGE_ERROR, VALIDATION_ERROR, NOT_OPTIMAL, SLOW i ERROR. Balans nie wpływa na P1. Raport ma 37 kolumn także przy wyjątku, zawiera fazy fizyczne, fazę cięcia, okres, przesuwy i dolną granicę. TotalSeconds obejmuje planowanie i walidację, PlanningSeconds jest porównywalny ze starszymi raportami. RunBaseline bez zmian.
- WPF: wybór sześciu trybów benchmarku, STD/SER istniejącym checkboxem, metadane JSON schema 2 z konfiguracją maszyny, trybem, wersją aplikacji i środowiskiem. Symulacja produkcyjna i solwery bez zmian. Potwierdzono dwa tryby bez balansu; pozostałe cztery tryby opcjonalne jeszcze nieprzetestowane.
- D01–D04 i celowy wyjątek podziałki 0: 2 poprawne z P1, 2 Infeasible, 1 ERROR; po poprawce pomiaru czasu poprawne 37 kolumn i dodatnie czasy walidacji. Cztery końcowe raporty po 109 przypadków: 436/436 P0 i P1, 0 błędów, 218/218 identycznych K i granic pomiędzy modelami, 0 fallbacków. Phase STD/SER maks. 0,206/0,496 s, sumy 7,447/13,018 s. Referencja 41,803/45,149 s, 4 wolne przypadki STD. Niezależnie przeliczono okresy, przesuwy, cięcie, obciążenia i czasy. K równe granicy komponentów/przesuwu w 79 STD i 37 SER. Szczegóły [BENCHMARKS.md](BENCHMARKS.md#m1g--2026-12-08).
- Jeden JSON potwierdza Debug, OR-Tools 9.15.6755.0, runtime 10.0.10, 8 procesorów logicznych, Dmax=900, zakres noża 1906–2790, offset SER 5,55. Wersja aplikacji 1.0.0+56bbfeb... oznacza stan Git przed commitem kodu M1G, nie identyfikuje niezacommitowanych zmian. Brak pozostałych JSON, masek i identyfikatorów przypisań w CSV, wielokrotnych pomiarów i potwierdzenia pełnego zestawu xUnit po M1G. Brak odbioru na maszynie. Integracja produkcyjna nadal M5.
- M1 odebrany w uzgodnionym zakresie. M2A: transformacja arytmetyczna faz na dyskretne łuki, bez zastępowania sprawnego modelu fazowego. M2 ma ocenić dodatkową granicę i szybką ścieżkę bez CP-SAT, nie narzuca nowej architektury.

## Stan po M2A

- Kod [0ecf57c](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/0ecf57c54164ec3f9a478559ef408772d9d06d7c): nowe eksperymentalne klasy w `Optimization/Intervals/`: `ModularPhaseTransform`, `OperationArc`, `OperationArcGenerator`. Transformacja korzysta z NWD(T, s), klas reszt i odwrotności modularnej. Indeksy łuku nie są fizyczną kolejnością taktów.
- Generator tworzy jeden łuk na operację, z uwzględnieniem strefy i rzeczywistej pozycji pierwszego stempla (w tym offsetu SER). `PointCount = min(PunchCount, RingSize)`; `GetAssignments` zachowuje wszystkie przypisania fizyczne wraz z CycleOffset, także gdy kilka stempli daje tę samą fazę.
- Użytkownik potwierdził 7/7 Passed: 3 przypadki transformacji oraz 4 przypadki zgodności przypisań z CycleCandidateGenerator dla L=993/994 mm w STD/SER. Nie uruchamiano nowego benchmarku łukowego ani nie potwierdzono ponownego pełnego zestawu xUnit. Zgodność potwierdzona dla badanych konfiguracji, nie dla dowolnych danych. Szczegóły: [BENCHMARKS.md](BENCHMARKS.md#m2a--2026-12-08).
- Dotychczasowy generator, solwery, WPF, PLC, benchmark i konfiguracja pozostają bez zmian. Reprezentacja łukowa zakłada stały skok narzędzi w obu strefach i geometrię reprezentowalną w tickach. Nie wyznacza jeszcze minimum ani poprawnego planu produkcyjnego.
- Następny etap M2B: dokładne pokrycie liniowe, pokrycie okręgu, grupy klas reszt, warunek cięcia i porównanie granicy z małą enumeracją oraz CP-SAT. Dmax, rekonstrukcja i pełne P0/P1 pozostają zadaniem M2C.

## Stan po M2B

- Kod [685c32e](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/685c32e037c5c60bd2e23b39f27f15945732fcd7): CircularArcOptimizer rozwiązuje dokładnie relaksację pokrycia z obowiązkową fazą cięcia; algorytm liniowy, rozcięcie okręgu, niezależne klasy reszt i minimalny koszt wymuszenia cięcia. ArcGroupResult i ArcCoverResult zachowują wybrane indeksy, fazę cięcia i pozycję noża.
- Użytkownik potwierdził testy M2A/M2B (26 przypadków xUnit, w tym 300 deterministycznych instancji w jednym teście enumeracyjnym). Benchmark ArcCover: 218/218 COVER_OK i AssignmentsOK, bez błędów; 203/218 granic równych pełnemu optimum M1G, 216/218 po połączeniu granic przez max. W STD 48/109, w SER 109/109 wybranych pokryć spełnia Dmax=900. Nie oznacza to jeszcze P0 ani produkcyjnego P1.
- Suma PlanningSeconds 0,142921 s dla 218 przypadków (STD 0,0652793 s, SER 0,0776417 s); CP-SAT Phase M1G 20,4185745 s. To porównanie relaksacji z pełnym rozwiązaniem, nie równoważnych optymalizatorów. RunArcCover ma osobny format 21 kolumn i tryb WPF ArcCover. Niezależna kontrola generatorów w czasie ValidationSeconds.
- Oryginalne CSV ArcCover i dwa porównawcze Phase M1G zapisano w [docs/benchmarks](benchmarks/README_M2B.md); identyczność bajtów potwierdzona SHA Git. Brak JSON ArcCover i kontrolowanych powtórzeń. Szczegóły [BENCHMARKS.md](BENCHMARKS.md#m2b--2026-12-08).
- M2C: odtworzenie przypisań i masek (skojarzenie dla niepustych faz, kontrola konfliktów), P0, K=udowodniona dolna granica, bezpieczna ścieżka awaryjna do CP-SAT Phase i istniejącej referencji. Nie akceptować produkcyjnie samego COVER_OK. D03/D04 i regresja STD/SER przed dalszą integracją. Bez zmian WPF produkcyjnego i PLC na tym etapie.

## Stan po M2C

- Kod [813a409](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/813a4098005e00ea8f134d05720d31f71ad4dc2b): PhaseCycleBuilder współdzielony przez Phase i ArcCycleBuilder; ArcOptimizer rekonstruuje i waliduje plan, a dowód P1 nadaje dopiero po P0 i osiągnięciu dolnej granicy. HybridOptimizer wybiera Arc, w przeciwnym razie Phase z istniejącym fallbackiem do Reference; przy konfliktach fizycznych kandydatów kieruje bezpośrednio do Reference. LB_arc przekazywane do obu modeli bez taktów wyłącznie cięcia.
- 37 testów M2 zgłoszonych jako Passed (26 z M2A/B, 11 nowych M2C), D01–D04, rekonstrukcja STD/SER, przypadek wzmocnionej granicy. Nie potwierdzono ponownego wykonania pełnej solucji ani testów spoza tej serii.
- M2C: 218/218 P0 i P1 Hybrid, identyczne K w 218/218 parach Phase, 157/218 bez CP-SAT (48 STD, 109 SER), 0 fallbacków do Reference. Suma planowania Phase 26,666 s vs Hybrid 4,489 s; maks. TotalSeconds Hybrid 0,238661 s. Osiem raportów z metadanymi: [archiwum M2C](benchmarks/README_M2C.md). Pomiary pojedyncze Debug, wersja w JSON wskazuje bazę c93f971 przed lokalnymi zmianami M2C.
- Hybrid jest kandydatem do wdrożenia, nie jest jeszcze podłączony do produkcyjnego WPF/PLC. M3A: rozszerzone testy różnicowe i profilowanie Release; M3B: decyzja o algorytmie i budżecie czasu. Sprawdzić warunki stosowalności geometrii łukowej, dowody przy nietypowych kandydatach, ścieżkę konfliktów, wyjątki i budżet całego fallbacku. M4 balans, M5 integracja, M6 odbiór. Niezależny audyt wykonano; jego wnioski uwzględnia poniższy punkt.

## Stan po niezależnym audycie M2C (2026-12-09)

[Audyt M2C z 9 grudnia 2026](audits/AUDIT_M2C_20261209.md); skrypt [weryfikacja_m2c.py](audits/weryfikacja_m2c.py). Audyt badanego commita b0b0df9 (kod M2C 813a409) potwierdził matematykę łukową przy opisanych założeniach i zasadność Hybrid. Niezależny weryfikator odtworzył świadectwa poprawności 436 wierszy i udowodnił K dla 218 instancji, w tym pełna enumeracja trójek dla dwóch STD (L=1193, pitch=77,7). Są to świadectwa istnienia przypisań zgodnych z fazami i obciążeniami, nie identyczność oryginalnych masek; audyt nie uruchamiał C#/WPF.

Pierwotne wnioski audytu (historyczny punkt wyjścia; decyzje po M3A.1/M3A.2 poniżej):
- M3A.1: dowód P1 i granice muszą dotyczyć tej samej instancji. D03 przy Dmax 900→901 zachowuje P0 starego K=2, lecz optimum wynosi 1. Surowe publiczne arcMinimumCycles może zmienić problem i dać fałszywy dowód. Preferować najmniejszy kontrakt bez rozbudowanej certyfikacji, pełną zgodność danych i referencję bez LB_arc.
- M3A.2: minimalna kwalifikacja efektywnych danych i wspólna fizyczna walidacja wyników wszystkich silników. Przykład osi 301 mm na detalu 300 mm. Nie przebudowywać MachineConfig.Load, nie wprowadzać arbitralnych progów ani nie zmieniać WPF/PLC przed uzgodnieniem. Przy kwalifikacji produkcyjnej rozróżnić błąd konfiguracji od użycia prawidłowej wartości domyślnej.
- M3A.3/4: niezależne testy różnicowe, różnorodna geometria, wymuszony fallback oraz profil Release. M3B.1/2: jeden budżet i anulowanie oraz decyzja o docelowej implementacji. Cel <2 s nie jest zastępowany samym P95; brak dowodu po limicie nie jest produkcyjnym P1. Dłuższy przebieg tylko wg uzgodnionej polityki.
- Zachować Arc, Phase i Reference. Nie eliminować CP-SAT za wszelką cenę. 61 STD wymagających Phase odpowiada za ok. 94,5% sumy czasu Hybrid w aktualnej serii; leniwa generacja i alternatywne pokrycia tylko po profilowaniu.
- M4: zatwierdzono B w M4A.1, centrowanie odłożone, bez arbitralnego progu 8 i celu zużycia. Ponowna P0 i aktualny P1 po balansie. M5: końcowa kwalifikacja pętli i odbiorcy, nie wydawać nieaktualnego lub nieudowodnionego planu.

Szczegóły i kryteria: [ROADMAP.md](ROADMAP.md). M0–M2 pozostają zamknięte w dotychczasowym zakresie; audyt nie jest kwalifikacją do produkcji.

## Stan po M3A.1 i M3A.2 — 2026-12-09

M3A.1 zakończony analitycznie, bez zmian kodu: użytkownik potwierdził, że Dmax jest stałym ograniczeniem technologicznym maszyny, ustalanym przez konfigurację i niezmienianym w czasie pracy. WPF faktycznie wywołuje MachineConfig.Load() w kilku miejscach; w pojedynczym przebiegu Hybrid, Arc, Phase i Reference otrzymują tę samą efektywną konfigurację, operacje i kandydatów. Dowód P1 i LB_arc wolno używać tylko w tej samej instancji planowania. Nie używać wyników historycznych po zmianie detalu/ograniczeń; nie przekazywać arbitralnej LB. Nie wdrażamy identyfikatorów instancji, certyfikatów, zmian widoczności API ani testu Dmax 900→901. Ryzyko błędnego użycia publicznego API pozostaje poza kontrolowaną ścieżką. Reference w niezależnych testach bez arcMinimumCycles (allowCutOnly=false).

M3A.2 zakończony w ograniczonym zakresie, kod [f118866](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/f1188663af978f2df021a3d6b76c63061a06964d). Użytkownik potwierdził, że aplikacja nadrzędna Z25023_Mostostal waliduje długość, marginesy, podziałkę i typ narzędzia; nie powielamy tego w module cięcia ani nie przebudowujemy MachineConfig.Load(). ProductionValidator.ValidateResult przeniesiono z OptimizationBenchmark i rozszerzono o kontrolę kompletności wyniku, okresu względem detalu, faz w [0,T), indeksów stempli (0..MaxPunches-1 oraz <32) i powielonych fizycznych stempli przed utworzeniem maski. Sortuje fazy, wyznacza cykliczne przesuwy (min/max), tworzy SimulationStep i używa ValidatePeriod, ValidateDisplacements oraz ValidateKnife. Duplikaty faz ujawniają się jako zerowy przesuw. Hybrid ma jedno miejsce zwracania wyniku; każdy result.HasSolution przechodzi tę kontrolę niezależnie od ścieżki Arc/Phase/Reference. Błędy fizyczne powodują InvalidOperationException, nie Infeasible; brak rozwiązania przekazywany bez zmian. P1 nadal wymaga CycleCountOptimal z tej samej instancji; fizyczna walidacja nie jest dowodem P1. Kontrola identyfikatorów operacji CheckOperationCoverage nadal osobno w benchmarku. Bez zmian solverów, WPF produkcyjnego, PLC, testów i formatu danych. Użytkownik potwierdził lokalną weryfikację trzech kroków jako OK; brak nowych surowych CSV/JSON, dokładnych liczników testów i pomiarów, nie deklarujemy ich jako zweryfikowanych.

Plan z końca M3A.2 (zrealizowany w zakresie opisanym poniżej): automatyczne testy różnicowe Hybrid–Reference bez LB_arc, deterministyczne dane w dopuszczalnej geometrii, mała niezależna enumeracja i stopniowe rozszerzenie zestawu. Nie pisać dziesiątek ręcznych testów ani powielać walidacji aplikacji nadrzędnej. Sztuczne grafy tylko jako celowane testy ważnych ścieżek wewnętrznych (np. fallback); nie utożsamiać ich z normalnymi zleceniami. M3A.4 porówna Release, pamiętając, że Hybrid wykonuje teraz fizyczną walidację również wewnątrz PlanningSeconds. P0/P1 i cel <2 s bez zmian. Końcowa kwalifikacja receptury i integracja WPF pozostają M5.

## Stan po M3A.3 — 2026-12-09

M3A.3 zakończony w uzgodnionym zakresie, kod testów [3e562b4](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/3e562b48d3c49161e6d2a13ca0c016b8fe0711c0). Użytkownik potwierdził lokalnie 10/10 wybranych porównań Hybrid–Reference, 2/2 testy parametryzowane obejmujące 100 losowych porównań (50 STD i 50 SER), 6/6 niezależnych enumeracji STD, 1/1 test 10 000 prób reprezentacji łukowej (622 ms) oraz Passed po rozszerzeniu testu warunku Halla o ReferenceFallbackUsed i dodaniu wymuszonego timeoutu Phase. Łącznie 20 nowych przypadków xUnit i dwie istniejące instancje testu Halla z dodatkową asercją. Kod produkcyjny bez zmian. Nie uruchamiano testów poza środowiskiem użytkownika; brak pełnego raportu całej solucji.

110 porównań pełnych dotyczy wykonalnych zleceń, z Reference bez LB_arc i bez balansu (limit Reference 60 s wyłącznie w teście); oba wyniki muszą mieć P1, równe K, fizyczne P0 i zgodną liczbę przypisań. Współdzielą generator operacji/kandydatów i walidator, więc nie są całkowicie niezależnym dowodem geometrii. Niezależna enumeracja sześciu detali STD (1–3 otworów, wszystkie przypisania fizycznych stempli) obejmuje także niewykonalność; wykorzystuje stałe parametry domyślnej maszyny, niezależne ticki i wzory faz, Dmax oraz cięcie. Próby 10 000 dotyczą pojedynczej wylosowanej operacji na detal, a nie pełnego harmonogramu ani niezależnego wyznaczenia wszystkich osi STD/SER; potwierdzają fizyczne przypisania, offsety i unikalne fazy łuku. Nie są dowodem poprawności dla całej dziedziny wejść. Celowane testy awaryjne dotyczą Phase (w tym dotychczasowe sztucznie zawężone kandydatury); nie potwierdzono osobnego nowego testu bezpośredniego konfliktu stempli w Hybrid. Nie mnożymy testów bez wykazanej potrzeby; pozostałe ryzyka rozpatrzyć przy profilowaniu i integracji, nie deklarować ich jako przebadanych.

M3A.4 zakończony w ograniczonym zakresie: [bazowy Release](benchmarks/README_M3A4.md), [commit archiwum 7eb3397](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/7eb339707c17f3253c4565131ff6a46c885e68e5). 436/436 P0/P1, 218/218 zgodnych K, brak przekroczeń 2 s; Hybrid maks. 235,328 ms STD i 3,682 ms SER, 157/218 przypadków bez CP-SAT. Pojedyncze serie, nie gwarancja wydajności. Kod produkcyjny bez zmian.

Uzgodniona kolejność: M3A.4 (bazowy Release, zakończony) → M4A.1 (zakończony) → M4A.2 (zakończony) → M4B.1 (zakończony) → M4B.2 (zakończony) → M4B.3–M4B.5 → M3B.1 → M3B.2 → M5A/M5B → M6. Szczegółowe profilowanie, powtórzenia i decyzje wydajnościowe po wdrożeniu balansu; nie rozwijać minimalizacji K bez zmierzonej potrzeby. Uzgodniono miękki budżet 100 ms dla pojedynczego MCF wraz z LB, budową, odtworzeniem i walidacją; po przekroczeniu zachować bazę. Natywne Solve() nie ma udostępnionego limitu czasu/anulowania w C# v9.15. Produkcyjny wspólny termin/anulowanie w M3B.1. Cel całego procesu <2 s bez zmian; P0/P1 obowiązkowe, dowód optimum balansu opcjonalny.

M4A.1 zakończony: zatwierdzono B=Σ(STD_i+SER_i)² jako jedyny główny cel opcjonalnego balansu (minimalizacja wariancji przy stałym N i K). M4A.2 zakończony w zakresie implementacji i benchmarku, kod [1757073](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/175707382e9b63b251589d8e01ec6110c082718b), 5/5 Passed według użytkownika, 218/218 P0/P1, 59/218 silniejszych granic geometrycznych, 54/218 bazowych planów z dowodem globalnego optimum B. Wyniki i ograniczenia: [README_M4A2.md](benchmarks/README_M4A2.md). M4B.1 zakończony w zakresie implementacji i trzech regresji, kod [1dab317](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/1dab3170b88a756534f3ddf60a7dd91e657719e7), HEAD po merge [363c956](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/363c956ce69777a5addc1711bd49bef3ba10c9fd). Użytkownik potwierdził 3/3 Passed: B 785→421, 637→625, 386→384; optimum ustalonych faz we wszystkich, globalne w A i C. Szczegóły: [README_M4B1.md](benchmarks/README_M4B1.md).

Plan matematycznego balansowania: [BALANCING.md](BALANCING.md).

## Jak rozpocząć pracę

Obowiązuje numeracja etapów M0–M6 z tego repozytorium. [Mapa etapów](ROADMAP.md) wiąże ją z pierwotną propozycją M0–M14. Skopiuj do nowego czatu jeden blok z [PROMPTS.md](PROMPTS.md). Jeśli kod w Visual Studio wyprzedza GitHub, wklej lokalną różnicę dotyczącą danego kroku. Po zakończeniu podetapu zapisz wynik testów, identyfikator sprawdzonej wersji i następny krok.

## Dokumentacja

- [MACHINE.md](MACHINE.md) — wymagania produktu, maszyny i PLC.
- [OPTIMIZATION.md](OPTIMIZATION.md) — model matematyczny, algorytmy i dowód optimum.
- [ROADMAP.md](ROADMAP.md) — plan etapów oraz kryteria odbioru.
- [BENCHMARKS.md](BENCHMARKS.md) — metodologia i plan regresji.
- [AI_WORKFLOW.md](AI_WORKFLOW.md) — zasady współpracy i kontynuacji.
- [PROMPTS.md](PROMPTS.md) — samodzielne prompty kolejnych podetapów.

- [Audyt M2C z 9 grudnia 2026](audits/AUDIT_M2C_20261209.md) — niezależna analiza i uzasadnienie zmian M3; [weryfikacja_m2c.py](audits/weryfikacja_m2c.py) — odtwarzalna weryfikacja archiwalnych CSV.

## Wyniki M4B.2 i dalszy kierunek

M4B.2 zakończony w zakresie pięciu testów i benchmarku, kod [31969b0](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/31969b0cd71a7790982bb27e714b7ef3ee421213). 5/5 Passed według użytkownika; 872/872 P0/P1, 436/436 par o zgodnym optimum ustalonych faz; zero timeoutów w serii 100 ms. MCF średnio 0,578 ms vs CP-SAT 6,622 ms (11,47×), maks. 2,657 ms w tej serii. 104/218 globalnych dowodów, 114/218 pozostaje bez dowodu; B 355640→350944, LB 319724. MCF wybrany jako docelowy balancer ustalonych faz, CP-SAT jako referencja; integracja dopiero M4B.5. [Raport M4B.2](benchmarks/README_M4B2.md).
Nie wykonano osobnej regresji wymuszonego łańcucha przeprzypisań ani kontrolowanych powtórzeń/serii wielowątkowej; test konfliktu syntetyczny, timeout sprawdzony przy zerowym budżecie. Benchmark nie gwarantuje <2 s ani osiągalności LB. Metadane wskazują 58c3a5f (lokalna implementacja przed commitem 31969b0).
