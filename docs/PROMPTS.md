# Prompty aktywnej ścieżki P

## Aktualizacja P6.1 — 2026-12-16 (nadrzędna wobec historii)

Stan 2026-12-16: P6.1 zakończony w zakresie prób potwierdzonych przez użytkownika. Aktualna konfiguracja produkcyjna: układ 1 SER–SER–STD–STD, klasyczny ProductionLogic z optimizePackages:true, bez dodatkowego balansowania. Układ 6 i Balanced AutoTarget pozostają kierunkiem badawczym, nie domyślną recepturą PLC. Szczegóły: [P6_1.md](P6_1.md).

Prompt wznowienia: przeczytaj PROJECT_CONTEXT, MACHINE, OPTIMIZATION, ROADMAP, BENCHMARKS, TOOL_LOAD, AI_WORKFLOW i P6_1. Sprawdź aktualny HEAD obu repozytoriów. Nie zmieniaj działającej receptury produkcyjnej ani ustawień PLC bez uzgodnienia. P7.1 (konfigurowalny próg badawczy) pozostaje opcją do osobnego zatwierdzenia. Pracuj interaktywnie, bez zmian C# w GitHub i bez .slnx.

---

## P7.1 — aktualny prompt startowy (2026-12-13)

Kontynuujemy PawelMali/Z25023_Mostostal_Ciecie, Seratacja-Pakiety, kod P5C w 22ceca2. Przeczytaj aktualne PROJECT_CONTEXT, MACHINE, OPTIMIZATION, ROADMAP, TOOL_LOAD, BENCHMARKS, AI_WORKFLOW, P5B i P5C_P6. P5C: 25 Passed i WPF potwierdzone, AutoTarget z progiem 1750 i K…K+3. P5D/P6: wybrany układ 6 StdSerSerStd; docelowo ProductionLogic dla STD i Balanced AutoTarget dla SER. P7.1: sprawdź MachineConfig, machine_config.json i MainWindow, zaproponuj minimalną kompatybilną zmianę przenoszącą wartość początkową progu z XAML do konfiguracji maszyny, zachowując możliwość edycji w WPF; nie utożsamiaj progu z limitem fizycznym. Nie zmieniaj domyślnego generatora/układu bez uzgodnienia, STD, PLC, Beam Search ani Experimental. Rozszerzenie K+4… pozostaje opcją do osobnego badania; nie implementuj teraz. Pracujemy interaktywnie po jednym kroku C#, użytkownik sam wprowadza kod w VS; repo tylko do odczytu poza wyraźnie zleconymi commitami Markdown. Nie zmieniaj .slnx.

---

## P5C — aktualny prompt startowy (2026-12-13)

Kontynuujemy PawelMali/Z25023_Mostostal_Ciecie, Seratacja-Pakiety, kod P5B w 5c60b28. Przeczytaj PROJECT_CONTEXT, MACHINE, OPTIMIZATION, ROADMAP, TOOL_LOAD, BENCHMARKS, AI_WORKFLOW i P5B oraz BalancedPhasePlanner, ToolLoadAnalyzer, MainWindow i testy. P5B zakończony, 21 testów Passed, 5577 poprawnych okresów Release, 13364 poprawne okresy próbkowanego skanera układu 6 P/T. Nie zmieniaj rdzenia wyszukiwania, STD, formatu PLC ani Experimental. P5C: wybór receptury z K…K+3, Peak/Guarded. Porównaj jawne progi modelowego maksymalnego momentu, liczbę taktów, H, CV i skrajne obciążenia; wybieraj najmniejsze K spełniające próg, nie utożsamiaj progu badawczego z limitem prasy. Jeżeli brak rozwiązania w progu, jawnie oznacz brak i pokaż najlepszy znaleziony wariant diagnostyczny. Nie narzucaj nowych ograniczeń mechanicznych ani domyślnego progu bez akceptacji. Pracujemy interaktywnie po jednym kroku C#, użytkownik wprowadza kod lokalnie; repo tylko do odczytu poza wyraźnie zleconymi commitami Markdown. Nie zmieniaj .slnx.

---

**Obowiązuje na gałęzi `Seratacja-Pakiety` od 2026-12-10.** Baza: `Seratacja-BalanceTool`, commit `f9b53c918803240a0fb7d5bc329a9c0e7873e84b`. Etapy M są zamrożone po M4B.2; M4B.3 i dalsze nie są zadaniami tej gałęzi.

## P0B — uporządkowanie projektu (zakończony organizacyjnie; prompt historyczny)

Kontynuujemy `PawelMali/Z25023_Mostostal_Ciecie`, branch `Seratacja-Pakiety`, baza `Seratacja-BalanceTool` (f9b53c9). Sprawdź HEAD, przeczytaj aktualne sekcje PROJECT_CONTEXT, MACHINE, ROADMAP, TOOL_LOAD, OPTIMIZATION, BENCHMARKS i AI_WORKFLOW. Historycznych poleceń M nie wykonuj.

Zaczynamy P0B: uporządkowanie projektu i wyraźne oddzielenie eksperymentalnych solverów od normalnej ścieżki pakietowej. Sprawdź aktualne drzewo, zależności klas, .csproj, WPF XAML/code-behind i testy; wskaż, co pozostaje w aktywnym kodzie, co jest współdzielone, a co przeniesiemy do Experimental. Nie zmieniaj działania algorytmu, nie usuwaj solverów, nie zmieniaj .slnx ani formatu PLC. Najpierw zaproponuj jeden konkretny krok implementacyjny i sposób porównania zachowania przed/po. Kod zmieniam sam w VS, kompaktowe formatowanie. Asystent nie zmienia C# na GitHub. Znany brak wymuszenia Dmax naprawimy osobno w P0C.

## P0C — limit przesuwu (zakończony; prompt historyczny)

Repozytorium `PawelMali/Z25023_Mostostal_Ciecie`, branch `Seratacja-Pakiety`, baza `Seratacja-BalanceTool`. Kod po P0B: 7fafd98. Sprawdź HEAD, przeczytaj aktywne części PROJECT_CONTEXT, MACHINE, ROADMAP, TOOL_LOAD, OPTIMIZATION, BENCHMARKS i AI_WORKFLOW. Core i Experimental są odseparowane organizacyjnie. Nie kontynuuj M4B.3. Najpierw odczytaj ProductionLogic, MachineConfig, ProductionValidator, WPF oraz RunBaseline i PackageBenchmarkTests. Ustal bazowe naruszenia Dmax na aktualnym kodzie; nie zakładaj ukończonej regresji P0B. Kod zmieniam sam w VS, krok po kroku, kompaktowe C#. Nie zmieniaj .slnx ani formatu PLC. Wymuś MaxDisplacement w algorytmie pakietowym, bez solverów. Uwzględnij fazy w tickach i przejście przez granicę okresu. Próbuj przesunąć lub podzielić pakiety, ale nie twórz pustych taktów/otworów. Przelicz cięcie i sprawdź finalny okres istniejącym walidatorem. Jeśli nie znaleziono planu, jawny błąd bez wydania niepoprawnej receptury. Szczegóły i kryteria odbioru: ROADMAP P0C. Kod krok po kroku, wybrane regresje i benchmark 109+109.

## P1 — analizator obciążenia (zakończony; prompt historyczny)

Repozytorium `PawelMali/Z25023_Mostostal_Ciecie`, branch `Seratacja-Pakiety`, kod po P0C d870099. Sprawdź HEAD, przeczytaj aktywne części PROJECT_CONTEXT, MACHINE, ROADMAP, TOOL_LOAD, OPTIMIZATION, BENCHMARKS, AI_WORKFLOW. P0C: 218/218 poprawnych harmonogramów, max przesuw STD 889 mm, SER 508 mm. Nie rozwijaj solverów. Odczytaj MachineConfig i SimulationStep; użytkownik sam zmienia kod w VS, kompaktowe C#. Realizuj P1.1, P1.2 i P1.3 po jednym kroku. W P1.1 zacznij od pojedynczej maski uint, bez WPF. Zbuduj niezależny ToolLoadAnalyzer na podstawie maski i rzeczywistych pozycji stempli (4 moduły po 8). Model względny fSTD=fSER=1, moment, środek siły, siły modułów i ich nierównomierność oraz agregaty okresu. Nie zmieniaj algorytmu planowania. Kryteria i wzory w TOOL_LOAD.

## P3 — konfigurowalne moduły (zakończony; prompt historyczny)

Repozytorium PawelMali/Z25023_Mostostal_Ciecie, branch Seratacja-Pakiety. Kod po P1/P2: 5367852. Sprawdź HEAD, przeczytaj PROJECT_CONTEXT, MACHINE, ROADMAP, TOOL_LOAD, OPTIMIZATION, BENCHMARKS, AI_WORKFLOW. W P2 uzyskano 109/109 STD i SER, RMS średnio 135,18/2479,90. STD pozostaje bez zmian. Najpierw model sześciu układów i wspólne mapowanie fizycznych indeksów; kandydat 6 STD–SER–SER–STD ma ciągłe SER 8..23 i nieciągłe STD 0..7 + 24..31. Sprawdź trudność implementacji w ProductionLogic i UI. Nie kompresuj fizycznych indeksów i nie zmieniaj formatu PLC. Nie udostępniaj nieobsługiwanych układów generatorowi przed P4. Eksperymenty zamrożone. Pracuj po jednym kroku, użytkownik sam zmienia C# w VS. Zachowaj domyślny układ 1 i klasyczny STD, testuj regresję.

## P4.0 — niezależna analiza algorytmu (zakończony; prompt historyczny)

Repozytorium PawelMali/Z25023_Mostostal_Ciecie, branch Seratacja-Pakiety, kod P3 18a0df5. Zadanie badawcze, tylko odczyt; nie modyfikuj repozytorium. Sprawdź HEAD, przeczytaj aktualne sekcje dokumentacji i kod Core/ProductionLogic, MachineConfig, SerrationModuleLayout, PositionMath, ProductionValidator, ToolLoadAnalyzer, SimulationStep, Experimental/OptimizationBenchmark.RunBaseline i testy. P3: 8/8 testów konfiguracji, 218/218 poprawnych okresów, identyczne 1612 masek P2/P3. Układy 2–6 zablokowane w ProductionLogic. Historyczne solvery zamrożone.

Cel: znaleźć prosty, szybki, deterministyczny generator pakietowy dla dowolnego układu 4×8, wykorzystujący matematykę regularnej geometrii, przede wszystkim dla 6 (STD–SER–SER–STD). Zachować klasyczny STD i układ 1 jako regresję. Nie powtarzać ścieżki CP-SAT. Dopuszczamy więcej taktów przy lepszym rozkładzie nacisku, lecz P4 najpierw ma zapewnić legalną i wydajną bazę do porównania P5. P7 dopiero strojenie mechaniczne. Obowiązują twarde ograniczenia MACHINE, ticki 0,01 mm, stałe bity fizyczne, okres L+BladeWidth, dokładnie jedna realizacja każdej operacji, niepuste maski, dodatnie przesuwy <= MaxDisplacement także przez granicę, dokładnie jedno cięcie w zakresie gilotyny, brak cięcia samodzielnego.

Zbadaj strukturę przeplotów A/B, legalne maski o kroku A i klasy reszt, możliwość użycia niekolejnych otworów i obu rozłącznych stref w jednym takcie, generowanie faz modulo okres (również operacje na sąsiednich detalach), scalanie bez konfliktów, wybór noża i Dmax. Porównaj minimalną adaptację ciągłych pakietów, algorytm maskowo-fazowy i ewentualny specjalizowany algorytm kombinatoryczny (np. DP lub ograniczone przeszukiwanie). Nie zakładaj, że wcześniej proponowane podejście jest najlepsze. Podaj konkretne równania, przykłady, pseudokod, złożoność, argument poprawności, przypadki porażki, plan regresji i koszt integracji. Jeżeli możliwe, niezależny prototyp poza repo i rzeczywiste wyniki z zestawu 109; bez wymyślania benchmarku. Oddziel obserwacje od hipotez. Zarekomenduj jedną ścieżkę i małe kroki implementacji w C#, które użytkownik wykona sam w VS. Brak planu heurystycznego nie jest dowodem niewykonalności. Nie uznawaj modelu względnego za kwalifikację mechaniczną.

## P4.1a — katalog faz (zakończony; prompt historyczny)

Repozytorium PawelMali/Z25023_Mostostal_Ciecie, Seratacja-Pakiety. Ostatni kod 18a0df5. Sprawdź HEAD, przeczytaj aktualne dokumenty oraz P4_0.md. Wybrano V3 po odtworzeniu prototypu. Użytkownik sam zmienia C# w VS. Zacznij od przeniesienia blokady ProductionLogic na oba wejścia starego generatora i katalogu faz w Core/PhasePackagePlanner.cs. Użyj BuildRequiredOperations, GetPunchIndices, GetPhysicalPunchPosition, PositionMath. Zachowaj wszystkie legalne alternatywy indeksu przy aliasowaniu; nie twórz jeszcze harmonogramu. Test ręczny 993/33,3/T, marginesy 30,3, układ 6: i=3/28, faza 446,55 mm, maska możliwości 0x10000008; alias i=0/30 dla jednej operacji, T=999 mm; przypadek 1193 mm i zawinięcie reszty. Nie zmieniaj WPF, PLC, solverów ani starej ścieżki STD/1. P4.1a: przenieść blokadę z konstruktora ProductionLogic na CalculateOptimalKnifePosition i GenerateProductionSteps; nowy Core/PhasePackagePlanner.cs, katalog (ID, fizyczny indeks, faza, przesunięcie okresu) z BuildRequiredOperations i MachineConfig. P4.1b: zachłanne pokrycie operacji, deterministyczne remisy. P4.1c: nóż, naprawa luk Dmax i gotowy okres; niezależna walidacja. P4.1d: odtworzyć obie reguły przypisania z prototypu, bez nowych wag. P4.1e: benchmark C# przed integracją WPF. P4.1f: integracja gotowego okresu z WPF/PLC, osobna rekonstrukcja skończonej partii i rozruchu, kontrola danych startowych. P4.2: pozostałe układy (także układ 1 w porównawczej ścieżce V3); P4.3: pełna regresja starej ścieżki STD/układu 1. Nie zastępować działającego generatora domyślnego na tym etapie.

## P4.1f — integracja WPF (zakończony)

P4.1f zakończony funkcjonalnie 2026-12-12, kod [58ec345](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/58ec34505255feb87c028beae3f10e22e3930ef6). Użytkownik potwierdził WPF i 0 błędów skanera. MainWindow: V3 dla SER w układzie 6, None/Force/Joint (Force domyślny porównawczo), STD i układ 1 pozostają na starym generatorze. GeneratePeriod jest źródłem okresu V3; wspólne RenderLoopSequence dla obu ścieżek. ExpandPeriod odtwarza maski skończonej partii z faz i fizycznych pozycji stempli (dT+h+x_i), dynamicznie dobiera ujemne indeksy odcinków rozruchowych do noża, zaczyna od zsynchronizowanego taktu z CUT i przesuwem 0; StepVisualizerControl rysuje je pomarańczowo. STD także używa ExpandPeriod do kaskady; terminal STD pozostaje na dawnych allSteps. Użytkownik zaakceptował tę wizualizację bez osobnego cięcia przygotowawczego. Kaskada to podgląd, nie kompletna receptura skończonej partii: pierwsza ramka z CUT i stemplem jest taktem symulacyjnym, nie dodatkowym poleceniem PLC; wygaszanie, kompletność wszystkich cięć i przejściowe posuwy nie są niezależnie kwalifikowane. Statystyki i tabela pętli dotyczą wyłącznie okresu ustalonego. Skaner RunLegacyFuzzTestButton_Click działa przez Task.Run, dobiera generator jak WPF, pobiera marginesy, typ, zakres noża, SER i balans z formularza, waliduje geometrię, posuwy, nóż i ostatni CUT. 2201 długości całkowitych 300–2500 mm × 9 podziałek 11,1–99,9 mm = 19809 przypadków, 0 błędów zgłoszone przez użytkownika po poleceniu uruchomienia Release/SER/6/Force; dokładne marginesy, typ, konfiguracja i czas nie zostały przesłane w raporcie. To nie jest niezależnie odtworzony benchmark ani test wszystkich trybów/układów. Asystent sprawdził kod i HEAD, nie kompilował. P4.3 regresja 109+109 starej ścieżki nadal do wykonania.

Kontrakt PLC uzgodniony 2026-12-12: przed uruchomieniem zgeneralizowanej pętli materiał jest przeprowadzony do noża, PLC samodzielnie wykonuje jednorazowe cięcie przygotowawcze. Nie jest ono częścią okresu ani osobnym krokiem wizualizacji. Pętla od kroku po cięciu do kroku z cięciem, pierwszy i każdy kolejny posuw dodatni, suma L+BladeWidth, dokładnie jedno cięcie na końcu. Pierwsze i kolejne wykonania identyczne; StartupDisplacement zachowany dla kompatybilności, równy StandardDisplacement, kolumna startowa usunięta z WPF. Zakaz samodzielnego cięcia i pustych taktów dotyczy okresu produkcyjnego, nie osobnej procedury przygotowawczej PLC. Materiał rozruchowy nie jest produktem pełnowartościowym. Sterownik i projekt nadrzędny nie były kwalifikowane.

## P4.2 — wszystkie konfiguracje modułów (zakończony; prompt historyczny)

Repozytorium: PawelMali/Z25023_Mostostal_Ciecie. Gałąź: Seratacja-Pakiety. Ostatni commit kodu 58ec345. P4.1 zakończony. Sprawdź HEAD, przeczytaj docs/PROJECT_CONTEXT.md, MACHINE.md, OPTIMIZATION.md, ROADMAP.md, TOOL_LOAD.md, BENCHMARKS.md, P4_0.md, AI_WORKFLOW.md i tę sekcję. Repozytorium źródłem prawdy; kod wprowadza użytkownik ręcznie w VS, asystent tylko odczyt kodu; dokumentacja i commit po osobnym uzgodnieniu. Kompaktowy C#, jeden krok naraz, bez .slnx.

Przeczytaj MachineConfig, SerrationModuleLayout, PhasePackagePlanner, ProductionLogic, ProductionValidator, MainWindow.xaml(.cs), MainWindow.Experimental.cs, OptimizationBenchmark i PackageBenchmarkTests. V3 już używa fizycznych indeksów i GetPhysicalPunchPosition, więc najpierw sprawdź, czy potrzebne są jakiekolwiek zmiany algorytmu, nie przebudowuj bez powodu. Ujednolić wybór generatora dla WPF/skanera, dopuścić układy 2–6 oraz porównawczy V3 dla 1, zachować dostęp do starego układu 1 i STD. Rozróżnić fizyczną konfigurację z JSON od trybu porównawczego generatora. Nie odblokowywać niezgodnych solverów Experimental. Weryfikować 109 geometrii SER × 6 układów × 3 istniejące tryby, zgodność z referencją Python P4.0 maska/faza/posuw/nóż/CUT, walidacja, metryki, status i czasy; 18 CSV + JSON lub równoważny format z identyfikacją układu i trybu. Porównanie układu 6 do P4.1e, regresja STD i SER/1 starego generatora 109+109 w P4.3. WPF sprawdzić w układach 2–6, pętla bez zerowego posuwu startowego, kaskada i pomarańczowy materiał rozruchowy. Skaner nie zastępuje benchmarku ani kwalifikacji przejściowych stanów. Nie modyfikuj funkcji kosztu w P4.2. Po P4.3 przejść do P5A–D zgodnie z nową hierarchią; nie wybierać układu na podstawie Force.

## P4–P8

Decyzja użytkownika 2026-12-12: moment mimośrodowy nadrzędnym kryterium mechanicznym, równomierność siły uzupełniająca, K ograniczeniem ekonomicznym. Maksymalny |M| i RMS M badać oddzielnie; nie uzgadniano jeszcze ostatecznej hierarchii tych dwóch miar ani limitów mechanicznych. Nie mylić M z mimośrodem C=M/F. None/Force/Joint są referencjami, nie docelowym optimum. P4.2 udostępnić i zweryfikować V3 dla sześciu układów, w tym 1 w odrębnej ścieżce porównawczej; P4.3 regresja. P5A minimalizacja momentu przy stałych fazach/K (np. leksykograficzne deltaH, deltaB; badać także szczyty), P5B zmiana zestawu faz przy stałym K, P5C nowe fazy i grupowe przenoszenie operacji z budżetem dodatkowych taktów, P5D porównanie sześciu konfiguracji i fronty Pareto K/MaxAbsMoment/RmsMoment/CV, P6 wybór układu, P7 dalsze strojenie, P8 kwalifikacja. Zachować wspólną bazę K0 starego układu 1, jawnie raportować także K startowe V3 na układ. Budżety K0, K0+1,+2,+3 oraz +floor(10/20/30% K0) to próby, nie limity produkcyjne. Przy dodawaniu faz nie oceniać samego spadku RMS wskutek zwiększenia mianownika K: raportować też H=sum(M²), maksimum, czas i CV. Bez nowych solverów, nie zmieniać STD. Optymalizacja mechaniczna przed wyborem fizycznego układu, zastępuje wcześniejszą kolejność P5–P7. Przed każdym etapem sprawdź HEAD i kryteria ROADMAP; bez nowych solverów, bez zmian .slnx. Doprecyzuj kolejne kroki z wyników, nie projektuj z wyprzedzeniem.

---

## Odbiór P4.2–P4.3 — 2026-12-12

P4.2–P4.3 zakończone 2026-12-12, kod [90eaf55](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/90eaf55ec3efe913f27d32517930a2d19902b9d5). Bez zmian rdzenia PhasePackagePlanner, ProductionLogic, ProductionValidator i OptimizationBenchmark. WPF: Generator SER Auto (STD i SER/1 legacy, SER/2–6 V3) lub V3 (SER/1–6, STD nadal legacy). ShouldUsePhasePackagePlanner wspólna dla wizualizacji i skanera; ToolLayout z JSON, Force nadal domyślny porównawczo, blokady Experimental bez zmian. Użytkownik potwierdził WPF i skaner po próbach P4.2, bez osobnych logów per układ/tryb. Release: 1962/1962 OK, 20721/20721 masek i uporządkowanych faz, przesuwów, CUT i pozycji noża identycznych z ponownie uruchomionym p4_prototype.py (None sweeps=0, Force 2, Joint 2). Wszystkie okresy przeszły verify(); zgodność RMS/CV/max moment/mean i max mimośrodu z tolerancją numeryczną do 9,1e-13. Regresja P4.3: 218/218 OK, 1612/1612 masek zgodnych z P3; 46/47 kolumn identycznych w każdym wierszu, różni się tylko PlanningMs. Surowe raporty poza repozytorium. Nie kwalifikowano PLC, fizycznej prasy ani stanów przejściowych. Następny etap P5A: minimalizacja momentu przy stałych fazach/K; None, Force, Joint zachować jako referencje. Nie wybierać fizycznego układu przed P5D/P6.

## P5A — minimalizacja momentu przy stałych fazach (aktualny etap)

Repozytorium PawelMali/Z25023_Mostostal_Ciecie, branch Seratacja-Pakiety, kod bazowy 90eaf55. Sprawdź HEAD, aktualne PROJECT_CONTEXT, MACHINE, OPTIMIZATION, ROADMAP, TOOL_LOAD, BENCHMARKS, P4_0, AI_WORKFLOW. Przeczytaj Core/PhasePackagePlanner.cs (BalancePackages, GeneratePeriod), ToolLoadAnalyzer, PhasePackagePlannerTests, PackageBenchmarkTests i selektor WPF. P4 zamknięty. Użytkownik sam zmienia kod, jeden krok naraz, bez nowych solverów, bez .slnx. Nie zmieniaj STD, legacy ani struktury faz/posuwów/noża/CUT. Zachowaj None/Force/Joint i ich deterministyczne wyniki. Najpierw zbadaj prosty wariant moment-first: H=sum(M²) jako cel pierwotny, B=sum(F²) jako uzupełniający (deltaH, deltaB leksykograficznie), bez arbitralnych wag. Rozpatrz osobno maksymalny |M| i RMS, nie narzucaj hierarchii tych miar bez uzgodnienia. Zachowaj niepustość faz, pojedyncze wykonanie operacji, legalne bity i ticki long. Najpierw prototyp/mała zmiana i benchmark 109×6; raportuj K, H, RMS, max |M|, CV i czasy oraz liczbę poprawionych/pogorszonych przypadków. Nie deklaruj optimum globalnego. Późniejsze ulepszenia (np. wielokrotne przebiegi, ruchy grupowe) tylko na podstawie wyników. Nie wybieraj konfiguracji fizycznej przed P5D/P6.

# Archiwum ścieżki M — stan bazowy f9b53c9

Poniższy zapis jest zachowany dla odtwarzalności. Dawne cele, następne etapy, polecenia i statusy odnoszą się wyłącznie do zamrożonej ścieżki M; nie obowiązują w ścieżce P. Historyczne oznaczenia P0/P1 w raportach M oznaczają odpowiednio dopuszczalność i dowód minimum, nie etapy P0/P1 nowej ścieżki.

# Prompty do pracy w Visual Studio

**Aktualny punkt wznowienia:** M4B.3. M4B.2 zakończony w zakresie pięciu testów i benchmarku, kod [31969b0](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/31969b0cd71a7790982bb27e714b7ef3ee421213). 5/5 Passed według użytkownika; 872/872 P0/P1, 436/436 par o zgodnym optimum ustalonych faz; zero timeoutów w serii 100 ms. MCF średnio 0,578 ms vs CP-SAT 6,622 ms (11,47×), maks. 2,657 ms w tej serii. 104/218 globalnych dowodów, 114/218 pozostaje bez dowodu; B 355640→350944, LB 319724. MCF wybrany jako docelowy balancer ustalonych faz, CP-SAT jako referencja; integracja dopiero M4B.5. [Raport M4B.2](benchmarks/README_M4B2.md). Nie wykonano osobnej regresji wymuszonego łańcucha przeprzypisań ani kontrolowanych powtórzeń/serii wielowątkowej; test konfliktu syntetyczny, timeout sprawdzony przy zerowym budżecie. Benchmark nie gwarantuje <2 s ani osiągalności LB. Metadane wskazują 58c3a5f (lokalna implementacja przed commitem 31969b0).

[M1A](#m1a) · [M1B](#m1b) · [M1C](#m1c) · [M1D](#m1d) · [M1E](#m1e) · [M1F](#m1f) · [M1G](#m1g) · [M2A](#m2a) · [M2B](#m2b) · [M2C](#m2c) · [M3A](#m3a) · [M3B](#m3b) · [M4A](#m4a) · [M4B](#m4b) · [M5A](#m5a) · [M5B](#m5b) · [M6](#m6)

Skróty P0 i P1 oznaczają odpowiednio zgodność z pełnymi wymaganiami i dowód najmniejszej liczby taktów. [Plan](ROADMAP.md) podaje warunki zakończenia podetapów. Zbiorcze wyniki w Pythonie są danymi porównawczymi dla C#.

<a id="m1a"></a>

## M1A — Testy przed zmianą kodu

Sprawdzone środowisko xUnit i wynik pierwszego testu bez zmian logiki. Stan: zakończony, 2/2 Passed, kod testów w repozytorium.

```text
Pracujemy na GitHub w PawelMali/Z25023_Mostostal_Ciecie, gałąź Seratacja-Optimizer-v3. Etap M1A.
GitHub tylko do odczytu. Sprawdź bieżący commit i przeczytaj w docs/ pliki PROJECT_CONTEXT.md, MACHINE.md, OPTIMIZATION.md, ROADMAP.md, BENCHMARKS.md i AI_WORKFLOW.md oraz kod związany z tym etapem. Uwzględnij wykonane już zmiany.

Sprawdź strukturę rozwiązania, istniejące testy, pliki projektu, MachineConfig i PositionMath. Ustal, czy możemy testować logikę w obecnym rozwiązaniu .NET 10/WPF bez jej przenoszenia. Jeśli testy już istnieją, wykorzystaj je. W przeciwnym razie pokaż mi w Visual Studio utworzenie projektu xUnit z właściwą platformą docelową i odwołaniem do projektu. Pierwszą próbą będzie niezależny test przeliczenia 5,55 mm na 555 ticków i dodatniego modulo liczby ujemnej. Zacznij tylko od sprawdzenia struktury i pierwszej czynności, po której mogę zweryfikować konfigurację. Nie zmieniaj jeszcze MachineConfig ani solverów.

Ja wprowadzam zmiany w Visual Studio. Prowadź mnie po polsku, jeden krok naraz. Przy zmianie kodu podaj ścieżkę i pełną metodę albo małą klasę, kompaktowy C# i sposób weryfikacji. Poczekaj na mój wynik. Po odbiorze M1A przygotuj podsumowanie, poprawki do dokumentacji i opis commita oraz wskaż kolejny blok M1B.
```

<a id="m1b"></a>

## M1B — Konfiguracja przesuwu i dokładność wejścia

Stan: zakończony w uzgodnionym zakresie ([a0e297d](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/a0e297d0549e8f52951386d0c838290e2e17b6ea)). Dodano MaxDisplacement, potwierdzono dwa testy deserializacji, wprowadzono F2 i zakres gilotyny z UI w obu benchmarkach. Oryginalne Load() pozostaje; walidację konfiguracji i rozróżnianie błędów świadomie odłożono. Pełne uruchomienie WPF niepotwierdzone. Poniższy prompt jest historycznym planem, nie poleceniem ponownej realizacji.

```text
Pracujemy na GitHub w PawelMali/Z25023_Mostostal_Ciecie, gałąź Seratacja-Optimizer-v3. Etap M1B.
GitHub tylko do odczytu. Sprawdź bieżący commit i przeczytaj w docs/ pliki PROJECT_CONTEXT.md, MACHINE.md, OPTIMIZATION.md, ROADMAP.md, BENCHMARKS.md i AI_WORKFLOW.md oraz kod związany z tym etapem. Uwzględnij wykonane już zmiany.

Przeczytaj MachineConfig.Load, konstruktor MainWindow i ścieżki konfiguracji symulacji oraz obu benchmarków. Zaproponuj MaxDisplacement z domyślną wartością 900 mm. Sprawdź najpierw zachowanie poprawnego JSON bez tego pola oraz pliku z własnym limitem. Rozdziel potem niepoprawne wartości, brak pliku i błąd deserializacji. Nie pozwól, by ogólny catch ukrył błąd jawnie podanego limitu. Sprawdź utratę setnych przez F1 i dawny zakres 1850,7–2650,7. Zacznij od jednego testu zgodności konfiguracji.

Ja wprowadzam zmiany w Visual Studio. Prowadź mnie po polsku, jeden krok naraz. Przy zmianie kodu podaj ścieżkę i pełną metodę albo małą klasę, kompaktowy C# i sposób weryfikacji. Poczekaj na mój wynik. Po odbiorze M1B przygotuj podsumowanie, poprawki do dokumentacji i opis commita oraz wskaż kolejny blok M1C.
```

<a id="m1c"></a>

## M1C — Geometria w tickach

G01 oraz niezależne testy obu typów, progów, krawędzi i znaku offsetu przechodzą.

```text
Pracujemy na GitHub w PawelMali/Z25023_Mostostal_Ciecie, gałąź Seratacja-Optimizer-v3. Etap M1C.
GitHub tylko do odczytu podczas implementacji; commit dokumentacji wyłącznie na moje wyraźne polecenie. Sprawdź bieżący commit i przeczytaj w docs/ pliki PROJECT_CONTEXT.md, MACHINE.md, OPTIMIZATION.md, ROADMAP.md, BENCHMARKS.md i AI_WORKFLOW.md oraz kod związany z tym etapem. Uwzględnij wykonane już zmiany M1B. Nie zmieniaj MachineConfig.Load(), nie wracaj do walidacji konfiguracji i nie analizuj .slnx. Zachowuj styl i architekturę projektu, minimalizuj refaktoryzację. Grupuj powiązane zmiany, ogranicz xUnit do istotnych przypadków granicznych; korzystaj z istniejących benchmarków i weryfikacji ręcznej zgodnie z AI_WORKFLOW.md.

Przeczytaj ProductionLogic.CalculateHolePositions, CalculateSerrationPositions, BuildRequiredOperations, MachineConfig i PositionMath. Zacznij od testu G01 z BENCHMARKS.md z czterema współrzędnymi wpisanymi wprost. Następnie przelicz długości i marginesy przed dzieleniem, w tickach. Zachowaj umowę WPF. Przetestuj ±0,01 mm, marginesy asymetryczne, P/T, granicę 3,50 mm, offsety +5,55 i +5,50 oraz brak operacji. Pozycja SER wynika z fizycznego offsetu. Sprawdź reprezentowalność połówek i położeń stempli bez arbitralnego zaokrąglania. Nie przebudowuj przy tym starego algorytmu pakietowego.

Ja wprowadzam zmiany w Visual Studio. Prowadź mnie po polsku, jeden krok naraz. Przy zmianie kodu podaj ścieżkę i pełną metodę albo małą klasę, kompaktowy C# i sposób weryfikacji. Poczekaj na mój wynik. Po odbiorze M1C przygotuj podsumowanie, poprawki do dokumentacji i opis commita oraz wskaż kolejny blok M1D.
```

<a id="m1d"></a>

## M1D — Walidacja harmonogramu

Walidator wykrywa zły przesuw cykliczny, pustą maskę, niedozwolone bity i błędne cięcie. Geometria STD/SER została już przeniesiona na ticki w M1C.

```text
Pracujemy na GitHub w PawelMali/Z25023_Mostostal_Ciecie, gałąź Seratacja-Optimizer-v3. Etap M1D.
GitHub tylko do odczytu podczas implementacji; commit Markdown wyłącznie na moje wyraźne polecenie. Sprawdź bieżący commit i przeczytaj w docs/ pliki PROJECT_CONTEXT.md, MACHINE.md, OPTIMIZATION.md, ROADMAP.md, BENCHMARKS.md, AI_WORKFLOW.md oraz sekcję M1D w PROMPTS.md. M0–M1C zakończone; kod M1C: 1256c57. Nie zmieniaj MachineConfig.Load(), nie wracaj do walidacji konfiguracji ani synchronizacji .slnx. Zachowuj architekturę i styl projektu; ogranicz zmiany i testy do niezbędnych, grupuj powiązane kroki.

Przeczytaj ProductionValidator, SimulationStep, MachineConfig, PositionMath, ProductionLogic.BuildRequiredOperations i OptimizationBenchmark.ValidateResult oraz miejsca wywołania walidatora w WPF. Limit MaxDisplacement jest dostępny, ale nie jest jeszcze egzekwowany. W M1D zmieniamy walidator, nie model solverów; poprawki solverów należą do M1E/M1F. Zaproponuj niezależne dane oczekiwane dla produktu i testy celowo uszkodzonych harmonogramów. Zacznij od przypadku, w którym tylko przesuw przez granicę okresu przekracza Dmax. Następnie sprawdź dodatniość, sumę T, zgodność delt i przesuwów, osobno jeden takt, maskę zero, bit 31, wszystkie 32 bity, nieprawidłowe bity dla krótszej strefy, brak lub nadmiar operacji i dokładnie jedno cięcie w niepustej fazie. Nie polegaj wyłącznie na BuildRequiredOperations jako wzorcu geometrii.

Najpierw przedstaw analizę kodu, rzeczywiste braki i prosty plan M1D, a następnie rozpocznij pierwszy logiczny krok. Ja wprowadzam zmiany w Visual Studio. Prowadź mnie po polsku, jeden krok naraz. Przy zmianie kodu podaj ścieżkę i pełną metodę albo małą klasę, kompaktowy C# i sposób weryfikacji. Poczekaj na mój wynik. Po odbiorze M1D przygotuj podsumowanie, poprawki do dokumentacji i opis commita oraz wskaż kolejny blok M1E.
```

<a id="m1e"></a>

## M1E — Pełny model referencyjny

Stan: zakończony, kod [af5713a](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/af5713a03608ac59a1f5216bd04f0e2388c7d7c5); 12/12 Passed i 218/218 P1. Poniższy prompt jest historyczny.

```text
Pracujemy na GitHub w PawelMali/Z25023_Mostostal_Ciecie, gałąź Seratacja-Optimizer-v3. Etap M1E.
GitHub tylko do odczytu podczas implementacji; commit Markdown wyłącznie na moje wyraźne polecenie. Sprawdź bieżący commit i przeczytaj w docs/ pliki PROJECT_CONTEXT.md, MACHINE.md, OPTIMIZATION.md, ROADMAP.md, BENCHMARKS.md, AI_WORKFLOW.md i sekcję M1E w PROMPTS.md. M0–M1D zakończone; kod M1D: 2bd32d5, HEAD po scaleniu: a84ac7a. Walidator egzekwuje Dmax również cyklicznie, odrzuca puste takty i niedozwolone bity. 22/22 testów Passed, ręczna symulacja WPF i benchmark OK wg użytkownika. Solwery pozostają bez zmian. Nie wracaj do MachineConfig.Load(), geometrii M1C, przebudowy walidatora ani synchronizacji .slnx bez konkretnego wykazanego błędu. Zachowuj architekturę, kompaktowy C#, polskie komentarze, minimalne zmiany i grupuj istotne testy.

Przeczytaj CpSatReferenceOptimizer.Optimize, RefineBalance i budowę decyzji. Opracuj jeden wspólny sposób wymuszenia cyklicznego Dmax w obu ścieżkach bez zmiany funkcji balansu. Dla T > Dmax każda aktywna faza wymaga innej aktywnej fazy w (f, f + Dmax] na osi fizycznej modulo T. Omów dowód, T ≤ Dmax, brak następników i dolną granicę ceil(T/Dmax). Zachowaj zakaz pustych taktów oraz allowCutOnly=false w produkcji. Rozdziel rozwiązanie pierwszego celu od opcjonalnego balansu. Zacznij od danych i oczekiwanego wyniku D01–D04, potem pokaż jedną metodę i test.

Ja wprowadzam zmiany w Visual Studio. Prowadź mnie po polsku, jeden krok naraz. Przy zmianie kodu podaj ścieżkę i pełną metodę albo małą klasę, kompaktowy C# i sposób weryfikacji. Poczekaj na mój wynik. Po odbiorze M1E przygotuj podsumowanie, poprawki do dokumentacji i opis commita oraz wskaż kolejny blok M1F.
```

<a id="m1f"></a>

## M1F — Niepuste fazy w modelu uproszczonym

Żadna faza nie znika przy rekonstrukcji. Niepowodzenie jednego wariantu nie jest raportowane jako niewykonalność całego problemu.

```text
Pracujemy na GitHub w PawelMali/Z25023_Mostostal_Ciecie, gałąź Seratacja-Optimizer-v3. Etap M1F. M1E zakończony w af5713a: cykliczny Dmax, granica komponentów, opcjonalny balans, 12/12 Passed, 109/109 STD i 109/109 SER z dowodem P1. Zachowaj pełny model jako referencję. Nie przebudowuj MachineConfig, geometrii, walidatora ani .slnx. Kod kompaktowy, komentarze po polsku.
GitHub tylko do odczytu. Sprawdź bieżący commit i przeczytaj w docs/ pliki PROJECT_CONTEXT.md, MACHINE.md, OPTIMIZATION.md, ROADMAP.md, BENCHMARKS.md i AI_WORKFLOW.md oraz kod związany z tym etapem. Uwzględnij wykonane już zmiany.

Prześledź CpSatPhaseOptimizer od AddBoolOr do assignedOperations i pomijania pustych faz. Wyjaśnij na dwóch małych grafach z BENCHMARKS.md, dlaczego samo pokrycie nie wystarcza. Zacznij od testu, w którym zachłanny przydział opróżnia potrzebną fazę mimo istnienia skojarzenia. Wykorzystaj wspólne ograniczenie Dmax i granicę komponentów z M1E. Dodaj skojarzenie faz z odrębnymi operacjami albo skieruj przypadek do pełnego modelu. Po skojarzeniu przypisz pozostałe operacje dokładnie raz i sprawdź konflikty. Jeżeli nie ma poprawnego przydziału dla wybranych faz, zachowaj drogę do innych rozwiązań. Sprawdź dowód liczby taktów dopiero po rekonstrukcji i P0.

Ja wprowadzam zmiany w Visual Studio. Prowadź mnie po polsku, jeden krok naraz. Przy zmianie kodu podaj ścieżkę i pełną metodę albo małą klasę, kompaktowy C# i sposób weryfikacji. Poczekaj na mój wynik. Po odbiorze M1F przygotuj podsumowanie, poprawki do dokumentacji i opis commita oraz wskaż kolejny blok M1G.
```

<a id="m1g"></a>

## M1G — Porównywalny benchmark C#

Raport rozdziela P0, P1 i balans. Powstał punkt odniesienia z konfiguracją i identyfikatorem wersji.

```text
Pracujemy na GitHub w PawelMali/Z25023_Mostostal_Ciecie, gałąź Seratacja-Optimizer-v3. Etap M1G. M1F zakończony w b40249d: 15/15 Passed, 218/218 P1, K zgodne z M1E, 0 fallbacków i błędów, maks. 0,449 s. Zachowaj solwery bez zmian. Nie przebudowuj MachineConfig, geometrii, walidatora ani .slnx. Kod kompaktowy, komentarze po polsku.
GitHub tylko do odczytu. Sprawdź bieżący commit i przeczytaj w docs/ pliki PROJECT_CONTEXT.md, MACHINE.md, OPTIMIZATION.md, ROADMAP.md, BENCHMARKS.md i AI_WORKFLOW.md oraz kod związany z tym etapem. Uwzględnij wykonane już zmiany.

Przeczytaj OptimizationBenchmark.Run, RunBaseline, ValidateResult, OptimizationResult i RunFuzzTestButton_Click. Zacznij od klasyfikacji wyniku. Nie uzależniaj dowodu P1 od BalanceOptimal ani unlimited. Osobno pokaż niewykonalność, brak dowodu, błąd modelu i błąd walidacji. Zapewnij równą liczbę kolumn CSV przy sukcesie i wyjątku. Następnie dodaj czasy wraz z walidacją i zachowaj konfigurację JSON. Uruchomimy w Visual Studio najpierw D01–D04, potem 109 SER i osobną serię STD. Zestaw z Pythona jest punktem porównania. Nie wpisuj wyników przed otrzymaniem raportu.

Ja wprowadzam zmiany w Visual Studio. Prowadź mnie po polsku, jeden krok naraz. Przy zmianie kodu podaj ścieżkę i pełną metodę albo małą klasę, kompaktowy C# i sposób weryfikacji. Poczekaj na mój wynik. Po odbiorze M1G przygotuj podsumowanie, poprawki do dokumentacji i opis commita oraz wskaż kolejny blok M2A.
```

<a id="m2a"></a>

## M2A — Transformacja faz na łuki

Stan: zakończony, kod [0ecf57c](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/0ecf57c54164ec3f9a478559ef408772d9d06d7c); 7/7 Passed. Poniższy prompt jest historyczny.

Dla każdej operacji zbiór faz po transformacji jest zgodny z generatorem. Zachowano wszystkie alternatywne przypisania.

```text
Pracujemy na GitHub w PawelMali/Z25023_Mostostal_Ciecie, gałąź Seratacja-Optimizer-v3. Etap M2A. M1 zakończony w 82efb9d: 436/436 P0/P1, 218/218 zgodnych K, 0 fallbacków, Phase maks. 0,496 s. M2 jest eksperymentem, nie wymusza zastąpienia CP-SAT. Bez zmian solverów, WPF, MachineConfig.Load i .slnx. Kod kompaktowy, komentarze po polsku.
GitHub tylko do odczytu. Sprawdź bieżący commit i przeczytaj w docs/ pliki PROJECT_CONTEXT.md, MACHINE.md, OPTIMIZATION.md, ROADMAP.md, BENCHMARKS.md i AI_WORKFLOW.md oraz kod związany z tym etapem. Uwzględnij wykonane już zmiany.

Sprawdź sekcję 9 OPTIMIZATION.md oraz CycleCandidateGenerator. Wyjaśnij NWD, klasy reszt i odwrotność modularną na L = 993 oraz 994 mm. Oddziel porządek narzędzi od fizycznej kolejności przesuwów. Przetestuj transformację w obie strony, przejście przez zero, N=1, długość strefy co najmniej N, 32 STD i 16+16. Zacznij od jednego przykładu ręcznego. Potem zaproponuj małą klasę matematyczną i test równości faz. Nie zmieniaj ścieżki WPF.

Ja wprowadzam zmiany w Visual Studio. Prowadź mnie po polsku, jeden krok naraz. Przy zmianie kodu podaj ścieżkę i pełną metodę albo małą klasę, kompaktowy C# i sposób weryfikacji. Poczekaj na mój wynik. Po odbiorze M2A przygotuj podsumowanie, poprawki do dokumentacji i opis commita oraz wskaż kolejny blok M2B.
```

<a id="m2b"></a>

## M2B — Minimum pokrycia z cięciem

Stan: zakończony, kod [685c32e](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/685c32e037c5c60bd2e23b39f27f15945732fcd7); wyniki i CSV w BENCHMARKS.md i docs/benchmarks. Poniższy prompt jest historyczny.

Dla małych problemów LB_arc zgadza się z pełną enumeracją pokryć. Wynik zawiera również wybrane fazy.

```text
Pracujemy na GitHub w PawelMali/Z25023_Mostostal_Ciecie, gałąź Seratacja-Optimizer-v3. Etap M2B. M2A zakończony w 0ecf57c (7/7 Passed): ModularPhaseTransform, OperationArc, OperationArcGenerator w Optimization/Intervals. M1G pozostaje punktem odniesienia (436/436 P0/P1). Nie zmieniaj istniejących solverów, WPF, MachineConfig.Load ani .slnx. Kod kompaktowy, komentarze po polsku.
GitHub tylko do odczytu. Sprawdź bieżący commit i przeczytaj w docs/ pliki PROJECT_CONTEXT.md, MACHINE.md, OPTIMIZATION.md, ROADMAP.md, BENCHMARKS.md i AI_WORKFLOW.md oraz kod związany z tym etapem. Uwzględnij wykonane już zmiany.

Zaimplementujmy eksperymentalny CircularArcOptimizer po sprawdzeniu kodu M2A. M2B.1: liniowy algorytm najwcześniejszego prawego końca i dowód wymiany. M2B.2: dokładne pokrycie łuków na okręgu. M2B.3: grupowanie po klasach reszt. M2B.4: warunek cięcia. M2B.5: porównanie z enumeracją i CP-SAT. Zacznij wyłącznie od M2B.1. Następnie rozważ rozcięcie okręgu w punktach jednego łuku. Dla każdej grupy policz b_r i c_r, a potem sumę b_r plus najmniejszy koszt wyróżnienia fazy cięcia. Sprawdź właściwy znak połowy rzazu oraz końce zakresu noża. Zweryfikuj przez enumerację małych instancji. Wynik tej części opisuje relaksację pełnego modelu. Nie deklaruj jeszcze CycleCountOptimal dla produkcji.

Ja wprowadzam zmiany w Visual Studio. Prowadź mnie po polsku, jeden krok naraz. Przy zmianie kodu podaj ścieżkę i pełną metodę albo małą klasę, kompaktowy C# i sposób weryfikacji. Poczekaj na mój wynik. Po odbiorze M2B przygotuj podsumowanie, poprawki do dokumentacji i opis commita oraz wskaż kolejny blok M2C.
```

<a id="m2c"></a>

## M2C — Weryfikacja kandydata i pełny model

Zakończony, kod [813a409](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/813a4098005e00ea8f134d05720d31f71ad4dc2b); raporty w docs/benchmarks/README_M2C.md. Prompt poniżej historyczny.

Dowód z granicy wymaga planu P0 z K równym granicy. D03 i D04 kierują do prawidłowych rozstrzygnięć.

```text
Pracujemy na GitHub w PawelMali/Z25023_Mostostal_Ciecie, gałąź Seratacja-Optimizer-v3. Etap M2C. M2B zakończony w 685c32e. 218/218 COVER_OK, 203/218 LB_arc=K*, 157/218 Dmax, max granic 216/218. Porównawcze CSV w docs/benchmarks/README_M2B.md. Zachowaj istniejące solwery i ich dowód/fallback; najpierw wydziel lub wykorzystaj wspólne przypisywanie bez powielania logiki, nie zmieniaj WPF produkcyjnego, PLC, MachineConfig.Load ani .slnx. Kod kompaktowy, komentarze po polsku.
GitHub tylko do odczytu. Sprawdź bieżący commit i przeczytaj w docs/ pliki PROJECT_CONTEXT.md, MACHINE.md, OPTIMIZATION.md, ROADMAP.md, BENCHMARKS.md i AI_WORKFLOW.md oraz kod związany z tym etapem. Uwzględnij wykonane już zmiany.

Połącz wynik M2B ze skojarzeniem i walidatorem. Zacznij od D03, gdzie minimum pokrycia 1 nie wystarcza i pełne minimum to 2. Odtwórz maski, sortuj fizyczne fazy, sprawdź wszystkie odstępy, cięcie i przydziały. Użyj maksimum poprawnych dolnych granic. Gdy poprawny plan osiąga tę liczbę, mamy dowód P1. W przeciwnym razie przejdź do pełnego modelu z M1E. Osobno obsłuż brak zastosowania algorytmu, niepoprawny wariant, nierozstrzygnięcie i dowód niewykonalności. Porównaj z pełnym CP-SAT i małą enumeracją.

Ja wprowadzam zmiany w Visual Studio. Prowadź mnie po polsku, jeden krok naraz. Przy zmianie kodu podaj ścieżkę i pełną metodę albo małą klasę, kompaktowy C# i sposób weryfikacji. Poczekaj na mój wynik. Po odbiorze M2C przygotuj podsumowanie, poprawki do dokumentacji i opis commita oraz wskaż kolejny blok M3A.
```

<a id="m3a"></a>

## M3A — Kontrakt dowodu, kwalifikacja, testy i profilowanie

M3A.1–M3A.4 zakończone w uzgodnionym zakresie. Kontynuacja od [M4B.3](#m4b-3), potem M4 przed M3B. Oryginalny [audyt M2C](audits/AUDIT_M2C_20261209.md) pozostaje historyczny; obowiązują nowsze decyzje z ROADMAP.md i PROJECT_CONTEXT.md.

<a id="m3a-1"></a>

### M3A.1 — Kontrakt dowodu P1 i LB (zakończony)

M3A.1 zakończony analitycznie, bez zmian kodu: użytkownik potwierdził, że Dmax jest stałym ograniczeniem technologicznym maszyny, ustalanym przez konfigurację i niezmienianym w czasie pracy. WPF faktycznie wywołuje MachineConfig.Load() w kilku miejscach; w pojedynczym przebiegu Hybrid, Arc, Phase i Reference otrzymują tę samą efektywną konfigurację, operacje i kandydatów. Dowód P1 i LB_arc wolno używać tylko w tej samej instancji planowania. Nie używać wyników historycznych po zmianie detalu/ograniczeń; nie przekazywać arbitralnej LB. Nie wdrażamy identyfikatorów instancji, certyfikatów, zmian widoczności API ani testu Dmax 900→901. Ryzyko błędnego użycia publicznego API pozostaje poza kontrolowaną ścieżką. Reference w niezależnych testach bez arcMinimumCycles (allowCutOnly=false).

<a id="m3a-2"></a>

### M3A.2 — Wspólna walidacja (zakończony)

M3A.2 zakończony w ograniczonym zakresie, kod [f118866](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/f1188663af978f2df021a3d6b76c63061a06964d). Użytkownik potwierdził, że aplikacja nadrzędna Z25023_Mostostal waliduje długość, marginesy, podziałkę i typ narzędzia; nie powielamy tego w module cięcia ani nie przebudowujemy MachineConfig.Load(). ProductionValidator.ValidateResult przeniesiono z OptimizationBenchmark i rozszerzono o kontrolę kompletności wyniku, okresu względem detalu, faz w [0,T), indeksów stempli (0..MaxPunches-1 oraz <32) i powielonych fizycznych stempli przed utworzeniem maski. Sortuje fazy, wyznacza cykliczne przesuwy (min/max), tworzy SimulationStep i używa ValidatePeriod, ValidateDisplacements oraz ValidateKnife. Duplikaty faz ujawniają się jako zerowy przesuw. Hybrid ma jedno miejsce zwracania wyniku; każdy result.HasSolution przechodzi tę kontrolę niezależnie od ścieżki Arc/Phase/Reference. Błędy fizyczne powodują InvalidOperationException, nie Infeasible; brak rozwiązania przekazywany bez zmian. P1 nadal wymaga CycleCountOptimal z tej samej instancji; fizyczna walidacja nie jest dowodem P1. Kontrola identyfikatorów operacji CheckOperationCoverage nadal osobno w benchmarku. Bez zmian solverów, WPF produkcyjnego, PLC, testów i formatu danych. Użytkownik potwierdził lokalną weryfikację trzech kroków jako OK; brak nowych surowych CSV/JSON, dokładnych liczników testów i pomiarów, nie deklarujemy ich jako zweryfikowanych.

<a id="m3a-3"></a>

### M3A.3 — Rozszerzone testy różnicowe (zakończony)

M3A.3 zakończony w uzgodnionym zakresie, kod testów [3e562b4](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/3e562b48d3c49161e6d2a13ca0c016b8fe0711c0). Użytkownik potwierdził lokalnie 10/10 wybranych porównań Hybrid–Reference, 2/2 testy parametryzowane obejmujące 100 losowych porównań (50 STD i 50 SER), 6/6 niezależnych enumeracji STD, 1/1 test 10 000 prób reprezentacji łukowej (622 ms) oraz Passed po rozszerzeniu testu warunku Halla o ReferenceFallbackUsed i dodaniu wymuszonego timeoutu Phase. Łącznie 20 nowych przypadków xUnit i dwie istniejące instancje testu Halla z dodatkową asercją. Kod produkcyjny bez zmian. Nie uruchamiano testów poza środowiskiem użytkownika; brak pełnego raportu całej solucji.

Poniższy prompt jest historycznym planem, nie poleceniem ponownej realizacji.

Odbiór: zero niewyjaśnionych rozbieżności P0, K i wykonalności w rozstrzygniętych przypadkach, niezależna mała enumeracja; odtwarzalne dane dla każdego Unknown lub błędu. Nie utożsamiać Unknown z Infeasible ani zgodnością.

```text
Kontynuujemy projekt PawelMali/Z25023_Mostostal_Ciecie, branch Seratacja-Optimizer-v3. Etap M3A.3. GitHub tylko do odczytu. Sam edytuję w Visual Studio. Sprawdź bieżący SHA i przeczytaj docs/PROJECT_CONTEXT.md, MACHINE.md, OPTIMIZATION.md, ROADMAP.md, BENCHMARKS.md, AI_WORKFLOW.md i PROMPTS.md (M3A.3) oraz docs/audits/AUDIT_M2C_20261209.md. Kod M3A.2 f118866. Nowsze decyzje projektowe mają pierwszeństwo przed pierwotnymi rekomendacjami audytu.

M3A.1 zakończony analitycznie: stałe Dmax, dowody i LB tylko w ramach bieżącego procesu, bez rozbudowanych certyfikatów i zmian API. Aplikacja nadrzędna waliduje produkt; nie powielamy tej kontroli i nie zmieniamy MachineConfig.Load(). M3A.2 zakończony: ProductionValidator.ValidateResult wspólny dla benchmarku i końcowej kontroli wszystkich ścieżek Hybrid; sprawdza okres, fazy, indeksy, powielone stemple, maski, cięcie i cykliczne przesuwy. Wynik fizycznie błędny w Hybrid powoduje wyjątek. P0 i dowód P1 obowiązkowe, cel pełnego planowania <2 s bez zmian.

Zacznij od automatycznych testów różnicowych Hybrid–Reference na identycznych operacjach/kandydatach, pełny Reference bez arcMinimumCycles, balance:false, allowCutOnly:false. Najpierw przejrzyj istniejące testy i zaproponuj jeden praktyczny, deterministyczny test parametryzowany lub pętlę obejmującą kilka różnorodnych poprawnych geometrii STD/SER, porównując K, P0, dowód P1 i wykonalność, nie identyczne fazy. Uwzględnij istniejący zestaw i nie powielaj ręcznie dziesiątek testów. Następnie niezależna mała enumeracja, stopniowo więcej lekkich prób geometrii/transformacji (docelowo do 10 000), reprezentatywny podzbiór pełnych solve, asymetryczne marginesy, granice SER, zawijanie, NWD, granice noża i Dmax, bit 31 oraz celowane wymuszenie fallbacku. Sztuczne grafy tylko dla uzasadnionych testów wewnętrznych, nie traktuj ich jak rzeczywistych zleceń. Nie wracaj do odrzuconych testów zmiany konfiguracji w trakcie pracy ani do rozbudowanej walidacji wejścia. Zapisuj seed i pełne rozbieżne wejście. Unknown/ERROR osobno, nie zaliczaj jako zgodność; porównuj rozstrzygnięte minima.

Prowadź mnie po polsku, jeden logiczny krok naraz. Dokładne ścieżki, pełne metody, kompaktowy C#, komentarze po polsku. Nie zmieniaj .slnx, PLC, produkcyjnego WPF ani MachineConfig.Load, nie rób zbędnych refaktoryzacji. Teraz podaj pierwszy test i oczekiwany rezultat, poczekaj na mój wynik. Zmiany dokumentacji i commit tylko na moje polecenie. Po odbiorze wskaż M3A.4.
```

<a id="m3a-4"></a>

### M3A.4 — Bazowy benchmark Release (zakończony)

M3A.4 zakończony w ograniczonym zakresie: [bazowy Release](benchmarks/README_M3A4.md), [commit archiwum 7eb3397](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/7eb339707c17f3253c4565131ff6a46c885e68e5). 436/436 P0/P1, 218/218 zgodnych K, brak przekroczeń 2 s; Hybrid maks. 235,328 ms STD i 3,682 ms SER, 157/218 przypadków bez CP-SAT. Pojedyncze serie, nie gwarancja wydajności. Kod produkcyjny bez zmian.

Poniższy prompt jest historycznym planem. Rozbudowane profilowanie przełożono do M3B.2 po M4.

Odbiór: Surowe CSV+JSON, SHA, definicje czasów, mediana/P95/P99 z odpowiednią próbą, maksimum, liczba >2 s, P0/P1 i nierozstrzygnięcia. Wymuszony pełny fallback. Wskazany rzeczywisty najdroższy etap.

```text
Repozytorium PawelMali/Z25023_Mostostal_Ciecie, branch Seratacja-Optimizer-v3. GitHub tylko do odczytu. Sam edytuję kod w Visual Studio. Sprawdź bieżący SHA; przeczytaj docs/PROJECT_CONTEXT.md, MACHINE.md, OPTIMIZATION.md, ROADMAP.md, BENCHMARKS.md, AI_WORKFLOW.md i odpowiedni blok PROMPTS.md oraz docs/audits/AUDIT_M2C_20261209.md. Kod M2C: 813a409, audyt stanu b0b0df9, ostatnia zmiana produkcyjna M3A.2 f118866, testy M3A.3 3e562b4. M3A.1–M3A.3 zamknięte: stałe Dmax, walidacja produktu w aplikacji nadrzędnej, wspólny ValidateResult w Hybrid, 110 porównań z Reference bez LB_arc, 6 enumeracji STD, 10 000 prób łukowych i fallback Passed. Nie powtarzaj M3A.3 bez wykazanej potrzeby. P0 i udowodnione P1 są obowiązkowe, cel pełnego planowania <2 s pozostaje bez zmian. Nie modyfikuj .slnx, PLC, produkcyjnego WPF ani MachineConfig.Load bez uzgodnienia; nie wykonuj niepotrzebnych refaktoryzacji. Kompaktowy C#, komentarze po polsku, dokładne ścieżki i pełne zmieniane metody. Jeden logiczny krok naraz, poczekaj na mój wynik. Zmiany dokumentacji i commit tylko na moje polecenie.

Zacznij od sprawdzenia aktualnej metodologii i bazowych pomiarów istniejącym benchmarkiem Phase/Hybrid STD/SER bez balansu w Release bez debuggera. Pokaż mi tylko pierwszy praktyczny krok. Zachowaj CSV/JSON, ustawienia i SHA. Dopiero na podstawie pomiarów dobierz minimalną potrzebną telemetrię czasu pełnego planowania: operacje/kandydaci, Arc/cięcie, LB, rekonstrukcja, model i solve Phase, Reference, P0, a także powód fallbacku, K, F, A i źródło dowodu. Zachowaj znaczenie PlanningSeconds/TotalSeconds; od M3A.2 wewnętrzna fizyczna P0 Hybrid wchodzi do PlanningSeconds, a zewnętrzna kontrola benchmarku do ValidationSeconds. Nie porównuj naiwnie z M2C. 622 ms testu 10 000 prób łukowych nie jest czasem planowania. Uruchom x64 Release bez debuggera na tym samym sprzęcie, kontrolowane ustawienia workerów/seed, cold start osobno i warm-up. Powtórzenia dostosuj do kosztu; dla wiarygodnego P99 pojedynczej instancji potrzeba odpowiednio dużej próby, raportuj metodę i liczebność. Osobno 55 unikalnych STD i 109 SER, 61 STD solverowych, wymuszony Reference i trudne instancje. Zapisz CSV+JSON, medianę, P95/P99, maksimum, wszystkie >2 s i nierozstrzygnięcia. Mierz zarządzane alokacje, natywne szczegółowo tylko przy potrzebie. Nie zmieniaj algorytmu przed pomiarami.

Po odbiorze przygotuj opis wykonanej pracy, testów i proponowany commit; dokumentację aktualizuj wyłącznie po moim poleceniu. Następny podetap: M3B.1.
```

<a id="m3b"></a>

## M3B — Budżet i wybór docelowej implementacji

Po M4B.5: [M3B.1](#m3b-1), następnie [M3B.2](#m3b-2). Bez złagodzenia P0/P1 ani celu czasu. Uwzględnić oba etapy (minimalizacja K i balansowanie) w jednym budżecie.

<a id="m3b-1"></a>

### M3B.1 — Wspólny budżet czasu i anulowanie

Odbiór: Wymuszony fallback/anulowanie respektuje uzgodnioną politykę; brak dowodu P1 nie kwalifikuje receptury. Brak fałszywych P1 i Infeasible; zachowanie poprawnego planu roboczego tylko jako diagnostyki tej samej instancji. Raport wszystkich przekroczeń 2 s.

```text
Repozytorium PawelMali/Z25023_Mostostal_Ciecie, branch Seratacja-Optimizer-v3. GitHub tylko do odczytu. Sam edytuję kod w Visual Studio. Sprawdź bieżący SHA; przeczytaj docs/PROJECT_CONTEXT.md, MACHINE.md, OPTIMIZATION.md, ROADMAP.md, BENCHMARKS.md, AI_WORKFLOW.md i odpowiedni blok PROMPTS.md oraz docs/audits/AUDIT_M2C_20261209.md. Kod M2C: 813a409, audyt stanu b0b0df9. Uwzględnij wykonane wcześniej podetapy. P0 i udowodnione P1 są obowiązkowe, cel pełnego planowania <2 s pozostaje bez zmian. Nie modyfikuj .slnx, PLC, produkcyjnego WPF ani MachineConfig.Load bez uzgodnienia; nie wykonuj niepotrzebnych refaktoryzacji. Kompaktowy C#, komentarze po polsku, dokładne ścieżki i pełne zmieniane metody. Jeden logiczny krok naraz, poczekaj na mój wynik. Zmiany dokumentacji i commit tylko na moje polecenie.

Przeczytaj wyniki M3A.4 oraz M4 i kod balansu. Budżet obejmuje obydwa etapy, z zachowaniem zatwierdzonego planu P0/P1 przy timeout opcjonalnego balansu. Zacznij od jednego testu wymuszonego fallbacku i upływu budżetu; zaprojektuj jeden termin całego żądania, kontrolę przed i po budowie modeli, pozostały czas solverów, rezerwę na końcowe P0 oraz anulowanie. Osobno rozstrzygnij z użytkownikiem możliwość jawnej dłuższej analizy po 2 s. Brak dowodu pozostaje nierozstrzygnięty, nie wydaje receptury. Nie deklaruj ścisłego czasu UI na podstawie limitu natywnego solve. Odróżnij plan roboczy od statusu fallbacku, ModelInvalid, wyjątku, anulowania i niewykonalności. Zachowuj tylko aktualny plan tej samej instancji.

Po odbiorze przygotuj opis wykonanej pracy, testów i proponowany commit; dokumentację aktualizuj wyłącznie po moim poleceniu. Następny podetap: M3B.2.
```

<a id="m3b-2"></a>

### M3B.2 — Wybór docelowej implementacji

Odbiór: Decyzja oparta na kontrolowanym Release, zerze rozbieżności P0/P1 i powtarzalnej korzyści ponad rozrzut. Nie pogarszać poprawności ani celu <2 s. Jeśli wyniki spełniają wymagania, zachować prostszą wersję.

```text
Repozytorium PawelMali/Z25023_Mostostal_Ciecie, branch Seratacja-Optimizer-v3. GitHub tylko do odczytu. Sam edytuję kod w Visual Studio. Sprawdź bieżący SHA; przeczytaj docs/PROJECT_CONTEXT.md, MACHINE.md, OPTIMIZATION.md, ROADMAP.md, BENCHMARKS.md, AI_WORKFLOW.md i odpowiedni blok PROMPTS.md oraz docs/audits/AUDIT_M2C_20261209.md. Kod M2C: 813a409, audyt stanu b0b0df9. Uwzględnij wykonane wcześniej podetapy. P0 i udowodnione P1 są obowiązkowe, cel pełnego planowania <2 s pozostaje bez zmian. Nie modyfikuj .slnx, PLC, produkcyjnego WPF ani MachineConfig.Load bez uzgodnienia; nie wykonuj niepotrzebnych refaktoryzacji. Kompaktowy C#, komentarze po polsku, dokładne ścieżki i pełne zmieniane metody. Jeden logiczny krok naraz, poczekaj na mój wynik. Zmiany dokumentacji i commit tylko na moje polecenie.

Na podstawie kontrolowanego Release kompletnego algorytmu po M4 i M3B.1 oceń Hybrid jako docelowy silnik. Zbierz powtórzenia cold/warm, czasy etapów i fallback, alokacje gdy potrzebne, mediana/P95/P99 z liczebnością, maksimum i wszystkie przekroczenia 2 s. Porównaj z bazą M3A.4 oraz wyniki B i źródła dowodu. Nie przepisywać LINQ ani eliminować CP-SAT bez zmierzonej potrzeby. Porównaj pojedynczo, jeśli uzasadnione: Phase z/bez poprawnej LB, uproszczenie dowodu dla K=LB_arc po pełnym P0, generowanie tylko wybranych fizycznych przypisań, pełny graf dopiero w fallbacku, ograniczona próba innego minimum dla 46 STD. Zachować wszystkie fizyczne alternatywy po zawijaniu, nie liczyć LB komponentów pełnego problemu na okrojonej liście. 15 STD wymaga K>LB_arc. Sprawdź P0/P1 niezależnie i porównaj te same wejścia, nie akceptuj zysku poniżej rozrzutu. Jeśli nie ma istotnej korzyści, wybierz obecną prostszą implementację. Po odbiorze wskaż M4A.

Po odbiorze przygotuj opis wykonanej pracy, testów i proponowany commit; dokumentację aktualizuj wyłącznie po moim poleceniu. Następny podetap: M5A.
```

<a id="m4a"></a>

## M4A — Matematyka obciążenia

Uzgodniona kolejność: M3A.4 (bazowy Release, zakończony) → M4A.1 (zakończony) → M4A.2 (zakończony) → M4B.1 (zakończony) → M4B.2 (zakończony) → M4B.3–M4B.5 → M3B.1 → M3B.2 → M5A/M5B → M6. Szczegółowe profilowanie, powtórzenia i decyzje wydajnościowe po wdrożeniu balansu; nie rozwijać minimalizacji K bez zmierzonej potrzeby. Uzgodniono miękki budżet 100 ms dla pojedynczego MCF wraz z LB, budową, odtworzeniem i walidacją; po przekroczeniu zachować bazę. Natywne Solve() nie ma udostępnionego limitu czasu/anulowania w C# v9.15. Produkcyjny wspólny termin/anulowanie w M3B.1. Cel całego procesu <2 s bez zmian; P0/P1 obowiązkowe, dowód optimum balansu opcjonalny.

<a id="m4a-1"></a>

### M4A.1 — Funkcja kosztu

Zakończony — prompt historyczny. Zatwierdzono B=Σ(STD_i+SER_i)² bez dodatkowego kryterium minimum. Centrowanie odłożone.

```text
Pracujemy nad PawelMali/Z25023_Mostostal_Ciecie, branch Seratacja-Optimizer-v3. GitHub tylko do odczytu. Sprawdź bieżący SHA; przeczytaj docs/PROJECT_CONTEXT.md, MACHINE.md, OPTIMIZATION.md, ROADMAP.md, BENCHMARKS.md, AI_WORKFLOW.md, BALANCING.md i odpowiednią sekcję PROMPTS.md. Bazowy Release: docs/benchmarks/README_M3A4.md (7eb3397), kod produkcyjny f118866, testy 3e562b4. M3A.1–M3A.4 zakończone. Najpierw P0 i udowodnione K/P1, potem opcjonalny balans bez zwiększenia K i bez pogorszenia uzgodnionej miary, ponowna walidacja P0. Cel całego planowania <2 s, nie deklaruj go przed pomiarem. Nie wracaj do odrzuconych testów zmiennego Dmax ani walidacji aplikacji nadrzędnej. Bez zużycia narzędzi, bez progu 8. Zachowaj istniejące solvery jako odniesienie, nie modyfikuj .slnx, PLC, produkcyjnego WPF ani MachineConfig.Load. Sam edytuję w Visual Studio; po polsku, jeden logiczny krok naraz, dokładne ścieżki, pełne metody, kompaktowy C#, komentarze po polsku. Czekaj na mój wynik. Zmiany dokumentacji i commit tylko na moje polecenie.

Zacznij analitycznie, bez zmian kodu. Przeanalizuj FixedPhaseBalancer i CpSatReferenceOptimizer, porównaj starą miarę z kandydatem B=Σ(STD+SER)^2 na rzeczywistych przykładach z Release. Zbadaj wyrównanie, najmniejszy takt, ewentualne konflikty celów i symetrię sił (drugorzędna), zaproponuj kolejność celów. Nie uznawaj B za zatwierdzone technologicznie ani nie wprowadzaj twardych progów. Najpierw uzgodnij miarę, potem mały wspólny miernik/test jeśli potrzebny. Następny M4A.2.
```

<a id="m4a-2"></a>

### M4A.2 — Dolne granice balansu

Zakończony — prompt historyczny. Zaimplementowano komponenty grafu, pojemności i DP, nie osobny algorytm klas reszt. Kod [1757073](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/175707382e9b63b251589d8e01ec6110c082718b), 5/5 Passed, [benchmark 218 przypadków](benchmarks/README_M4A2.md).

```text
Pracujemy nad PawelMali/Z25023_Mostostal_Ciecie, branch Seratacja-Optimizer-v3. GitHub tylko do odczytu. Sprawdź bieżący SHA; przeczytaj docs/PROJECT_CONTEXT.md, MACHINE.md, OPTIMIZATION.md, ROADMAP.md, BENCHMARKS.md, AI_WORKFLOW.md, BALANCING.md i odpowiednią sekcję PROMPTS.md. Bazowy Release: docs/benchmarks/README_M3A4.md (7eb3397), kod produkcyjny f118866, testy 3e562b4. M3A.1–M3A.4 zakończone. Najpierw P0 i udowodnione K/P1, potem opcjonalny balans bez zwiększenia K i bez pogorszenia uzgodnionej miary, ponowna walidacja P0. Cel całego planowania <2 s, nie deklaruj go przed pomiarem. Nie wracaj do odrzuconych testów zmiennego Dmax ani walidacji aplikacji nadrzędnej. Bez zużycia narzędzi, bez progu 8. Zachowaj istniejące solvery jako odniesienie, nie modyfikuj .slnx, PLC, produkcyjnego WPF ani MachineConfig.Load. Sam edytuję w Visual Studio; po polsku, jeden logiczny krok naraz, dokładne ścieżki, pełne metody, kompaktowy C#, komentarze po polsku. Czekaj na mój wynik. Zmiany dokumentacji i commit tylko na moje polecenie.

Wyprowadź LB(N,K) dla zatwierdzonego celu B i poprawną globalną granicę po klasach reszt (z offsetem SER). Dla ustalonego podziału k_r osobna granica, dla globalnego minimum DP po wszystkich dopuszczalnych k_r z Σk_r=K. Nie używaj podziału aktualnego planu jako globalnego dowodu. Wykorzystaj udowodnione LB_arc/pojemności per grupa; Dmax/cięcie można rozluźnić tylko dla LB. Zweryfikuj małą enumeracją i bazą 218 etykiet. Następny M4B.1.
```

<a id="m4b"></a>

## M4B — Matematyczne balansowanie i integracja

<a id="m4b-1"></a>

### M4B.1 — MinCostFlow

**Zakończony.** M4B.1 zakończony w zakresie implementacji i trzech regresji, kod [1dab317](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/1dab3170b88a756534f3ddf60a7dd91e657719e7), HEAD po merge [363c956](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/363c956ce69777a5addc1711bd49bef3ba10c9fd). Użytkownik potwierdził 3/3 Passed: B 785→421, 637→625, 386→384; optimum ustalonych faz we wszystkich, globalne w A i C. Szczegóły: [README_M4B1.md](benchmarks/README_M4B1.md). Poniższy prompt jest historyczny.

```text
Pracujemy nad PawelMali/Z25023_Mostostal_Ciecie, branch Seratacja-Optimizer-v3. GitHub tylko do odczytu. Sprawdź bieżący SHA; przeczytaj docs/PROJECT_CONTEXT.md, MACHINE.md, OPTIMIZATION.md, ROADMAP.md, BENCHMARKS.md, AI_WORKFLOW.md, BALANCING.md i odpowiednią sekcję PROMPTS.md. Bazowy Release: docs/benchmarks/README_M3A4.md (7eb3397), kod produkcyjny f118866, testy 3e562b4. M3A.1–M3A.4 i M4A.1–M4A.2 zakończone. Ostatni kod 175707382e9b63b251589d8e01ec6110c082718b. Przeczytaj także docs/benchmarks/README_M4A2.md i BalanceLowerBoundCalculator.cs, jego testy, OptimizationBenchmark, OptimizedCycle, FixedPhaseBalancer oraz HybridOptimizer. Zatwierdzono B=Σ(STD_i+SER_i)² (minimalizacja wariancji), bez osobnego celu minimum, bez wag/progów, centrowanie odłożone. 5/5 Passed, 218/218 P0/P1, 59/218 silniejszych LB, 54/218 bazowych planów osiąga globalną LB. Najpierw P0 i udowodnione K/P1, potem opcjonalny balans bez zwiększenia K i bez pogorszenia uzgodnionej miary, ponowna walidacja P0. Cel całego planowania <2 s, nie deklaruj go przed pomiarem. Nie wracaj do odrzuconych testów zmiennego Dmax ani walidacji aplikacji nadrzędnej. Bez zużycia narzędzi, bez progu 8. Zachowaj istniejące solvery jako odniesienie, nie modyfikuj .slnx, PLC, produkcyjnego WPF ani MachineConfig.Load. Sam edytuję w Visual Studio; po polsku, jeden logiczny krok naraz, dokładne ścieżki, pełne metody, kompaktowy C#, komentarze po polsku. Czekaj na mój wynik. Zmiany dokumentacji i commit tylko na moje polecenie.

Zaprojektuj dokładny model operacja→slot (faza, PunchIndex)→takt; integralność, pojemność slotu 1, wszystkie operacje raz, minimum 1 operacja w takcie przez dolne ograniczenia, koszty marginalne 1,3,5,... dla B. Zweryfikuj C# API OR-Tools z używaną wersją. Zachowaj pełne OperationAssignment, fazy, cięcie, nóż i K, P0 po zmianie. Rozróżnij optimum fazowe i globalne; nie obiecuj czasu. Uzgodnij ograniczony eksperymentalny budżet i zachowanie bazy przed uruchomieniem balansu. Najpierw osobna klasa, bez integracji produkcyjnej. Użyj trzech regresji z BALANCING.md: 28,1→15,14 (B=421), 14,21→15,20 (B=625, ustalone fazy; 17,18 tylko przy innych fazach w M4B.3), SER 48/6→8,8,8,8,8,8 (B=384). Odtwórz konkretne archiwalne fazy i nóż; nie zakładaj, że Hybrid zwróci identyczny plan w kolejnych uruchomieniach. Zachowaj stare solwery i znaczenie ich flag; nowy dowód globalny tylko po poprawnym P0/P1 i osiągnięciu poprawnej globalnej LB albo pełnym dowodzie. Następny M4B.2.
```

<a id="m4b-2"></a>

### M4B.2 — Porównanie MCF i CP-SAT

**Zakończony w uzgodnionym zakresie.** M4B.2 zakończony w zakresie pięciu testów i benchmarku, kod [31969b0](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/31969b0cd71a7790982bb27e714b7ef3ee421213). 5/5 Passed według użytkownika; 872/872 P0/P1, 436/436 par o zgodnym optimum ustalonych faz; zero timeoutów w serii 100 ms. MCF średnio 0,578 ms vs CP-SAT 6,622 ms (11,47×), maks. 2,657 ms w tej serii. 104/218 globalnych dowodów, 114/218 pozostaje bez dowodu; B 355640→350944, LB 319724. MCF wybrany jako docelowy balancer ustalonych faz, CP-SAT jako referencja; integracja dopiero M4B.5. [Raport M4B.2](benchmarks/README_M4B2.md). Nie wykonano osobnej regresji wymuszonego łańcucha przeprzypisań ani kontrolowanych powtórzeń/serii wielowątkowej; test konfliktu syntetyczny, timeout sprawdzony przy zerowym budżecie. Benchmark nie gwarantuje <2 s ani osiągalności LB. Metadane wskazują 58c3a5f (lokalna implementacja przed commitem 31969b0). Poniższy prompt jest historyczny.

```text
Pracujemy nad PawelMali/Z25023_Mostostal_Ciecie, branch Seratacja-Optimizer-v3. GitHub tylko do odczytu. Sprawdź bieżący SHA; przeczytaj docs/PROJECT_CONTEXT.md, MACHINE.md, OPTIMIZATION.md, ROADMAP.md, BENCHMARKS.md, AI_WORKFLOW.md, BALANCING.md i odpowiednią sekcję PROMPTS.md. Bazowy Release: docs/benchmarks/README_M3A4.md (7eb3397), kod produkcyjny f118866, testy 3e562b4. M3A.1–M3A.4 zakończone. Najpierw P0 i udowodnione K/P1, potem opcjonalny balans bez zwiększenia K i bez pogorszenia uzgodnionej miary, ponowna walidacja P0. Cel całego planowania <2 s, nie deklaruj go przed pomiarem. Nie wracaj do odrzuconych testów zmiennego Dmax ani walidacji aplikacji nadrzędnej. Bez zużycia narzędzi, bez progu 8. Zachowaj istniejące solvery jako odniesienie, nie modyfikuj .slnx, PLC, produkcyjnego WPF ani MachineConfig.Load. Sam edytuję w Visual Studio; po polsku, jeden logiczny krok naraz, dokładne ścieżki, pełne metody, kompaktowy C#, komentarze po polsku. Czekaj na mój wynik. Zmiany dokumentacji i commit tylko na moje polecenie.

M4B.1 zakończony, ostatni kod 1dab3170b88a756534f3ddf60a7dd91e657719e7 (merge 363c956). Przeczytaj MinCostFlowBalancer.cs, MinCostFlowBalancerTests.cs i docs/benchmarks/README_M4B1.md. Budżet eksperymentalny 100 ms miękki, testy poprawności bez limitu; produkcyjna integracja dopiero M4B.5. Porównuj oba solwery na tym samym harmonogramie wejściowym i tych samych kandydatach, rozdziel pominięcie solvera z LB od faktycznego solve. Najpierw mała niezależna enumeracja z konfliktami slotów, niepustością i łańcuchami przeprzypisań; następnie porównaj MCF z CP-SAT przy identycznym nowym B, identycznych fazach i ograniczeniach. Zachowaj starą punktację historycznie. Benchmark 218 etykiet, B, min, rozstęp, 1 i ≤3, LB, globalny i fazowy dowód, czasy i statusy. Nie licz timeoutu jako zgodności/dowodu. Następny M4B.3, tylko jeśli jest potrzeba poprawy faz.
```

<a id="m4b-3"></a>

### M4B.3 — ModularPhaseSearch

**Następny etap.** M4B.2 zakończony w zakresie pięciu testów i benchmarku, kod [31969b0](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/31969b0cd71a7790982bb27e714b7ef3ee421213). 5/5 Passed według użytkownika; 872/872 P0/P1, 436/436 par o zgodnym optimum ustalonych faz; zero timeoutów w serii 100 ms. MCF średnio 0,578 ms vs CP-SAT 6,622 ms (11,47×), maks. 2,657 ms w tej serii. 104/218 globalnych dowodów, 114/218 pozostaje bez dowodu; B 355640→350944, LB 319724. MCF wybrany jako docelowy balancer ustalonych faz, CP-SAT jako referencja; integracja dopiero M4B.5. [Raport M4B.2](benchmarks/README_M4B2.md).

```text
Pracujemy nad PawelMali/Z25023_Mostostal_Ciecie, branch Seratacja-Optimizer-v3. GitHub tylko do odczytu. Sprawdź bieżący SHA; przeczytaj docs/PROJECT_CONTEXT.md, MACHINE.md, OPTIMIZATION.md, ROADMAP.md, BENCHMARKS.md, AI_WORKFLOW.md, BALANCING.md i odpowiednią sekcję PROMPTS.md. Bazowy Release: docs/benchmarks/README_M3A4.md (7eb3397), kod produkcyjny f118866, testy 3e562b4. M3A.1–M3A.4 zakończone. Najpierw P0 i udowodnione K/P1, potem opcjonalny balans bez zwiększenia K i bez pogorszenia uzgodnionej miary, ponowna walidacja P0. Cel całego planowania <2 s, nie deklaruj go przed pomiarem. Nie wracaj do odrzuconych testów zmiennego Dmax ani walidacji aplikacji nadrzędnej. Bez zużycia narzędzi, bez progu 8. Zachowaj istniejące solvery jako odniesienie, nie modyfikuj .slnx, PLC, produkcyjnego WPF ani MachineConfig.Load. Sam edytuję w Visual Studio; po polsku, jeden logiczny krok naraz, dokładne ścieżki, pełne metody, kompaktowy C#, komentarze po polsku. Czekaj na mój wynik. Zmiany dokumentacji i commit tylko na moje polecenie.

M4B.2 zakończony, kod 31969b0cd71a7790982bb27e714b7ef3ee421213; przeczytaj docs/benchmarks/README_M4B2.md, MinCostFlowBalancer.cs, BalanceLowerBoundCalculator.cs, HybridOptimizer.cs, PhaseCycleBuilder.cs, CircularArcOptimizer.cs, ModularPhaseTransform.cs, OperationArcGenerator.cs, CycleCandidateGenerator.cs i odpowiednie testy. 872/872 P0/P1, 436/436 zgodnych kosztów, 104/218 globalnych dowodów w serii 100 ms, MCF średnio 0,578 ms, maks. 2,657 ms. Pozostałe 114/218 bez dowodu globalnego; luka B względem LB nie jest dowodem osiągalności. Najpierw analiza geometrii i matematyki, bez kodu; zaproponuj sposób generowania i filtrowania legalnych alternatyw, dowody/ograniczenia, osobny budżet do uzgodnienia. MCF wymaga poprawnego wykonalnego planu wejściowego o nowych fazach — nie przekazuj pustych lub sztucznych cykli z flagą P1; zachowaj bazę i udowodnione K. Nie licz na wielokrotne ponowne liczenie globalnej LB, rozważ współdzielenie stałych danych. Regresje: STD 1193/30,4/33,3 T archiwalne fazy 1355,38005 B=625; alternatywa 4705,64645, nóż 244805 B=613. Trudne etykiety STD 1193/11,1 i SER 2500/11,1 z raportu. Oddziel wynik fazowy od globalnego, nie ukrywaj niepowodzeń, zachowaj dotychczasowe solwery; brak integracji produkcyjnej do M4B.5. Zbadaj zmianę jednego taktu w klasie reszty o modularne indeksy, alternatywne pokrycia, szybkie filtry pokrycia, fizyczny Dmax i możliwe cięcie, MCF dla legalnych wariantów. K niezmienne, zachowaj bazę; stop przy globalnej LB, budżet i rzeczywiste zyski. Lokalny wybór faz heurystyczny; nie deklaruj globalnego optimum bez dowodu. Następny M4B.4 lub M4B.5.
```

<a id="m4b-4"></a>

### M4B.4 — Warunkowy DP

```text
Pracujemy nad PawelMali/Z25023_Mostostal_Ciecie, branch Seratacja-Optimizer-v3. GitHub tylko do odczytu. Sprawdź bieżący SHA; przeczytaj docs/PROJECT_CONTEXT.md, MACHINE.md, OPTIMIZATION.md, ROADMAP.md, BENCHMARKS.md, AI_WORKFLOW.md, BALANCING.md i odpowiednią sekcję PROMPTS.md. Bazowy Release: docs/benchmarks/README_M3A4.md (7eb3397), kod produkcyjny f118866, testy 3e562b4. M3A.1–M3A.4 zakończone. Najpierw P0 i udowodnione K/P1, potem opcjonalny balans bez zwiększenia K i bez pogorszenia uzgodnionej miary, ponowna walidacja P0. Cel całego planowania <2 s, nie deklaruj go przed pomiarem. Nie wracaj do odrzuconych testów zmiennego Dmax ani walidacji aplikacji nadrzędnej. Bez zużycia narzędzi, bez progu 8. Zachowaj istniejące solvery jako odniesienie, nie modyfikuj .slnx, PLC, produkcyjnego WPF ani MachineConfig.Load. Sam edytuję w Visual Studio; po polsku, jeden logiczny krok naraz, dokładne ścieżki, pełne metody, kompaktowy C#, komentarze po polsku. Czekaj na mój wynik. Zmiany dokumentacji i commit tylko na moje polecenie.

Tylko gdy poprzednie wyniki uzasadnią dodatkową złożoność. Sprawdź dowód wymiany i uporządkowane bloki w równych przedziałach liniowych, rozszerzenie na łuki, różne typy, konflikty, Dmax i cięcie. Mała enumeracja, koszt i porównanie. Można pominąć jeśli brak korzyści lub dowodu. Następny M4B.5.
```

<a id="m4b-5"></a>

### M4B.5 — Integracja

```text
Pracujemy nad PawelMali/Z25023_Mostostal_Ciecie, branch Seratacja-Optimizer-v3. GitHub tylko do odczytu. Sprawdź bieżący SHA; przeczytaj docs/PROJECT_CONTEXT.md, MACHINE.md, OPTIMIZATION.md, ROADMAP.md, BENCHMARKS.md, AI_WORKFLOW.md, BALANCING.md i odpowiednią sekcję PROMPTS.md. Bazowy Release: docs/benchmarks/README_M3A4.md (7eb3397), kod produkcyjny f118866, testy 3e562b4. M3A.1–M3A.4 zakończone. Najpierw P0 i udowodnione K/P1, potem opcjonalny balans bez zwiększenia K i bez pogorszenia uzgodnionej miary, ponowna walidacja P0. Cel całego planowania <2 s, nie deklaruj go przed pomiarem. Nie wracaj do odrzuconych testów zmiennego Dmax ani walidacji aplikacji nadrzędnej. Bez zużycia narzędzi, bez progu 8. Zachowaj istniejące solvery jako odniesienie, nie modyfikuj .slnx, PLC, produkcyjnego WPF ani MachineConfig.Load. Sam edytuję w Visual Studio; po polsku, jeden logiczny krok naraz, dokładne ścieżki, pełne metody, kompaktowy C#, komentarze po polsku. Czekaj na mój wynik. Zmiany dokumentacji i commit tylko na moje polecenie.

Zintegruj opcjonalny balans z Hybrid: baza P0/P1, globalne LB, MCF, ograniczone szukanie faz, opcjonalny globalny CP-SAT tylko gdy potrzebny i w dostępnym czasie. Nie zwiększaj K, nie pogarszaj uzgodnionej miary, waliduj P0, zachowuj bazę przy błędzie/timeout i raportuj powód. Oddziel flagi P1, optimum fazowego B i globalnego B; symetria osobno. Benchmark pełnej ścieżki i testy. Następny M3B.1 (wspólny budżet), potem M3B.2 (profil i decyzja).
```

<a id="m5a"></a>

## M5A — Wybór planu i pętla PLC

Zweryfikowana pętla zaczyna się po cięciu i kończy cięciem. Pierwszy przesuw pozostaje dodatni, a suma wynosi T.

```text
Pracujemy na GitHub w PawelMali/Z25023_Mostostal_Ciecie, gałąź Seratacja-Optimizer-v3. Etap M5A.
GitHub tylko do odczytu. Sprawdź bieżący commit i przeczytaj w docs/ pliki PROJECT_CONTEXT.md, MACHINE.md, OPTIMIZATION.md, ROADMAP.md, BENCHMARKS.md i AI_WORKFLOW.md oraz kod związany z tym etapem. Uwzględnij wykonane już zmiany.

Przeczytaj wynik optymalizacji, SimulationStep, GeneralizedStep, MainWindow i dostępny kod odbiorcy. Zacznij od testu rotacji dla D03. Zaproponuj prostą warstwę wyboru silnika oraz przekształcenia planu P0+P1 w standardową pętlę produkcyjną. Zachowaj mapowanie uint, flagę cięcia, pozycję noża i przesuw przez granicę. Przetestuj cięcie pierwsze, środkowe i ostatnie oraz okres jednotaktowy. Nie zmieniaj formatu PLC ani obsługi rozruchu i końca. Jeśli brak kodu odbiorcy, wskaż zakres niezweryfikowanej zgodności.

Ja wprowadzam zmiany w Visual Studio. Prowadź mnie po polsku, jeden krok naraz. Przy zmianie kodu podaj ścieżkę i pełną metodę albo małą klasę, kompaktowy C# i sposób weryfikacji. Poczekaj na mój wynik. Po odbiorze M5A przygotuj podsumowanie, poprawki do dokumentacji i opis commita oraz wskaż kolejny blok M5B.
```

<a id="m5b"></a>

## M5B — WPF i obsługa błędnego wyniku

Interfejs rozróżnia statusy i nie prezentuje błędnego lub nieudowodnionego planu jako gotowego.

```text
Pracujemy na GitHub w PawelMali/Z25023_Mostostal_Ciecie, gałąź Seratacja-Optimizer-v3. Etap M5B.
GitHub tylko do odczytu. Sprawdź bieżący commit i przeczytaj w docs/ pliki PROJECT_CONTEXT.md, MACHINE.md, OPTIMIZATION.md, ROADMAP.md, BENCHMARKS.md i AI_WORKFLOW.md oraz kod związany z tym etapem. Uwzględnij wykonane już zmiany.

Prześledź RunSimulationButton_Click, wyniki walidacji, tworzenie pętli i wizualizację. Zacznij od przypadku, w którym obecny interfejs pokazuje sukces mimo błędu walidacji lub braku pełnego okresu. Zaproponuj jeden warunek akceptacji P0+P1, wyczyść nieaktualny plan i rozdziel wynik diagnostyczny od zatwierdzonego. Później podłącz serwis M5A, zachowując możliwość kontrolowanego porównania ze starszym kodem. Obsłuż anulowanie, brak dowodu i ochronę przed wyświetleniem starego wyniku po zmianie parametrów. Sprawdź to w symulacji, bez wysyłania zleceń na maszynę.

Ja wprowadzam zmiany w Visual Studio. Prowadź mnie po polsku, jeden krok naraz. Przy zmianie kodu podaj ścieżkę i pełną metodę albo małą klasę, kompaktowy C# i sposób weryfikacji. Poczekaj na mój wynik. Po odbiorze M5B przygotuj podsumowanie, poprawki do dokumentacji i opis commita oraz wskaż kolejny blok M6.
```

<a id="m6"></a>

## M6 — Regresja i zamknięcie prac

Wyniki są odtwarzalne, rozbieżności opisane, dokumentacja odpowiada wersji sprawdzonej w Visual Studio.

```text
Pracujemy na GitHub w PawelMali/Z25023_Mostostal_Ciecie, gałąź Seratacja-Optimizer-v3. Etap M6.
GitHub tylko do odczytu. Sprawdź bieżący commit i przeczytaj w docs/ pliki PROJECT_CONTEXT.md, MACHINE.md, OPTIMIZATION.md, ROADMAP.md, BENCHMARKS.md i AI_WORKFLOW.md oraz kod związany z tym etapem. Uwzględnij wykonane już zmiany.

Przeczytaj bieżące dokumenty, historię zmian i raporty. Zacznij od tabeli wymagań z MACHINE.md z odpowiadającymi im testami i brakami. Następnie przeprowadźmy regresję obu trybów, P/T, przypadków granicznych, błędów, rotacji i wydajności. Oddziel dowód minimum, walidację programu i odbiór technologiczny. Podsumuj niewykonalne i nierozstrzygnięte konfiguracje. Uaktualnij treść dokumentacji do ręcznego wprowadzenia. Wycofanie starych algorytmów pozostaw jako osobną decyzję.

Ja wprowadzam zmiany w Visual Studio. Prowadź mnie po polsku, jeden krok naraz. Przy zmianie kodu podaj ścieżkę i pełną metodę albo małą klasę, kompaktowy C# i sposób weryfikacji. Poczekaj na mój wynik. Po odbiorze M6 przygotuj podsumowanie, poprawki do dokumentacji i opis commita.
```

<a id="wznowienie"></a>

## Wznowienie

```text
Wznawiamy pracę w PawelMali/Z25023_Mostostal_Ciecie na gałęzi Seratacja-Optimizer-v3. GitHub tylko do odczytu. Przeczytaj docs/PROJECT_CONTEXT.md, MACHINE.md, OPTIMIZATION.md, ROADMAP.md, BENCHMARKS.md, AI_WORKFLOW.md i odpowiedni blok PROMPTS.md. Sprawdź stan aktualnego kodu względem ostatniego potwierdzonego kroku. Jeśli podałem lokalne zmiany z Visual Studio, uwzględnij je. Gdy nie da się ustalić miejsca wznowienia, poproś o ostatni wynik testu. Kontynuuj od pierwszej brakującej czynności, po polsku, bez powtarzania odebranych kroków. Sam wpisuję kod. Po jednym kroku poczekaj na wynik.
```


<a id="audit-m2c"></a>

## Niezależny audyt po M2C

Wykonany dla b0b0df9; [raport](audits/AUDIT_M2C_20261209.md) i [weryfikator](audits/weryfikacja_m2c.py). Poniższy prompt jest historyczny i może posłużyć do ponownego audytu w przyszłości.

```text
Repozytorium PawelMali/Z25023_Mostostal_Ciecie, branch Seratacja-Optimizer-v3, kod M2C 813a409. Przeprowadź niezależny, krytyczny audyt matematyki, implementacji, wydajności i roadmapy. Nie wykonuj commitów ani zmian. Odczytaj docs/, kod i testy oraz oryginalne CSV/JSON w docs/benchmarks/. Zweryfikuj twierdzenia zamiast je przyjmować. Oceń transformację modularną, dokładność łuków, wymuszenie cięcia, dolne granice i ich kontrakt, skojarzenia, fizyczne przypisania, walidację P0, dowód P1, statusy, wyjątki, fallback i budżet całości. Szukaj kontrprzykładów oraz nieobsługiwanej geometrii. Przelicz pomiary, oddziel statyczną analizę od wykonanych testów, uwzględnij Debug i brak powtórzeń. Oceń pełne generowanie kandydatów, enumerację cięcia, alokacje, walidację i solvery; nie optymalizuj bez dowodu korzyści. Zaproponuj Release z warm-up/powtórzeniami, medianą/P95/P99/max, alokacjami i trudnymi instancjami. Oceń Hybrid i alternatywy, zasadność dalszego eliminowania CP-SAT, M3–M6 i opcjonalny balans przy stałym K. Raport po polsku: wnioski, dowody, konkretne błędy z lokalizacjami, ryzyko, korzyści/nakład, kryteria odbioru, zweryfikowana roadmapa i prompty wdrożeniowe. Użytkownik sam zmienia kod w Visual Studio, krok po kroku. Nie udawaj wykonania testów ani pomiarów, których nie możesz uruchomić.
```
