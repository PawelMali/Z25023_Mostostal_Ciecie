# Roadmap — ścieżka pakietowa P

## Aktualizacja P6.1 — 2026-12-16 (nadrzędna wobec historii)

Stan 2026-12-16: P6.1 zakończony w zakresie prób potwierdzonych przez użytkownika. Aktualna konfiguracja produkcyjna: układ 1 SER–SER–STD–STD, klasyczny ProductionLogic z optimizePackages:true, bez dodatkowego balansowania. Układ 6 i Balanced AutoTarget pozostają kierunkiem badawczym, nie domyślną recepturą PLC. Szczegóły: [P6_1.md](P6_1.md).

| Etap | Odbiór |
|---|---|
| P6.1A–C | Audyt, ustawienia, wspólna receptura i integracja |
| P6.1D–E | Niezależna geometria i CAD zaakceptowane |
| P6.1F | 218/218 benchmark, 79 236/79 236 skaner |
| P6.1G | Próby zakończone powodzeniem według użytkownika |
| P6.1H | Aktualizacja dokumentacji |

P7/P8 dla układu 6 pozostają odrębnymi zadaniami; nie uznawać prób układu 1 za kwalifikację układu 6.

---

## Aktualna kolejność po P6 — 2026-12-13

| Etap | Stan i zakres |
|---|---|
| P0–P5B | Zakończone w uzgodnionym zakresie |
| P5C | Zakończony: selektor, analiza progu, AutoTarget WPF, 25 Passed |
| P5D | Zakończony: porównanie sześciu układów i rozkładów, badawcza opcja rozszerzenia K |
| P6 | Zakończony: decyzja użytkownika o układzie 6, bez kwalifikacji mechanicznej |
| P7.1 | Następny: próg 1750 jako konfigurowalna wartość początkowa |
| P7.2 | Opcja odłożona: konfigurowalny limit/adaptacyjne K+4 i więcej, odtworzenie i testy przed wdrożeniem |
| P7.3 | Analiza taktów jednostemplowych i małych |
| P7.4 | Kompromis momentu i równomierności siły |
| P7.5 | Końcowy benchmark układu 6 |
| P8 | Regresje, kwalifikacja PLC/prasy, finalne ustawienia i uporządkowanie |

Szczegóły: [P5C_P6.md](P5C_P6.md).

---

## Aktualna kolejność po P5B — 2026-12-13

| Etap | Stan i zakres |
|---|---|
| P5A.1–2 | Zakończony: Moment 8, stałe fazy, niewielki dodatkowy zysk z iteracji |
| P5.0 | Zakończony audyt matematyczno-algorytmiczny; uzasadnienie zmiany faz i K |
| P5B.1–9 | Zakończone: dekompozycja, pokrycia, beam, przypisania, łączenie, K…K+3, Release, WPF, skaner układu 6 |
| P5C | Automatyczny wybór receptury z istniejących kandydatów. P5C.1: jawny badawczy próg P, najmniejsze K spełniające próg, rozstrzygnięcia i jawny brak spełnienia; P5C.2: pomiary progów i kosztu; P5C.3: integracja po akceptacji |
| P5D | Porównanie sześciu układów na wspólnych budżetach i progach, Pareto, wagi zleceń jeśli dostępne |
| P6 | Wybór fizycznego układu po ocenie mechanicznej i ekonomicznej |
| P7 | Strojenie tylko uzasadnionych ograniczeń mechanicznych |
| P8 | Regresje, kwalifikacja PLC i prasy, finalna decyzja o domyślnym generatorze |

P5B już obejmuje zmienną liczbę faz, więc wcześniejszy plan P5C dotyczący implementacji dodatkowych faz jest zastąpiony wyborem receptury. Szczegóły odbioru [P5B.md](P5B.md).

---

**Obowiązuje na gałęzi `Seratacja-Pakiety` od 2026-12-10.** Baza: `Seratacja-BalanceTool`, commit `f9b53c918803240a0fb7d5bc329a9c0e7873e84b`. Etapy M są zamrożone po M4B.2; M4B.3 i dalsze nie są zadaniami tej gałęzi.

| Etap | Zakres | Kryterium odbioru |
|---|---|---|
| P0A | Gałąź i dokumentacja | Odrębny commit dokumentacyjny; bez zmian C# |
| P0B | Porządkowanie kodu | Jednoznaczna granica aktywnego kodu i Experimental; kompilacja, zachowanie wizualizacji oraz porównanie masek, faz, noża i liczby taktów na próbie STD/SER; odnotować znane naruszenia Dmax, nie poprawiać ich po cichu |
| P0C | Limit przesuwu w pakietach | Każdy wydany plan ma dodatnie przesuwy <= MaxDisplacement, także przez granicę okresu; geometria dokładnie raz, niepuste maski, dokładnie jedno cięcie, poprawna pozycja noża; jawny brak planu przy niepowodzeniu |
| P1 | ToolLoadAnalyzer | Metryki pojedynczej maski i okresu; ręcznie sprawdzalne przykłady, offset SER i bit 31 |
| P2 | WPF + benchmark bazowy | 109 przypadków STD + 109 SER, wersja Release, pełne metryki i błędy; wspólna baza K0 po P0C |
| P3 | Konfigurowalne moduły | 4×8, sześć układów SER/STD, zgodne mapowanie fizycznych bitów, offset, walidator i UI; bez SER nadal 32 STD; nie udostępniać nieobsługiwanych układów generatorowi |
| P4 | Generator dla dowolnego układu | Legalne pakiety w nieciągłych strefach, pierwsza próba układu 6; zachować STD i układ 1; geometria, Dmax, nóż; brak planu jawny |
| P5 | Optymalizacja mechaniczna i porównanie | P5A moment, P5B fazy, P5C budżet dodatkowych taktów, P5D benchmark sześciu układów i Pareto |
| P6 | Wybór kandydatów | Porównanie kompromisów K/obciążenie i wykonalności fizycznej; nie zakładać zwycięzcy |
| P7 | Dalsze strojenie SER | Wybrany układ po P6; bez zmian STD i nowych solverów |
| P8 | Kwalifikacja | Regresje, finalna kolejność PLC, czas obliczeń i kwalifikacja mechaniczna przed produkcją |

## P0B — plan sprzątania (bez zmiany działania)

1. Spisać zależności w Core, Optimization, MainWindow.xaml(.cs), UI, testach i .csproj. Sprawdzić wywołania z projektu nadrzędnego, jeżeli dostępny lokalnie. Zapisać próbki aktualnego zachowania przed przenoszeniem.
2. Wydzielić aktywne wspólne typy i matematykę (PositionMath, RequiredOperation/OperationKind); przenieść eksperymentalne metody walidacji wyników solverów poza aktywną odpowiedzialność, zachowując kompatybilność. Nie wyrywać zależności bez sprawdzenia.
3. Przenieść klasy CP-SAT, Intervals, Hybrid, MCF, FixedPhase, modele i benchmarki do jednoznacznie oznaczonego katalogu/namespace Experimental; analogicznie oddzielić ich testy. Zachować kompilowalność. Oddzielić eksperymentalne kontrolki i handlery WPF od normalnej symulacji i skanera pakietów (np. osobny panel/partial); nie mieszać zmian merytorycznych z przenoszeniem plików.
4. Nie usuwać Google.OrTools, dopóki kompilowane eksperymenty go wymagają. Osobny projekt eksperymentalny tylko jeśli rzeczywiście upraszcza zależności i po uzgodnieniu; bez ingerencji w lokalny .slnx. Nie usuwać archiwów testów i wyników.
5. Kompilacja Release, wybrane istniejące testy, ręczne porównanie normalnego WPF STD/SER. Potwierdzić brak zmiany zachowania, zarejestrować znane błędy Dmax. Osobny commit użytkownika.

## Odbiór P0B — 2026-12-10

P0B: reorganizacja zakończona w [7fafd98](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/7fafd986a1aaa65d1cd932d1baa952bb6765f5a3). Według listy kontrolnej użytkownika potwierdzono kompilację Release, testy Core, symulacje STD i SER. Nie potwierdzono skanera pakietowego ani benchmarku eksperymentalnego; brak wyników porównania masek, faz, noża i K przed/po oraz liczby Passed. Odbiór organizacyjny; weryfikację różnicową uzupełnić w P0C. Asystent sprawdził drzewo, różnice i wybrane pliki, nie uruchamiał kompilacji.

Core: PositionMath, RequiredOperation/OperationKind, ProductionLogic i ProductionValidator (ValidatePeriod, ValidateDisplacements, ValidateKnife). Experimental: solvery, modele, OptimizationResultValidator delegujący walidację do Core, OptimizationBenchmark. MainWindow.Experimental.cs wydziela handler, a XAML zawiera rozwijaną sekcję eksperymentalną. Google.OrTools pozostaje w tym samym projekcie. Testy rozdzielone na Core i Experimental; PackageBenchmarkTests.cs zachował namespace Tests.Optimization. Normalny WPF nadal używa optimizePackages:true, skaner legacy bez tej opcji. ProductionLogic zmienił jedynie import; Dmax nadal nie jest wymuszany.

## P0C — pierwotny plan (historyczny zakres)

- Źródło limitu: `MachineConfig.MaxDisplacement` (domyślnie 900 mm); ticki 0,01 mm. Nie hardkodować 900 w logice.
- Rozpatrywać fazy produkcyjne modulo L + BladeWidth, po scaleniu identycznych faz i sprawdzeniu konfliktów masek. Dla posortowanych unikalnych faz wymagać 0 < d <= Dmax dla każdej różnicy oraz L + BladeWidth + pierwsza faza - ostatnia faza. Przy jednym takcie odstęp jest równy okresowi.
- Przed zaakceptowaniem planu bazowego oraz każdego przesunięcia/połączenia pakietów sprawdzać wszystkie odstępy. Jeżeli naruszone, próbować przesunąć całe pakiety; następnie podział/ponowne pakowanie rzeczywistych operacji w brakującą fazę. Sprawdzić globalnie geometrię, maski i cięcie; przeliczyć synchronizację noża. Nie wstawiać pustych taktów ani dodatkowych otworów, nie obcinać przesuwu i nie powielać uderzeń.
- Jeżeli metoda heurystyczna nie znalazła planu, zwrócić czytelny błąd (nie dowód niewykonalności), nie wypuszczać wadliwego harmonogramu. Rozruch osobno, nie maskować błędu zerowym przesuwem pierwszego taktu okresu.
- Weryfikacja: ValidatePeriod, ValidateDisplacements, ValidateKnife na finalnym okresie; 900,00 i 900,01 mm, odstęp przez granicę, przypadek wymagający naprawy, STD/SER, regresja 109+109. Zachować kontrakt PLC. Raportować liczbę przypadków poprawnych oraz braków rozwiązania i maksymalny przesuw; nie deklarować ukończenia bez wyników.
- Dolna granica K >= ceil((L + BladeWidth)/Dmax) jest tylko warunkiem koniecznym. Nie gwarantuje poprawnej geometrii ani możliwości cięcia.

## Odbiór P0C — 2026-12-10

P0C zakończony w uzgodnionym zakresie, kod [d870099](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/d8700991184afb841cda0e79cc6e3543f64b3a5c). W benchmarku Release (OptimizePackages=true, limit 900 mm) 109/109 STD i 109/109 SER poprawnych okresów; zero błędów geometrii, przesuwu i cięcia. STD: 33 naruszenia usunięte, maksymalny przesuw 1043,60 → 889,00 mm, suma taktów 415 → 488. SER: 508,00 mm i 1124 takty bez zmian. Wyniki lokalne przed commitem kodu, metadane b3e69f8. Asystent ponownie przeliczył przekazane CSV i sprawdził zmiany kodu na GitHub. Liczby Passed testów jednostkowych i osobne wyniki ręcznej symulacji nie zostały przekazane. Nie przeprowadzono kompilacji przez asystenta.

HasValidCyclicDisplacements normalizuje fazy do okresu L+BladeWidth w tickach, usuwa powtórzenia i sprawdza cykliczne odstępy. CalculateOptimalKnifePosition w STD odrzuca zbyt duże odstępy i próbuje kolejnej liczby pakietów przed wyborem noża; przy wyczerpaniu prób zgłasza wyjątek. TryOptimizePasses odrzuca połączenia naruszające Dmax, GenerateProductionSteps sprawdza fazy pełnego kompletu pakietów (pierwszy detal, STD/SER, także bez optymalizacji). MainWindow.RunSimulationButton_Click odrzuca brak pełnego okresu lub błędy trzech walidatorów przed wyświetleniem receptury. Nie zmieniono formatu PLC. Kontrola dotyczy stanu ustalonego; rozruch i wygaszanie nie są objęte tym dowodem. Bezpośredni odbiorcy ProductionLogic nadal muszą walidować końcowy okres. Nie wdrażamy ogólnej heurystyki naprawy przez przesuwanie/dzielenie pakietów SER: przy braku poprawnego planu zgłaszamy wyjątek, nie dowód niewykonalności. W P4/P5 ponownie sprawdzić Dmax dla nowych układów.

## P1 — analizator obciążenia

P1.1: metryki jednej maski, 4 moduły x 8, siły jednostkowe, rzeczywiste pozycje, liczba STD/SER, F, M, C, D oraz D/F². P1.2: agregaty okresu z TOOL_LOAD (nie uwzględniać rozruchu). P1.3: mały zestaw ręcznie obliczonych testów (symetria, offset SER, bit 31, rozkład modułów i agregaty); nie rozbudowywać testów bez potrzeby. Model względny, bez siły gilotyny. W P1 nie zmieniać generatora, WPF ani solverów; integracja pomiarów i wizualizacja P2.

## Odbiór P1 i P2 — 2026-12-10

P1 i P2 zakończone funkcjonalnie, kod [5367852](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/5367852a2e3bff733d7cf814fef88ca271e5e52d). P1: Core/ToolLoadAnalyzer.cs, CycleLoad, PeriodLoad; 8 Passed zgłoszone przez użytkownika. P2: zakładka Obciążenie narzędzia, UI/ToolLoadVisualizerControl, ToolLoadStepControl, RangeGaugeControl, osobne przewijane panele z GridSplitter, numeracja i indywidualne momenty, czerwony STD, zielony SER, niebieski środek nacisku, wskaźniki i wykresy. Użytkownik zaakceptował wizualizację. RunBaseline rozszerzono do schema 3; 109/109 STD i 109/109 SER OK, 488/1124 taktów, maksymalny przesuw 889/508 mm. Asystent odczytał CSV, niezależnie przeliczył RMS z masek (218/218 zgodnych) i sprawdził commit kodu; nie uruchamiał kompilacji. Metadane raportów wskazują 97356ef z lokalnymi zmianami przed pushem.

## P3–P4 — nowa kolejność i audyt implementacyjny

Decyzja użytkownika 2026-12-10: zmiana kolejności. STD bez seratacji pozostaje bazą, bez optymalizacji na tym etapie. Najpierw konfigurowalny układ modułów, następnie generator dla różnych układów, porównanie sześciu układów, wybór i dopiero optymalizacja SER. Konfiguracja 6 (STD–SER–SER–STD) pierwszym kandydatem, nie zatwierdzonym optimum. Dominująca seratacja: 11948 z 15655 aktywacji (76,32%). Ciągłe SER 8..23 pozwala zachować obecny przeplot; STD 0..7 i 24..31 wymaga uwzględnienia fizycznych przerw. Nie wolno traktować listy 16 dostępnych indeksów jak 16 kolejnych pozycji o skoku 33,3 mm. Zachować fizyczne bity PLC.

P3/P4: wspólny typ/mapowanie modułów w MachineConfig, domyślnie układ 1, bez SER wszystkie 32 STD; zachować zgodność dotychczasowego JSON. Zmienić GetSerrationZoneMask na IsSerrationPunch per fizyczny indeks; ProductionValidator już korzysta z IsSerrationPunch i GetPhysicalPunchPosition, ToolLoadAnalyzer analogicznie. StepVisualizerControl ma dwa bezpośrednie sprawdzenia i < SerrationMaxPunches do zastąpienia. W ProductionLogic zakresy min/max są założone w GenerateProductionSteps, FindPassConnections, GeneratePassPlacements, CalculatePassesForChunk, CreatePass, GetEffectiveMaxPunches i CalculateOptimalKnifePosition. P4: zachować działające ścieżki STD i układu 1; dla nieciągłych stref enumerować legalne fizyczne ciągi o kroku A dla przeplotu A/B, a nie kompresować indeksy; każda pozycja musi mieć wymagany typ. Pojemność wynika z najdłuższego legalnego ciągu dla danego skoku, nie samej liczby stempli. Rozważyć prostą procedurę wyboru/rozbijania pakietów lub kandydatów z istniejącej geometrii bez solvera. Nóż i cykliczny Dmax sprawdzić na pełnym okresie; porównać regresję maska/faza/CUT dla bazowych trybów. Eksperymentalnych solverów nie przebudowywać, zabezpieczyć przed uruchamianiem dla niewspieranych układów. W P3 nie udostępniać produkcyjnie układu, którego generator jeszcze nie obsługuje.

P3.1 model układu i mapowanie typu stempla, P3.2 maski/offset/walidacja/UI, P3.3 regresja ustawień domyślnych i ograniczenie eksperymentów. P4.1 układ 6 jako pierwszy przypadek nieciągłej strefy STD, P4.2 pozostałe konfiguracje, P4.3 pełna regresja. Nie ustalać nowej funkcji kosztu przed P5.

## Odbiór P3 — 2026-12-11

P3 zakończony 2026-12-11 w [18a0df5](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/18a0df5628431680813dcd057456435372406cfa). MachineConfig.ToolLayout (SerrationModuleLayout, wartości 1–6, domyślnie 1) i IsSerrationPunch rozpoznają fizyczne moduły; GetPunchIndices(bool) i GetSerrationZoneMask udostępniają indeksy i maskę. ProductionLogic deleguje maskę, StepVisualizerControl używa IsSerrationPunch w obu miejscach. GetPhysicalPunchPosition, ProductionValidator i ToolLoadAnalyzer korzystają ze wspólnej klasyfikacji. Bez SER nadal 32 STD; w układzie 1 zachowano starszy SerrationMaxPunches. Dla układów 2–6 generator ma tymczasową blokadę w konstruktorze. OptimizationBenchmark.Run, RunArcCover i RunFixedPhaseComparison mają niezależną blokadę eksperymentów; RunBaseline pozostaje ścieżką aktywną. Użytkownik potwierdził 8/8 MachineConfigTests i zmianę WPF. Nie uruchamiano kompilacji przez asystenta. Regresja P2/P3: porównano rzeczywiste CSV, 109+109 OK, 1612/1612 identycznych masek, 46/47 kolumn identycznych w każdym wierszu, jedyne różnice w PlanningMs. Nowe układy nie są jeszcze obsługiwane przez generator.

## P4 — plan historyczny

P4 do rozpoczęcia: niezależna analiza matematyczna i implementacyjna przed zmianami C#. Priorytet układ 6 (STD–SER–SER–STD), następnie wspólne rozwiązanie dla pozostałych. Nie zakładać, że dzielenie na ciągłe strefy jest najlepsze; rozważyć fizyczne ciągi arytmetyczne, maski przesuwane bitowo, rozkład na klasy reszt, pakiety nieciągłe i deterministyczne przeszukiwanie ograniczone geometrią. W tickach uwzględnić fazy operacji STD/SER i sąsiednich detali modulo L+BladeWidth; nie mylić fazy z fizycznym przesuwem. Sprawdzić ograniczenia pełnego okresu, synchronizację noża, przypisania bez duplikatów i konfliktów. Ocenić złożoność i ryzyko, zachować ścieżkę STD bez SER i układ 1 jako regresję. Bez nowych solverów ogólnego przeznaczenia; dowód minimum K nie jest wymagany. Najpierw legalny generator i pomiary P5, później P7 optymalizacja mechaniczna.

P4.0: niezależny audyt i wybór koncepcji, bez zmian repozytorium. P4.1: pierwsza implementacja układu 6; P4.2: pozostałe układy; P4.3: pełna regresja. Nie przesądzać o podziale algorytmu przed audytem.

## Odbiór P4.0 — 2026-12-11

P4.0 zakończony 2026-12-11. Użytkownik zaakceptował kierunek V3: deterministyczny generator pakietów według faz okresu, bez solverów. Raport Mostostal_P4_0_raport(1).md i archiwum Mostostal_P4_0_prototyp_i_wyniki(1).zip dostarczone w rozmowie. Niezależnie ponownie uruchomiono p4_prototype.py oraz p4_kontrole.py: 2834/2834 wyników, 1308/1308 kontroli i 13/13 prób granicznych zgodnych z archiwum po pominięciu PythonMs. Wyniki i opis matematyczny utrwalono w [P4_0.md](P4_0.md). Nie wykonano kompilacji C# ani pomiarów mechanicznych; pliki źródłowe prototypu i surowe CSV pozostają w archiwum użytkownika. Nie zmieniono kodu produkcyjnego.

P4.1a: przenieść blokadę z konstruktora ProductionLogic na CalculateOptimalKnifePosition i GenerateProductionSteps; nowy Core/PhasePackagePlanner.cs, katalog (ID, fizyczny indeks, faza, przesunięcie okresu) z BuildRequiredOperations i MachineConfig. P4.1b: zachłanne pokrycie operacji, deterministyczne remisy. P4.1c: nóż, naprawa luk Dmax i gotowy okres; niezależna walidacja. P4.1d: odtworzyć obie reguły przypisania z prototypu, bez nowych wag. P4.1e: benchmark C# przed integracją WPF. P4.1f: integracja gotowego okresu z WPF/PLC, osobna rekonstrukcja skończonej partii i rozruchu, kontrola danych startowych. P4.2: pozostałe układy (także układ 1 w porównawczej ścieżce V3); P4.3: pełna regresja starej ścieżki STD/układu 1. Nie zastępować działającego generatora domyślnego na tym etapie.

## Odbiór P4.1 — 2026-12-12

P4.1a–e zakończone 2026-12-12, kod [7e86fd6](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/7e86fd6448008e9853142e3f19a6edc3b52b8eb3). Core/PhasePackagePlanner.cs: PhaseAssignment, PhaseBalanceMode (None/Force/Joint), katalog rzeczywistych przypisań, zachłanne pokrycie, wymuszenie fazy noża w razie potrzeby, naprawa cyklicznych luk, dwa przebiegi lokalnego balansu, gotowy okres z monotoniczną Delta, CUT na końcu i trzy walidacje ProductionValidator. Blokada starego generatora przeniesiona z konstruktora na wejścia planowania. RunBaseline obsługuje opcjonalny phaseBalanceMode, zachowuje 47 kolumn schema 3; StandardChunks puste dla V3. Testy PhasePackagePlannerTests 10/10 Passed zgłoszone przez użytkownika. Benchmark Release układu 6: 327/327 OK, 3216/3216 masek wraz z fazami, przesuwami, nożem i CUT zgodnych z niezależnym ponownym uruchomieniem Python (None 0 przebiegów, Force/Joint 2). Zweryfikowano geometrię i metryki z masek. Nie uruchomiono .NET przez asystenta. WPF, PLC, rozruch i stara ścieżka pozostają bez zmian. Regresja 109+109 starego generatora po P4 jeszcze do wykonania.

P4.1f zakończony funkcjonalnie 2026-12-12, kod [58ec345](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/58ec34505255feb87c028beae3f10e22e3930ef6). Użytkownik potwierdził WPF i 0 błędów skanera. MainWindow: V3 dla SER w układzie 6, None/Force/Joint (Force domyślny porównawczo), STD i układ 1 pozostają na starym generatorze. GeneratePeriod jest źródłem okresu V3; wspólne RenderLoopSequence dla obu ścieżek. ExpandPeriod odtwarza maski skończonej partii z faz i fizycznych pozycji stempli (dT+h+x_i), dynamicznie dobiera ujemne indeksy odcinków rozruchowych do noża, zaczyna od zsynchronizowanego taktu z CUT i przesuwem 0; StepVisualizerControl rysuje je pomarańczowo. STD także używa ExpandPeriod do kaskady; terminal STD pozostaje na dawnych allSteps. Użytkownik zaakceptował tę wizualizację bez osobnego cięcia przygotowawczego. Kaskada to podgląd, nie kompletna receptura skończonej partii: pierwsza ramka z CUT i stemplem jest taktem symulacyjnym, nie dodatkowym poleceniem PLC; wygaszanie, kompletność wszystkich cięć i przejściowe posuwy nie są niezależnie kwalifikowane. Statystyki i tabela pętli dotyczą wyłącznie okresu ustalonego. Skaner RunLegacyFuzzTestButton_Click działa przez Task.Run, dobiera generator jak WPF, pobiera marginesy, typ, zakres noża, SER i balans z formularza, waliduje geometrię, posuwy, nóż i ostatni CUT. 2201 długości całkowitych 300–2500 mm × 9 podziałek 11,1–99,9 mm = 19809 przypadków, 0 błędów zgłoszone przez użytkownika po poleceniu uruchomienia Release/SER/6/Force; dokładne marginesy, typ, konfiguracja i czas nie zostały przesłane w raporcie. To nie jest niezależnie odtworzony benchmark ani test wszystkich trybów/układów. Asystent sprawdził kod i HEAD, nie kompilował. P4.3 regresja 109+109 starej ścieżki nadal do wykonania.

Kontrakt PLC uzgodniony 2026-12-12: przed uruchomieniem zgeneralizowanej pętli materiał jest przeprowadzony do noża, PLC samodzielnie wykonuje jednorazowe cięcie przygotowawcze. Nie jest ono częścią okresu ani osobnym krokiem wizualizacji. Pętla od kroku po cięciu do kroku z cięciem, pierwszy i każdy kolejny posuw dodatni, suma L+BladeWidth, dokładnie jedno cięcie na końcu. Pierwsze i kolejne wykonania identyczne; StartupDisplacement zachowany dla kompatybilności, równy StandardDisplacement, kolumna startowa usunięta z WPF. Zakaz samodzielnego cięcia i pustych taktów dotyczy okresu produkcyjnego, nie osobnej procedury przygotowawczej PLC. Materiał rozruchowy nie jest produktem pełnowartościowym. Sterownik i projekt nadrzędny nie były kwalifikowane.

Decyzja użytkownika 2026-12-12: moment mimośrodowy nadrzędnym kryterium mechanicznym, równomierność siły uzupełniająca, K ograniczeniem ekonomicznym. Maksymalny |M| i RMS M badać oddzielnie; nie uzgadniano jeszcze ostatecznej hierarchii tych dwóch miar ani limitów mechanicznych. Nie mylić M z mimośrodem C=M/F. None/Force/Joint są referencjami, nie docelowym optimum. P4.2 udostępnić i zweryfikować V3 dla sześciu układów, w tym 1 w odrębnej ścieżce porównawczej; P4.3 regresja. P5A minimalizacja momentu przy stałych fazach/K (np. leksykograficzne deltaH, deltaB; badać także szczyty), P5B zmiana zestawu faz przy stałym K, P5C nowe fazy i grupowe przenoszenie operacji z budżetem dodatkowych taktów, P5D porównanie sześciu konfiguracji i fronty Pareto K/MaxAbsMoment/RmsMoment/CV, P6 wybór układu, P7 dalsze strojenie, P8 kwalifikacja. Zachować wspólną bazę K0 starego układu 1, jawnie raportować także K startowe V3 na układ. Budżety K0, K0+1,+2,+3 oraz +floor(10/20/30% K0) to próby, nie limity produkcyjne. Przy dodawaniu faz nie oceniać samego spadku RMS wskutek zwiększenia mianownika K: raportować też H=sum(M²), maksimum, czas i CV. Bez nowych solverów, nie zmieniać STD. Optymalizacja mechaniczna przed wyborem fizycznego układu, zastępuje wcześniejszą kolejność P5–P7.

## Stan do wznowienia

P0A zakończony w c09075c. P0B zakończony organizacyjnie w 7fafd98 (zakres weryfikacji powyżej). P0C zakończony w d870099 w uzgodnionym zakresie, 218/218 w raportach. P1 i P2 zakończone funkcjonalnie w 5367852. P3 zakończony w 18a0df5, regresja 218/218 i 8/8 testów konfiguracji. P4.0 zakończony, wybrano V3. P4.1a–e zakończone w 7e86fd6. P4.1f zakończony w 58ec345. P4.2–P4.3 zakończone w 90eaf55. **P5A — minimalizacja momentu przy stałych fazach do rozpoczęcia**, dalej P5B–D przed P6.

---

## Odbiór P4.2–P4.3 — 2026-12-12

P4.2–P4.3 zakończone 2026-12-12, kod [90eaf55](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/90eaf55ec3efe913f27d32517930a2d19902b9d5). Bez zmian rdzenia PhasePackagePlanner, ProductionLogic, ProductionValidator i OptimizationBenchmark. WPF: Generator SER Auto (STD i SER/1 legacy, SER/2–6 V3) lub V3 (SER/1–6, STD nadal legacy). ShouldUsePhasePackagePlanner wspólna dla wizualizacji i skanera; ToolLayout z JSON, Force nadal domyślny porównawczo, blokady Experimental bez zmian. Użytkownik potwierdził WPF i skaner po próbach P4.2, bez osobnych logów per układ/tryb. Release: 1962/1962 OK, 20721/20721 masek i uporządkowanych faz, przesuwów, CUT i pozycji noża identycznych z ponownie uruchomionym p4_prototype.py (None sweeps=0, Force 2, Joint 2). Wszystkie okresy przeszły verify(); zgodność RMS/CV/max moment/mean i max mimośrodu z tolerancją numeryczną do 9,1e-13. Regresja P4.3: 218/218 OK, 1612/1612 masek zgodnych z P3; 46/47 kolumn identycznych w każdym wierszu, różni się tylko PlanningMs. Surowe raporty poza repozytorium. Nie kwalifikowano PLC, fizycznej prasy ani stanów przejściowych. Następny etap P5A: minimalizacja momentu przy stałych fazach/K; None, Force, Joint zachować jako referencje. Nie wybierać fizycznego układu przed P5D/P6.

# Archiwum ścieżki M — stan bazowy f9b53c9

Poniższy zapis jest zachowany dla odtwarzalności. Dawne cele, następne etapy, polecenia i statusy odnoszą się wyłącznie do zamrożonej ścieżki M; nie obowiązują w ścieżce P. Historyczne oznaczenia P0/P1 w raportach M oznaczają odpowiednio dopuszczalność i dowód minimum, nie etapy P0/P1 nowej ścieżki.

# Plan rozwoju optymalizatora

**Stan na 10 grudnia 2026 r.** M0 zakończone w [1505788](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/1505788dc62fc77383e609056163171e30d6216b). W repozytorium pozostaje numeracja M0–M6. Testy M1A przeszły (2/2), kod zapisano w [ba48308](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/ba48308efdce689cd9a2e5c5c6441e9819849e62). M1A zakończony. M1B zakończony w ograniczonym zakresie ([a0e297d](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/a0e297d0549e8f52951386d0c838290e2e17b6ea)); M1C zakończony ([1256c57](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/1256c5738af4d0c9247cc0771afc498d44a71f7e)); M1D zakończony ([2bd32d5](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/2bd32d565ec5a644da81df2864d131b6ca8dab38)); M1E zakończony ([af5713a](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/af5713a03608ac59a1f5216bd04f0e2388c7d7c5)); M1F zakończony ([b40249d](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/b40249d4cfe2915e352de0cc4b846ff4429189dd)); M1G i M1 zakończone ([82efb9d](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/82efb9d5f56f630b48b1cb0a511548ad42fe2ba7)); M2A zakończony ([0ecf57c](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/0ecf57c54164ec3f9a478559ef408772d9d06d7c)); M2B zakończony ([685c32e](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/685c32e037c5c60bd2e23b39f27f15945732fcd7)); M2C i M2 zakończone w zakresie benchmarku ([813a409](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/813a4098005e00ea8f134d05720d31f71ad4dc2b)); M3A.1 zakończony analitycznie, M3A.2 zakończony w uzgodnionym zakresie ([f118866](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/f1188663af978f2df021a3d6b76c63061a06964d)); M3A.3 zakończony (testy [3e562b4](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/3e562b48d3c49161e6d2a13ca0c016b8fe0711c0)); M3A.4 zakończony w ograniczonym zakresie: [bazowy Release](benchmarks/README_M3A4.md), [commit archiwum 7eb3397](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/7eb339707c17f3253c4565131ff6a46c885e68e5). 436/436 P0/P1, 218/218 zgodnych K, brak przekroczeń 2 s; Hybrid maks. 235,328 ms STD i 3,682 ms SER, 157/218 przypadków bez CP-SAT. Pojedyncze serie, nie gwarancja wydajności. Kod produkcyjny bez zmian. M4A.1 zakończony: zatwierdzono B=Σ(STD_i+SER_i)² jako jedyny główny cel opcjonalnego balansu (minimalizacja wariancji przy stałym N i K). M4A.2 zakończony w zakresie implementacji i benchmarku, kod [1757073](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/175707382e9b63b251589d8e01ec6110c082718b), 5/5 Passed według użytkownika, 218/218 P0/P1, 59/218 silniejszych granic geometrycznych, 54/218 bazowych planów z dowodem globalnego optimum B. Wyniki i ograniczenia: [README_M4A2.md](benchmarks/README_M4A2.md). M4B.1 zakończony w zakresie implementacji i trzech regresji, kod [1dab317](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/1dab3170b88a756534f3ddf60a7dd91e657719e7), HEAD po merge [363c956](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/363c956ce69777a5addc1711bd49bef3ba10c9fd). Użytkownik potwierdził 3/3 Passed: B 785→421, 637→625, 386→384; optimum ustalonych faz we wszystkich, globalne w A i C. Szczegóły: [README_M4B1.md](benchmarks/README_M4B1.md). M4B.2 zakończony w zakresie pięciu testów i benchmarku, kod [31969b0](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/31969b0cd71a7790982bb27e714b7ef3ee421213). 5/5 Passed według użytkownika; 872/872 P0/P1, 436/436 par o zgodnym optimum ustalonych faz; zero timeoutów w serii 100 ms. MCF średnio 0,578 ms vs CP-SAT 6,622 ms (11,47×), maks. 2,657 ms w tej serii. 104/218 globalnych dowodów, 114/218 pozostaje bez dowodu; B 355640→350944, LB 319724. MCF wybrany jako docelowy balancer ustalonych faz, CP-SAT jako referencja; integracja dopiero M4B.5. [Raport M4B.2](benchmarks/README_M4B2.md). Następny prompt to [M4B.3](PROMPTS.md#m4b-3).

## Co zmieniło się po M0

| Pierwotny plan rozmowy | Obecny etap | Decyzja po weryfikacji |
|---|---|---|
| M0 | M0 | Ustalenia użytkownika z [MACHINE.md](MACHINE.md) są wiążące. Zachować zależność położenia SER od offsetu. |
| M1–M4 | M1A–M1G | Najpierw testy i dokładna geometria. Limit 900 mm obejmuje granicę okresów i każdy model zmieniający fazy. |
| M5–M7 | M2A–M2C oraz M3A | Badać algorytm łukowy jako dolną granicę i źródło kandydata. O akceptacji decydują pełna walidacja i dowód minimum. |
| M8 | M1E–M1F oraz M3B | Konieczne poprawki modelu poprzedzają pomiary wydajności. Redukcje dobierać po profilowaniu. |
| M9–M10 | M4A–M4B | Opcjonalne kryteria obciążenia. Istnieje `RefineBalance`. Pominąć zużycie stempli i arbitralny próg 8. |
| M11–M13 | M5A–M5B | Integracja standardowej pętli z WPF bez zmiany kontraktu PLC. Rozruch i zakończenie pozostają poza optymalizacją. |
| M14 | M6 | Audyt, regresje, wydajność i dokumentacja. Osobno odbiór urządzenia przez użytkownika. |

## Kolejność pracy

Każdy identyfikator w pierwszej kolumnie otwiera samodzielny prompt. Po sprawdzeniu podetapu zapisać stan i wynik w ostatniej sekcji. Nie zakładać, że kod z lokalnej sesji został już wypchnięty na GitHub.

| Prompt | Zakres | Warunek zakończenia |
|---|---|---|
| [M1A](PROMPTS.md#m1a) | Testy przed zmianą kodu | Sprawdzone środowisko xUnit i wynik pierwszego testu bez zmian logiki. |
| [M1B](PROMPTS.md#m1b) | Konfiguracja przesuwu i dokładność wejścia | Zakończony: dodano limit, potwierdzono zgodność starego i własnego JSON, w kodzie F2 i wspólny zakres UI. Zgodnie z decyzją użytkownika pozostawiono Load() i odłożono walidację konfiguracji; ręczne sprawdzenie WPF niepotwierdzone. |
| [M1C](PROMPTS.md#m1c) | Geometria w tickach | Zakończony: geometria STD/SER w tickach, G01, 7/7 SER, testy manualne OK; 109/109 benchmarków zgodnych z referencją M0. |
| [M1D](PROMPTS.md#m1d) | Walidacja harmonogramu | Walidator wykrywa zły przesuw cykliczny, pustą maskę, niedozwolone bity i błędne cięcie. |
| [M1E](PROMPTS.md#m1e) | Pełny model referencyjny | Zakończony: 12/12 Passed, wspólny Dmax, granica komponentów, STD/SER po 109/109 z P1, brak błędów walidacji. |
| [M1F](PROMPTS.md#m1f) | Niepuste fazy w modelu uproszczonym | Zakończony: skojarzenie, Dmax, granica komponentów, fallback; 15/15 testów, 218/218 P1, brak błędów i fallbacków, wszystkie przypadki < 0,45 s. |
| [M1G](PROMPTS.md#m1g) | Porównywalny benchmark C# | Zakończony: P0/P1 niezależne, 37 kolumn, czasy i przesuwy, JSON schema 2, wybór trybu WPF, 436/436 P0/P1. |
| [M2A](PROMPTS.md#m2a) | Transformacja faz na łuki | Zakończony: 7/7 Passed; transformacja w obu kierunkach i zgodność wszystkich przypisań w czterech przypadkach STD/SER. |
| [M2B](PROMPTS.md#m2b) | Minimum pokrycia z cięciem | Zakończony: 300/300 instancji enumeracyjnych, 218/218 poprawnych pokryć i zgodnych przypisań, 203/218 LB_arc równe optimum. |
| [M2C](PROMPTS.md#m2c) | Weryfikacja kandydata i pełny model | Zakończony: D01–D04, 218/218 P0/P1, zgodność K z Phase, 157/218 bez CP-SAT. |
| [M3A](PROMPTS.md#m3a) | Kontrakt dowodu, kwalifikacja, testy różnicowe i profilowanie | Podetapy M3A.1–M3A.4 poniżej. |
| [M3B](PROMPTS.md#m3b) | Wspólny budżet i wybór implementacji | Podetapy M3B.1–M3B.2 poniżej; bez osłabienia P0/P1 ani celu czasu. |
| [M4A](PROMPTS.md#m4a) | Wybór miary obciążenia | Zatwierdzono kryteria miękkie i kolejność ich oceny lub świadomie odłożono balans. |
| [M4B](PROMPTS.md#m4b) | Opcjonalne równoważenie | Po poprawie K pozostaje stałe, P0 jest ponownie sprawdzone, a błąd lub limit czasu zachowuje poprzedni poprawny plan. |
| [M5A](PROMPTS.md#m5a) | Wybór planu i pętla PLC | Zweryfikowana pętla zaczyna się po cięciu i kończy cięciem. Pierwszy przesuw pozostaje dodatni, a suma wynosi T. |
| [M5B](PROMPTS.md#m5b) | WPF i obsługa błędnego wyniku | Interfejs rozróżnia statusy i nie prezentuje błędnego lub nieudowodnionego planu jako gotowego. |
| [M6](PROMPTS.md#m6) | Regresja i zamknięcie prac | Wyniki są odtwarzalne, rozbieżności opisane, dokumentacja odpowiada wersji sprawdzonej w Visual Studio. |

## Decyzje między etapami

1. **Po M1.** Referencją jest poprawiony model z przypisaniami, cięciem i `Dmax`. Niewykonalność udowodniona dla pełnego modelu jest prawidłowym wynikiem. Nie utożsamiać jej z brakiem rozstrzygnięcia. Model fazowy naprawiono w M1F; automatyczna akceptacja w produkcji wymaga jeszcze integracji i walidacji M5.
2. **Po M2.** Gdy wariant geometryczny nie spełnia P0 lub brakuje dowodu P1, wrócić do pełnej referencji. Dalszy rozwój dedykowanego przeszukiwania, w tym DP lub metody podziału i ograniczeń, uzasadnić pomiarami. Zachować CP-SAT do porównań.
3. **Po M3.** Dążyć do około 2 s dla typowych przypadków. Mierzyć też maksimum. Udokumentować obsługę przekroczenia czasu, anulowania i braku dowodu. Do odbioru wymagać P0 i P1 dla wykonalnych przypadków zestawu odbiorczego.
4. **Po M4.** Bez zatwierdzonej miary lub przy braku poprawy można pominąć opcjonalny balans. Zachować ostatni zweryfikowany wynik P0+P1.
5. **Po M5.** Weryfikować zarówno standardowe przesuwy, jak i kontrakt danych oraz sposób prezentacji błędów. Testy programu i zgoda na zastosowanie wyniku na maszynie to osobne czynności.
6. **Po M6.** Zachować dotychczasowe algorytmy i raporty do osobnej decyzji o wycofaniu. Nie przedstawiać samych testów jako matematycznego dowodu poprawności.

## Rejestr spraw do rozwiązania

| ID | Sprawa | Etap |
|---|---|---|
| R01 | Maksymalny przesuw 900 mm wraz z przejściem cyklicznym: walidator gotowy w M1D, pełny model w M1E, model fazowy w M1F. Blokada w ścieżce produkcyjnej pozostaje w M5. | M1E–M1F |
| R02 | Zachowanie niepustych faz podczas odtwarzania przypisań. | M1 |
| R03 | Niezależne testy geometrii, progów i zakresów wejściowych. | M1 |
| R04 | Zgodność konfiguracji i usunięcie zależności testów od nieaktualnego zakresu gilotyny. | M1 |
| R05 | Udowodnione minimum bez konieczności globalnego balansu. | M1–M3 |
| R06 | Możliwość dokładnego algorytmu bez CP-SAT. | M2 |
| R07 | Polityka obliczeń przekraczających 2 s. | M3 |
| R08 | Wybór wskaźnika balansu, symetrii i kolejności miękkich celów. | M4 |
| R09 | Rotacja pętli, standardowe przesuwy, integracja bez zmian formatu PLC. | M5 |
| R10 | Blokada przekazywania błędnego lub nieudowodnionego harmonogramu. | M5 |
| R11 | Zakończony w M1C: testy xUnit, niezależne oczekiwania G01 i geometria w tickach. | M1A–M1C |
| R12 | Prawidłowość granicy łukowej i przejście do pełnego modelu, gdy wybrany wariant zawodzi. | M2A–M2C |
| R13 | Benchmark CP-SAT ujednolicony w M1G; powtarzalność pomiarów i porównania Release pozostają do M3A/M6. | M1G, M3A, M6 |

## Stan do wznowienia

| Ostatni krok | Potwierdzony wynik | Następny krok |
|---|---|---|
| M0, `1505788` | Dokumenty zapisane. Niezależna kontrola z [BENCHMARKS.md](BENCHMARKS.md) nie obejmuje wykonania aplikacji C#. | [M1A — środowisko testowe](PROMPTS.md#m1a) |
| M1A, [ba48308](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/ba48308efdce689cd9a2e5c5c6441e9819849e62) | Użytkownik potwierdził 2/2 Passed. Projekt xUnit i testy są w repozytorium, kod produkcyjny bez zmian. M1A zakończony. Lokalne rozwiązanie ma dodatkowe zależności; synchronizacja .slnx poza zakresem. | [M1B — konfiguracja przesuwu i dokładność wejścia](PROMPTS.md#m1b). |
| M1B, [a0e297d](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/a0e297d0549e8f52951386d0c838290e2e17b6ea) | Dodano MaxDisplacement, dwa nowe testy deserializacji zgłoszone jako Passed, F2 i wspólny zakres gilotyny w kodzie. Zachowano oryginalne Load(); walidacja konfiguracji odłożona. Nie potwierdzono pełnego uruchomienia WPF/benchmarków. Egzekwowanie limitu pozostaje otwarte (R01). | [M1C — geometria w tickach](PROMPTS.md#m1c). |
| M1C, [1256c57](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/1256c5738af4d0c9247cc0771afc498d44a71f7e) | STD/SER w tickach, G01 i 7/7 SER Passed, testy manualne i symulacja OK; 109/109 OK, 1027 taktów, zgodność z referencją M0. Limit przesuwu nadal nieegzekwowany; pełna walidacja pozostaje zadaniem M1D i dalszych etapów. | [M1D — walidacja harmonogramu](PROMPTS.md#m1d). |
| M1D, [2bd32d5](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/2bd32d565ec5a644da81df2864d131b6ca8dab38) | Walidacja Dmax, masek i pustych taktów; 22/22 Passed, ręczna symulacja WPF i benchmark OK wg użytkownika. Brak szczegółowego CSV. Solwery bez zmian. | [M1E — pełny model referencyjny](PROMPTS.md#m1e). |
| M1E, [af5713a](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/af5713a03608ac59a1f5216bd04f0e2388c7d7c5) | 12/12 Passed; pełna referencja z Dmax i granicą komponentów, STD/SER po 109/109 P1, 416/1027 taktów, 4 wolne przypadki STD, 0 SER, brak błędów walidacji. Model fazowy bez zmian. | [M1F — niepuste fazy w modelu uproszczonym](PROMPTS.md#m1f). |
| M1F, [b40249d](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/b40249d4cfe2915e352de0cc4b846ff4429189dd) | 15/15 Passed; STD/SER po 109/109 P1, K zgodne z M1E w każdym przypadku, 0 błędów walidacji, 0 fallbacków. Sumy TotalSeconds 7,728/12,748 s, maks. 0,251/0,449 s. | [M1G — porównywalny benchmark](PROMPTS.md#m1g). |
| M1G, [82efb9d](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/82efb9d5f56f630b48b1cb0a511548ad42fe2ba7) | D01–D04 i celowy wyjątek OK; 436/436 P0/P1, 218/218 zgodnych K, 0 fallbacków, Phase maks. 0,496 s, niezależna kontrola przesuwów; JSON Debug potwierdzony dla Phase SER. M1 zakończony. | [M2A — transformacja faz na łuki](PROMPTS.md#m2a). |
| M2A, [0ecf57c](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/0ecf57c54164ec3f9a478559ef408772d9d06d7c) | 7/7 Passed; trzy testy transformacji i cztery testy zgodności pełnych przypisań, zachowane alternatywy stempli. Brak benchmarku łukowego; solwery bez zmian. | [M2B — minimum pokrycia z cięciem](PROMPTS.md#m2b). |
| M2B, [685c32e](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/685c32e037c5c60bd2e23b39f27f15945732fcd7) | 26 testów M2 Passed (w tym 300 instancji enumeracyjnych), 218/218 COVER_OK i AssignmentsOK, 203/218 LB_arc=K*, max obu granic 216/218, Dmax 157/218, planowanie 0,143 s łącznie. CSV zarchiwizowane. | [M2C — weryfikacja kandydata i pełny model](PROMPTS.md#m2c). |
| M2C, [813a409](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/813a4098005e00ea8f134d05720d31f71ad4dc2b) | 37 testów M2 Passed wg użytkownika; 218/218 P0/P1 i zgodne K, 157/218 Arc, 0 fallbacków referencyjnych, max TotalSeconds 238,66 ms. Osiem plików w archiwum M2C. | [M3A — testy różnicowe i profilowanie](PROMPTS.md#m3a). |

M2 pozostaje badaniem alternatywnego algorytmu; wynik M1F nie wymusza zastąpienia CP-SAT. Decyzja o dalszym wykorzystaniu M2 po porównaniach, bez zmiany kolejności prac.


## Punkt kontrolny po audycie M2C — 2026-12-09

[Audyt M2C z 9 grudnia 2026](audits/AUDIT_M2C_20261209.md). Hybrid jest preferowanym kandydatem do wdrożenia po M3. Matematyka łukowa i dotychczasowe wyniki potwierdzone w zakresie audytu, lecz kontrakty dowodu, wejścia i kwalifikacji wymagają poprawy. W szczególności nie traktować poprawnego starego planu jako dowodu optimum zmienionego problemu. Nie zmieniamy numeracji M0–M6 ani wymagań technologicznych.

| Podetap | Cel | Praca i zależności | Warunek odbioru |
|---|---|---|---|
| [M3A.1](PROMPTS.md#m3a-1) | Kontrakt dowodu P1 i LB — zakończony analitycznie | Dmax stałe; dowód i LB tylko w tym samym przebiegu. Kontrolowane wywołania zachowują konfigurację, operacje i kandydatów. Bez zmian API/solverów i testu zmiany Dmax. | Przyjęto kontrakt użytkownika; sprawdzony przepływ kodu. Ryzyko niepoprawnego użycia API poza kontraktem pozostaje. Reference w M3A.3 bez LB_arc. |
| [M3A.2](PROMPTS.md#m3a-2) | Wspólna walidacja fizyczna — zakończony ([f118866](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/f1188663af978f2df021a3d6b76c63061a06964d)) | Dane produktu waliduje aplikacja nadrzędna; brak zmian Load(). Wspólny ValidateResult: okres/fazy, indeksy i duplikaty stempli, maski, przesuwy, cięcie. Wspólna końcowa kontrola każdego rozwiązania Hybrid. | Użytkownik potwierdził lokalną weryfikację jako OK. Błędny wynik powoduje wyjątek, nie Infeasible; wyniki bez rozwiązania bez zmian. Brak nowych plików pomiarowych i dokładnych liczników. |
| [M3A.3](PROMPTS.md#m3a-3) | Rozszerzone testy różnicowe — zakończony ([3e562b4](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/3e562b48d3c49161e6d2a13ca0c016b8fe0711c0)) | 110 porównań Hybrid–Reference bez LB_arc, 6 enumeracji STD, 10 000 prób reprezentacji łukowej pojedynczych operacji, weryfikacja Halla i timeoutu Phase. | Użytkownik potwierdził Passed; bez zgłoszonych rozbieżności i nierozstrzygnięć w wykonanym zestawie. Zakres i ograniczenia poniżej. |
| [M3A.4](PROMPTS.md#m3a-4) | Bazowy benchmark Release — zakończony | Cztery serie STD/SER Phase/Hybrid, bez balansu. | 436/436 P0/P1, wszystkie <2 s, surowe CSV+JSON [w archiwum](benchmarks/README_M3A4.md); pełny profil odłożony do M3B.2. |
| [M3B.1](PROMPTS.md#m3b-1) | Wspólny budżet czasu i anulowanie | Jeden budżet od wejścia do ostatecznej walidacji; uwzględnić przygotowanie, budowę i solve, fallback i rezerwę na P0. Rozdzielić przyczyny zakończenia i wynik planu, uzgodnić kontynuację po 2 s. Nie utożsamiać limitu solvera z gwarancją czasu UI. | Wymuszony fallback/anulowanie respektuje uzgodnioną politykę; brak dowodu P1 nie kwalifikuje receptury. Brak fałszywych P1 i Infeasible; zachowanie poprawnego planu roboczego tylko jako diagnostyki tej samej instancji. Raport wszystkich przekroczeń 2 s. |
| [M3B.2](PROMPTS.md#m3b-2) | Wybór docelowej implementacji | Hybrid preferowany; zachować Phase i pełną referencję. Ewentualne uproszczenie warunku K=LB_arc, leniwi kandydaci lub ograniczone alternatywy w 46 STD tylko po profilu i pojedynczym eksperymencie. Nie eliminować CP-SAT dla samego licznika. | Decyzja oparta na kontrolowanym Release, zerze rozbieżności P0/P1 i powtarzalnej korzyści ponad rozrzut. Nie pogarszać poprawności ani celu <2 s. Jeśli wyniki spełniają wymagania, zachować prostszą wersję. |

Uzgodniona kolejność: M3A.4 (bazowy Release, zakończony) → M4A.1 (zakończony) → M4A.2 (zakończony) → M4B.1 (zakończony) → M4B.2 (zakończony) → M4B.3–M4B.5 → M3B.1 → M3B.2 → M5A/M5B → M6. Szczegółowe profilowanie, powtórzenia i decyzje wydajnościowe po wdrożeniu balansu; nie rozwijać minimalizacji K bez zmierzonej potrzeby. Uzgodniono miękki budżet 100 ms dla pojedynczego MCF wraz z LB, budową, odtworzeniem i walidacją; po przekroczeniu zachować bazę. Natywne Solve() nie ma udostępnionego limitu czasu/anulowania w C# v9.15. Produkcyjny wspólny termin/anulowanie w M3B.1. Cel całego procesu <2 s bez zmian; P0/P1 obowiązkowe, dowód optimum balansu opcjonalny. Nie ukrywać błędów modelu ani nie utożsamiać Unknown z Infeasible.

### Zależności M4–M6 po audycie

| Etap | Doprecyzowanie odbioru |
|---|---|
| M4A | M4A.1 zatwierdzona funkcja kosztu, M4A.2 globalne dolne granice komponentów grafu; bez arbitralnego progu 8 i zużycia. |
| M4B | M4B.1 MCF, M4B.2 testy i porównanie CP-SAT, M4B.3 zmiany faz, M4B.4 warunkowy DP, M4B.5 integracja. P0/P1 obowiązkowe, stałe K; nie gorszy wynik, timeout zachowuje poprawną bazę. |
| M5A | Rotacja do pierwszego taktu po cięciu i koniec cięciem; rzeczywisty pierwszy przesuw, suma T, Dmax, bity 0 i 31, stały nóż, osobny rozruch. D03 (23,55/458,35) po rotacji 466,20/434,80 mm. K=1 i wszystkie położenia cięcia. Potwierdzić kontrakt rzeczywistego odbiorcy; bez zmiany formatu PLC bez uzgodnienia. |
| M5B | Podłączyć Hybrid do normalnego WPF dopiero po wspólnej kwalifikacji. Finalna receptura wyłącznie P0+P1 aktualnej instancji; po zmianie danych lub anulowaniu usunąć możliwość użycia starego planu. Osobne komunikaty błędu danych, modelu, timeoutu i niewykonalności. |
| M6 | Zamrożona wersja, odtwarzalna regresja i Release, macierz wymaganie–test–wynik–wersja, wszystkie nierozstrzygnięcia/przekroczenia, osobny odbiór technologiczny z rzeczywistym odbiorcą. |

M0–M2 nie są ponownie otwierane: poprawki kontraktów należą do M3. M4 realizujemy po M3A.4, przed M3B zgodnie z aktualną kolejnością. Nie wprowadzać nowego solvera ani masowych mikrooptymalizacji bez wyników pomiarów.


### Odbiór M3A.1–M3A.2 — 2026-12-09

M3A.1 zakończony analitycznie, bez zmian kodu: użytkownik potwierdził, że Dmax jest stałym ograniczeniem technologicznym maszyny, ustalanym przez konfigurację i niezmienianym w czasie pracy. WPF faktycznie wywołuje MachineConfig.Load() w kilku miejscach; w pojedynczym przebiegu Hybrid, Arc, Phase i Reference otrzymują tę samą efektywną konfigurację, operacje i kandydatów. Dowód P1 i LB_arc wolno używać tylko w tej samej instancji planowania. Nie używać wyników historycznych po zmianie detalu/ograniczeń; nie przekazywać arbitralnej LB. Nie wdrażamy identyfikatorów instancji, certyfikatów, zmian widoczności API ani testu Dmax 900→901. Ryzyko błędnego użycia publicznego API pozostaje poza kontrolowaną ścieżką. Reference w niezależnych testach bez arcMinimumCycles (allowCutOnly=false).

M3A.2 zakończony w ograniczonym zakresie, kod [f118866](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/f1188663af978f2df021a3d6b76c63061a06964d). Użytkownik potwierdził, że aplikacja nadrzędna Z25023_Mostostal waliduje długość, marginesy, podziałkę i typ narzędzia; nie powielamy tego w module cięcia ani nie przebudowujemy MachineConfig.Load(). ProductionValidator.ValidateResult przeniesiono z OptimizationBenchmark i rozszerzono o kontrolę kompletności wyniku, okresu względem detalu, faz w [0,T), indeksów stempli (0..MaxPunches-1 oraz <32) i powielonych fizycznych stempli przed utworzeniem maski. Sortuje fazy, wyznacza cykliczne przesuwy (min/max), tworzy SimulationStep i używa ValidatePeriod, ValidateDisplacements oraz ValidateKnife. Duplikaty faz ujawniają się jako zerowy przesuw. Hybrid ma jedno miejsce zwracania wyniku; każdy result.HasSolution przechodzi tę kontrolę niezależnie od ścieżki Arc/Phase/Reference. Błędy fizyczne powodują InvalidOperationException, nie Infeasible; brak rozwiązania przekazywany bez zmian. P1 nadal wymaga CycleCountOptimal z tej samej instancji; fizyczna walidacja nie jest dowodem P1. Kontrola identyfikatorów operacji CheckOperationCoverage nadal osobno w benchmarku. Bez zmian solverów, WPF produkcyjnego, PLC, testów i formatu danych. Użytkownik potwierdził lokalną weryfikację trzech kroków jako OK; brak nowych surowych CSV/JSON, dokładnych liczników testów i pomiarów, nie deklarujemy ich jako zweryfikowanych.

Nie modyfikujemy oryginalnego raportu audytu; powyższe decyzje zawężają jego rekomendacje do realnego zastosowania. Końcowy adapter receptury pozostaje M5. W M3A.4 porównywać całkowity czas (w Hybrid PlanningSeconds zawiera teraz fizyczne P0); nie interpretować zmiany PlanningSeconds bez uwzględnienia dodatkowej walidacji. Ówczesny kolejny etap M3A.3 został już zakończony.


### Odbiór M3A.3 — 2026-12-09

M3A.3 zakończony w uzgodnionym zakresie, kod testów [3e562b4](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/3e562b48d3c49161e6d2a13ca0c016b8fe0711c0). Użytkownik potwierdził lokalnie 10/10 wybranych porównań Hybrid–Reference, 2/2 testy parametryzowane obejmujące 100 losowych porównań (50 STD i 50 SER), 6/6 niezależnych enumeracji STD, 1/1 test 10 000 prób reprezentacji łukowej (622 ms) oraz Passed po rozszerzeniu testu warunku Halla o ReferenceFallbackUsed i dodaniu wymuszonego timeoutu Phase. Łącznie 20 nowych przypadków xUnit i dwie istniejące instancje testu Halla z dodatkową asercją. Kod produkcyjny bez zmian. Nie uruchamiano testów poza środowiskiem użytkownika; brak pełnego raportu całej solucji.

110 porównań pełnych dotyczy wykonalnych zleceń, z Reference bez LB_arc i bez balansu (limit Reference 60 s wyłącznie w teście); oba wyniki muszą mieć P1, równe K, fizyczne P0 i zgodną liczbę przypisań. Współdzielą generator operacji/kandydatów i walidator, więc nie są całkowicie niezależnym dowodem geometrii. Niezależna enumeracja sześciu detali STD (1–3 otworów, wszystkie przypisania fizycznych stempli) obejmuje także niewykonalność; wykorzystuje stałe parametry domyślnej maszyny, niezależne ticki i wzory faz, Dmax oraz cięcie. Próby 10 000 dotyczą pojedynczej wylosowanej operacji na detal, a nie pełnego harmonogramu ani niezależnego wyznaczenia wszystkich osi STD/SER; potwierdzają fizyczne przypisania, offsety i unikalne fazy łuku. Nie są dowodem poprawności dla całej dziedziny wejść. Celowane testy awaryjne dotyczą Phase (w tym dotychczasowe sztucznie zawężone kandydatury); nie potwierdzono osobnego nowego testu bezpośredniego konfliktu stempli w Hybrid. Nie mnożymy testów bez wykazanej potrzeby; pozostałe ryzyka rozpatrzyć przy profilowaniu i integracji, nie deklarować ich jako przebadanych.

M3A.4 zakończony w ograniczonym zakresie: [bazowy Release](benchmarks/README_M3A4.md), [commit archiwum 7eb3397](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/7eb339707c17f3253c4565131ff6a46c885e68e5). 436/436 P0/P1, 218/218 zgodnych K, brak przekroczeń 2 s; Hybrid maks. 235,328 ms STD i 3,682 ms SER, 157/218 przypadków bez CP-SAT. Pojedyncze serie, nie gwarancja wydajności. Kod produkcyjny bez zmian.


## Aktualna kolejność realizacji — M4 przed M3B

Uzgodniona kolejność: M3A.4 (bazowy Release, zakończony) → M4A.1 (zakończony) → M4A.2 (zakończony) → M4B.1 (zakończony) → M4B.2 (zakończony) → M4B.3–M4B.5 → M3B.1 → M3B.2 → M5A/M5B → M6. Szczegółowe profilowanie, powtórzenia i decyzje wydajnościowe po wdrożeniu balansu; nie rozwijać minimalizacji K bez zmierzonej potrzeby. Uzgodniono miękki budżet 100 ms dla pojedynczego MCF wraz z LB, budową, odtworzeniem i walidacją; po przekroczeniu zachować bazę. Natywne Solve() nie ma udostępnionego limitu czasu/anulowania w C# v9.15. Produkcyjny wspólny termin/anulowanie w M3B.1. Cel całego procesu <2 s bez zmian; P0/P1 obowiązkowe, dowód optimum balansu opcjonalny.

Szczegóły matematyczne i kryteria odbioru: [BALANCING.md](BALANCING.md).

| Podetap | Zakres | Status |
|---|---|---|
| [M4A.1](PROMPTS.md#m4a-1) | Minimalizacja wariancji łącznego obciążenia | Zakończony |
| [M4A.2](PROMPTS.md#m4a-2) | Globalne LB i komponenty grafu, DP | Zakończony: 5/5, 218/218 P0/P1; [wyniki](benchmarks/README_M4A2.md) |
| [M4B.1](PROMPTS.md#m4b-1) | Dokładny MinCostFlow przy ustalonych fazach | Zakończony (3/3 Passed) |
| [M4B.2](PROMPTS.md#m4b-2) | Testy i benchmark nowego celu vs CP-SAT | Zakończony w uzgodnionym zakresie (5/5, benchmark) |
| [M4B.3](PROMPTS.md#m4b-3) | Geometria i przeszukiwanie alternatywnych faz | Następny |
| [M4B.4](PROMPTS.md#m4b-4) | Warunkowe badanie DP | Opcjonalny eksperyment |
| [M4B.5](PROMPTS.md#m4b-5) | Integracja, opcjonalny globalny CP-SAT | Plan |
| M3B.1 | Wspólny budżet i anulowanie | Po M4 |
| M3B.2 | Profil kompletnego algorytmu i decyzja wydajnościowa | Po M3B.1 |

**Stan do wznowienia:** M4B.3 — [prompt](PROMPTS.md#m4b-3). M4B.2 zakończony w zakresie pięciu testów i benchmarku, kod [31969b0](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/31969b0cd71a7790982bb27e714b7ef3ee421213). 5/5 Passed według użytkownika; 872/872 P0/P1, 436/436 par o zgodnym optimum ustalonych faz; zero timeoutów w serii 100 ms. MCF średnio 0,578 ms vs CP-SAT 6,622 ms (11,47×), maks. 2,657 ms w tej serii. 104/218 globalnych dowodów, 114/218 pozostaje bez dowodu; B 355640→350944, LB 319724. MCF wybrany jako docelowy balancer ustalonych faz, CP-SAT jako referencja; integracja dopiero M4B.5. [Raport M4B.2](benchmarks/README_M4B2.md). Nie wykonano osobnej regresji wymuszonego łańcucha przeprzypisań ani kontrolowanych powtórzeń/serii wielowątkowej; test konfliktu syntetyczny, timeout sprawdzony przy zerowym budżecie. Benchmark nie gwarantuje <2 s ani osiągalności LB. Metadane wskazują 58c3a5f (lokalna implementacja przed commitem 31969b0). Budżet przeszukiwania faz uzgodnić przed eksperymentem; nie integrować produkcyjnie przed M4B.5.
