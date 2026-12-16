# Algorytm pakietowy — aktywny kierunek

## Aktualizacja P6.1 — 2026-12-16 (nadrzędna wobec historii)

Stan 2026-12-16: P6.1 zakończony w zakresie prób potwierdzonych przez użytkownika. Aktualna konfiguracja produkcyjna: układ 1 SER–SER–STD–STD, klasyczny ProductionLogic z optimizePackages:true, bez dodatkowego balansowania. Układ 6 i Balanced AutoTarget pozostają kierunkiem badawczym, nie domyślną recepturą PLC. Szczegóły: [P6_1.md](P6_1.md).
GenerateProductionRecipe preferuje zwalidowany drugi okres z symulacji czterech detali, następnie pozostałe okresy. Awaryjnie grupuje wszystkie takty według fazy modulo L+BladeWidth względem kotwicy cięcia, scala maski OR, odtwarza dodatnie przesuwy i waliduje geometrię, przesuwy i nóż. Brak poprawnej receptury powoduje wyjątek. AllSteps pozostaje symulacją skończoną, PeriodSteps jest recepturą cykliczną.

---

## Aktualizacja P5C–P6 — 2026-12-13

SelectRecipe wybiera najmniejsze (K,P,H,B) wśród kandydatów spełniających próg; w razie braku najmniejsze (P,K,H,B) z TargetReached=false. Guarded preferowany przy pełnym remisie w tym samym budżecie. WPF AutoTarget nie akceptuje receptury niespełniającej progu. Domyślna edytowalna wartość pola 1750; budżet do +3. Nie jest to fizyczny limit prasy ani dowód minimum K. Rdzeń Balanced i eksperymenty bez zmian. Wybrany układ 6; dalsze strojenie skoncentrowane na nim. [P5C_P6.md](P5C_P6.md).

---

## Aktualizacja P5A/P5B — 2026-12-13

Obowiązują trzy generatory opisane w [P5B.md](P5B.md). Moment 8 w V3 minimalizuje leksykograficznie (deltaH, deltaB) przy ustalonych fazach. Balanced wykorzystuje ten sam katalog legalnych przypisań i CreatePeriod: BFS składowych grafu operacja–faza, BigInteger, Beam Search width=64, zachłanne przypisania z lokalną poprawą, dodawanie/wymiana faz, shortlist i łączenie składowych z kontrolą cięcia i cyklicznego Dmax. Peak minimalizuje (P,H,B); Guarded dodatkowo wymaga niepogorszenia P,H,K*B oraz liczby taktów F=1, F<=3, F>=29 względem Moment 8. Budżet K…K+3 dotyczy całego okresu, nie każdej składowej. Brak planu nie jest dowodem niewykonalności. Nie ma gwarancji optimum globalnego. P5C dotyczy wyboru z kandydatów, nie dalszego strojenia wyszukiwania.

---

**Obowiązuje na gałęzi `Seratacja-Pakiety` od 2026-12-10.** Baza: `Seratacja-BalanceTool`, commit `f9b53c918803240a0fb7d5bc329a9c0e7873e84b`. Etapy M są zamrożone po M4B.2; M4B.3 i dalsze nie są zadaniami tej gałęzi.

Aktualny generator: ProductionLogic.CalculateBalancedChunks, CalculatePassesForChunk, GeneratePassPlacements, FindPassConnections, SelectBestConnections, TryOptimizePasses, CalculateOptimalKnifePosition i GenerateProductionSteps. Obecne kojarzenie maksymalizuje liczbę połączeń; `groups.Count >= originalCycles` odrzuca poprawę bez zmniejszenia taktów. W P0B nie zmieniono tej logiki.

Core: PositionMath, RequiredOperation/OperationKind, ProductionLogic i ProductionValidator (ValidatePeriod, ValidateDisplacements, ValidateKnife). Experimental: solvery, modele, OptimizationResultValidator delegujący walidację do Core, OptimizationBenchmark. MainWindow.Experimental.cs wydziela handler, a XAML zawiera rozwijaną sekcję eksperymentalną. Google.OrTools pozostaje w tym samym projekcie. Testy rozdzielone na Core i Experimental; Namespace PackageBenchmarkTests.cs poprawiono w P0C. Normalny WPF nadal używa optimizePackages:true, skaner legacy bez tej opcji. W P0B ProductionLogic zmienił jedynie import.

P0C zakończony w uzgodnionym zakresie, kod [d870099](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/d8700991184afb841cda0e79cc6e3543f64b3a5c). W benchmarku Release (OptimizePackages=true, limit 900 mm) 109/109 STD i 109/109 SER poprawnych okresów; zero błędów geometrii, przesuwu i cięcia. STD: 33 naruszenia usunięte, maksymalny przesuw 1043,60 → 889,00 mm, suma taktów 415 → 488. SER: 508,00 mm i 1124 takty bez zmian. Wyniki lokalne przed commitem kodu, metadane b3e69f8. Asystent ponownie przeliczył przekazane CSV i sprawdził zmiany kodu na GitHub. Liczby Passed testów jednostkowych i osobne wyniki ręcznej symulacji nie zostały przekazane. Nie przeprowadzono kompilacji przez asystenta.

HasValidCyclicDisplacements normalizuje fazy do okresu L+BladeWidth w tickach, usuwa powtórzenia i sprawdza cykliczne odstępy. CalculateOptimalKnifePosition w STD odrzuca zbyt duże odstępy i próbuje kolejnej liczby pakietów przed wyborem noża; przy wyczerpaniu prób zgłasza wyjątek. TryOptimizePasses odrzuca połączenia naruszające Dmax, GenerateProductionSteps sprawdza fazy pełnego kompletu pakietów (pierwszy detal, STD/SER, także bez optymalizacji). MainWindow.RunSimulationButton_Click odrzuca brak pełnego okresu lub błędy trzech walidatorów przed wyświetleniem receptury. Nie zmieniono formatu PLC. Kontrola dotyczy stanu ustalonego; rozruch i wygaszanie nie są objęte tym dowodem. Bezpośredni odbiorcy ProductionLogic nadal muszą walidować końcowy okres. Nie wdrażamy ogólnej heurystyki naprawy przez przesuwanie/dzielenie pakietów SER: przy braku poprawnego planu zgłaszamy wyjątek, nie dowód niewykonalności. W P4/P5 ponownie sprawdzić Dmax dla nowych układów.

P1: pomiar istniejących masek bez zmiany planowania. P2: pomiar bazowy z metrykami przestrzennymi i wizualizacja. Szczegóły TOOL_LOAD.

P1 i P2 zakończone funkcjonalnie, kod [5367852](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/5367852a2e3bff733d7cf814fef88ca271e5e52d). P1: Core/ToolLoadAnalyzer.cs, CycleLoad, PeriodLoad; 8 Passed zgłoszone przez użytkownika. P2: zakładka Obciążenie narzędzia, UI/ToolLoadVisualizerControl, ToolLoadStepControl, RangeGaugeControl, osobne przewijane panele z GridSplitter, numeracja i indywidualne momenty, czerwony STD, zielony SER, niebieski środek nacisku, wskaźniki i wykresy. Użytkownik zaakceptował wizualizację. RunBaseline rozszerzono do schema 3; 109/109 STD i 109/109 SER OK, 488/1124 taktów, maksymalny przesuw 889/508 mm. Asystent odczytał CSV, niezależnie przeliczył RMS z masek (218/218 zgodnych) i sprawdził commit kodu; nie uruchamiał kompilacji. Metadane raportów wskazują 97356ef z lokalnymi zmianami przed pushem.

Decyzja użytkownika 2026-12-10: zmiana kolejności. STD bez seratacji pozostaje bazą, bez optymalizacji na tym etapie. Najpierw konfigurowalny układ modułów, następnie generator dla różnych układów, porównanie sześciu układów, wybór i dopiero optymalizacja SER. Konfiguracja 6 (STD–SER–SER–STD) pierwszym kandydatem, nie zatwierdzonym optimum. Dominująca seratacja: 11948 z 15655 aktywacji (76,32%). Ciągłe SER 8..23 pozwala zachować obecny przeplot; STD 0..7 i 24..31 wymaga uwzględnienia fizycznych przerw. Nie wolno traktować listy 16 dostępnych indeksów jak 16 kolejnych pozycji o skoku 33,3 mm. Zachować fizyczne bity PLC.

P3/P4: wspólny typ/mapowanie modułów w MachineConfig, domyślnie układ 1, bez SER wszystkie 32 STD; zachować zgodność dotychczasowego JSON. Zmienić GetSerrationZoneMask na IsSerrationPunch per fizyczny indeks; ProductionValidator już korzysta z IsSerrationPunch i GetPhysicalPunchPosition, ToolLoadAnalyzer analogicznie. StepVisualizerControl ma dwa bezpośrednie sprawdzenia i < SerrationMaxPunches do zastąpienia. W ProductionLogic zakresy min/max są założone w GenerateProductionSteps, FindPassConnections, GeneratePassPlacements, CalculatePassesForChunk, CreatePass, GetEffectiveMaxPunches i CalculateOptimalKnifePosition. P4: zachować działające ścieżki STD i układu 1; dla nieciągłych stref enumerować legalne fizyczne ciągi o kroku A dla przeplotu A/B, a nie kompresować indeksy; każda pozycja musi mieć wymagany typ. Pojemność wynika z najdłuższego legalnego ciągu dla danego skoku, nie samej liczby stempli. Rozważyć prostą procedurę wyboru/rozbijania pakietów lub kandydatów z istniejącej geometrii bez solvera. Nóż i cykliczny Dmax sprawdzić na pełnym okresie; porównać regresję maska/faza/CUT dla bazowych trybów. Eksperymentalnych solverów nie przebudowywać, zabezpieczyć przed uruchamianiem dla niewspieranych układów. W P3 nie udostępniać produkcyjnie układu, którego generator jeszcze nie obsługuje.

Aktualizacja P5A–D: deterministyczna optymalizacja momentu, faz i budżetu K przed wyborem układu (szczegóły poniżej). Ocena kandydata po grupowaniu faz i pełnej kontroli geometrii; nie wymagać dowodu minimum, nie wprowadzać nowych solverów.

## Stan po P3

P3 zakończony 2026-12-11 w [18a0df5](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/18a0df5628431680813dcd057456435372406cfa). MachineConfig.ToolLayout (SerrationModuleLayout, wartości 1–6, domyślnie 1) i IsSerrationPunch rozpoznają fizyczne moduły; GetPunchIndices(bool) i GetSerrationZoneMask udostępniają indeksy i maskę. ProductionLogic deleguje maskę, StepVisualizerControl używa IsSerrationPunch w obu miejscach. GetPhysicalPunchPosition, ProductionValidator i ToolLoadAnalyzer korzystają ze wspólnej klasyfikacji. Bez SER nadal 32 STD; w układzie 1 zachowano starszy SerrationMaxPunches. Dla układów 2–6 generator ma tymczasową blokadę w konstruktorze. OptimizationBenchmark.Run, RunArcCover i RunFixedPhaseComparison mają niezależną blokadę eksperymentów; RunBaseline pozostaje ścieżką aktywną. Użytkownik potwierdził 8/8 MachineConfigTests i zmianę WPF. Nie uruchamiano kompilacji przez asystenta. Regresja P2/P3: porównano rzeczywiste CSV, 109+109 OK, 1612/1612 identycznych masek, 46/47 kolumn identycznych w każdym wierszu, jedyne różnice w PlanningMs. Nowe układy nie są jeszcze obsługiwane przez generator.

P4 do rozpoczęcia: niezależna analiza matematyczna i implementacyjna przed zmianami C#. Priorytet układ 6 (STD–SER–SER–STD), następnie wspólne rozwiązanie dla pozostałych. Nie zakładać, że dzielenie na ciągłe strefy jest najlepsze; rozważyć fizyczne ciągi arytmetyczne, maski przesuwane bitowo, rozkład na klasy reszt, pakiety nieciągłe i deterministyczne przeszukiwanie ograniczone geometrią. W tickach uwzględnić fazy operacji STD/SER i sąsiednich detali modulo L+BladeWidth; nie mylić fazy z fizycznym przesuwem. Sprawdzić ograniczenia pełnego okresu, synchronizację noża, przypisania bez duplikatów i konfliktów. Ocenić złożoność i ryzyko, zachować ścieżkę STD bez SER i układ 1 jako regresję. Bez nowych solverów ogólnego przeznaczenia; dowód minimum K nie jest wymagany. Najpierw legalny generator i pomiary P5, później P7 optymalizacja mechaniczna.

Audyt P4.0: zweryfikować faktyczne równania CalculateMachineDelta, FindRationalRatio, CreatePass, GetEffectiveMaxPunches, CalculatePassesForChunk, GeneratePassPlacements, FindPassConnections, SelectBestConnections, TryOptimizePasses, CalculateOptimalKnifePosition i GenerateProductionSteps. Dla układu 6 nie traktować indeksów 7 i 24 jako sąsiednich. Dla skoku fizycznego p i podziałki h = p*A/B (po redukcji) sprawdzić klasy przeplotu modulo B oraz dostępne maski o kroku A; przy nieciągłych pakietach rozważyć pokrywanie niekolejnych operacji bez zmiany ich współrzędnych. Osobno zbadać koszt prostego rozwiązania przez ciągłe bloki i koszt efektywniejszego rozwiązania; nie zakładać poprawy bez prototypu. Zobacz PROMPTS P4.0.

## Decyzja po P4.0

P4.0 zakończony 2026-12-11. Użytkownik zaakceptował kierunek V3: deterministyczny generator pakietów według faz okresu, bez solverów. Raport Mostostal_P4_0_raport(1).md i archiwum Mostostal_P4_0_prototyp_i_wyniki(1).zip dostarczone w rozmowie. Niezależnie ponownie uruchomiono p4_prototype.py oraz p4_kontrole.py: 2834/2834 wyników, 1308/1308 kontroli i 13/13 prób granicznych zgodnych z archiwum po pominięciu PythonMs. Wyniki i opis matematyczny utrwalono w [P4_0.md](P4_0.md). Nie wykonano kompilacji C# ani pomiarów mechanicznych; pliki źródłowe prototypu i surowe CSV pozostają w archiwum użytkownika. Nie zmieniono kodu produkcyjnego.

V3: u=h+x_i, faza=positiveModulo(u,T), q=(u-faza)/T. Zachować wszystkie legalne alternatywy bitu dla operacji; wybór jednej operacji tylko raz, w tym przy aliasowaniu. Katalog pełny, wybór zachłanny heurystyczny. Przy nominalnej geometrii Q<=319, nie jest to liczba harmonogramów. Gotowy okres od taktu po cięciu do taktu z cięciem, monotoniczne Delta i cykliczny pierwszy przesuw. Szczegóły P4_0. P4.1a: przenieść blokadę z konstruktora ProductionLogic na CalculateOptimalKnifePosition i GenerateProductionSteps; nowy Core/PhasePackagePlanner.cs, katalog (ID, fizyczny indeks, faza, przesunięcie okresu) z BuildRequiredOperations i MachineConfig. P4.1b: zachłanne pokrycie operacji, deterministyczne remisy. P4.1c: nóż, naprawa luk Dmax i gotowy okres; niezależna walidacja. P4.1d: odtworzyć obie reguły przypisania z prototypu, bez nowych wag. P4.1e: benchmark C# przed integracją WPF. P4.1f: integracja gotowego okresu z WPF/PLC, osobna rekonstrukcja skończonej partii i rozruchu, kontrola danych startowych. P4.2: pozostałe układy (także układ 1 w porównawczej ścieżce V3); P4.3: pełna regresja starej ścieżki STD/układu 1. Nie zastępować działającego generatora domyślnego na tym etapie.

## Implementacja V3 po P4.1

P4.1a–e zakończone 2026-12-12, kod [7e86fd6](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/7e86fd6448008e9853142e3f19a6edc3b52b8eb3). Core/PhasePackagePlanner.cs: PhaseAssignment, PhaseBalanceMode (None/Force/Joint), katalog rzeczywistych przypisań, zachłanne pokrycie, wymuszenie fazy noża w razie potrzeby, naprawa cyklicznych luk, dwa przebiegi lokalnego balansu, gotowy okres z monotoniczną Delta, CUT na końcu i trzy walidacje ProductionValidator. Blokada starego generatora przeniesiona z konstruktora na wejścia planowania. RunBaseline obsługuje opcjonalny phaseBalanceMode, zachowuje 47 kolumn schema 3; StandardChunks puste dla V3. Testy PhasePackagePlannerTests 10/10 Passed zgłoszone przez użytkownika. Benchmark Release układu 6: 327/327 OK, 3216/3216 masek wraz z fazami, przesuwami, nożem i CUT zgodnych z niezależnym ponownym uruchomieniem Python (None 0 przebiegów, Force/Joint 2). Zweryfikowano geometrię i metryki z masek. Nie uruchomiono .NET przez asystenta. WPF, PLC, rozruch i stara ścieżka pozostają bez zmian. Regresja 109+109 starego generatora po P4 jeszcze do wykonania.

P4.1f zakończony funkcjonalnie 2026-12-12, kod [58ec345](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/58ec34505255feb87c028beae3f10e22e3930ef6). Użytkownik potwierdził WPF i 0 błędów skanera. MainWindow: V3 dla SER w układzie 6, None/Force/Joint (Force domyślny porównawczo), STD i układ 1 pozostają na starym generatorze. GeneratePeriod jest źródłem okresu V3; wspólne RenderLoopSequence dla obu ścieżek. ExpandPeriod odtwarza maski skończonej partii z faz i fizycznych pozycji stempli (dT+h+x_i), dynamicznie dobiera ujemne indeksy odcinków rozruchowych do noża, zaczyna od zsynchronizowanego taktu z CUT i przesuwem 0; StepVisualizerControl rysuje je pomarańczowo. STD także używa ExpandPeriod do kaskady; terminal STD pozostaje na dawnych allSteps. Użytkownik zaakceptował tę wizualizację bez osobnego cięcia przygotowawczego. Kaskada to podgląd, nie kompletna receptura skończonej partii: pierwsza ramka z CUT i stemplem jest taktem symulacyjnym, nie dodatkowym poleceniem PLC; wygaszanie, kompletność wszystkich cięć i przejściowe posuwy nie są niezależnie kwalifikowane. Statystyki i tabela pętli dotyczą wyłącznie okresu ustalonego. Skaner RunLegacyFuzzTestButton_Click działa przez Task.Run, dobiera generator jak WPF, pobiera marginesy, typ, zakres noża, SER i balans z formularza, waliduje geometrię, posuwy, nóż i ostatni CUT. 2201 długości całkowitych 300–2500 mm × 9 podziałek 11,1–99,9 mm = 19809 przypadków, 0 błędów zgłoszone przez użytkownika po poleceniu uruchomienia Release/SER/6/Force; dokładne marginesy, typ, konfiguracja i czas nie zostały przesłane w raporcie. To nie jest niezależnie odtworzony benchmark ani test wszystkich trybów/układów. Asystent sprawdził kod i HEAD, nie kompilował. P4.3 regresja 109+109 starej ścieżki nadal do wykonania.

Kontrakt PLC uzgodniony 2026-12-12: przed uruchomieniem zgeneralizowanej pętli materiał jest przeprowadzony do noża, PLC samodzielnie wykonuje jednorazowe cięcie przygotowawcze. Nie jest ono częścią okresu ani osobnym krokiem wizualizacji. Pętla od kroku po cięciu do kroku z cięciem, pierwszy i każdy kolejny posuw dodatni, suma L+BladeWidth, dokładnie jedno cięcie na końcu. Pierwsze i kolejne wykonania identyczne; StartupDisplacement zachowany dla kompatybilności, równy StandardDisplacement, kolumna startowa usunięta z WPF. Zakaz samodzielnego cięcia i pustych taktów dotyczy okresu produkcyjnego, nie osobnej procedury przygotowawczej PLC. Materiał rozruchowy nie jest produktem pełnowartościowym. Sterownik i projekt nadrzędny nie były kwalifikowane.

Decyzja użytkownika 2026-12-12: moment mimośrodowy nadrzędnym kryterium mechanicznym, równomierność siły uzupełniająca, K ograniczeniem ekonomicznym. Maksymalny |M| i RMS M badać oddzielnie; nie uzgadniano jeszcze ostatecznej hierarchii tych dwóch miar ani limitów mechanicznych. Nie mylić M z mimośrodem C=M/F. None/Force/Joint są referencjami, nie docelowym optimum. P4.2 udostępnić i zweryfikować V3 dla sześciu układów, w tym 1 w odrębnej ścieżce porównawczej; P4.3 regresja. P5A minimalizacja momentu przy stałych fazach/K (np. leksykograficzne deltaH, deltaB; badać także szczyty), P5B zmiana zestawu faz przy stałym K, P5C nowe fazy i grupowe przenoszenie operacji z budżetem dodatkowych taktów, P5D porównanie sześciu konfiguracji i fronty Pareto K/MaxAbsMoment/RmsMoment/CV, P6 wybór układu, P7 dalsze strojenie, P8 kwalifikacja. Zachować wspólną bazę K0 starego układu 1, jawnie raportować także K startowe V3 na układ. Budżety K0, K0+1,+2,+3 oraz +floor(10/20/30% K0) to próby, nie limity produkcyjne. Przy dodawaniu faz nie oceniać samego spadku RMS wskutek zwiększenia mianownika K: raportować też H=sum(M²), maksimum, czas i CV. Bez nowych solverów, nie zmieniać STD. Optymalizacja mechaniczna przed wyborem fizycznego układu, zastępuje wcześniejszą kolejność P5–P7.

---

## Odbiór P4.2–P4.3 — 2026-12-12

P4.2–P4.3 zakończone 2026-12-12, kod [90eaf55](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/90eaf55ec3efe913f27d32517930a2d19902b9d5). Bez zmian rdzenia PhasePackagePlanner, ProductionLogic, ProductionValidator i OptimizationBenchmark. WPF: Generator SER Auto (STD i SER/1 legacy, SER/2–6 V3) lub V3 (SER/1–6, STD nadal legacy). ShouldUsePhasePackagePlanner wspólna dla wizualizacji i skanera; ToolLayout z JSON, Force nadal domyślny porównawczo, blokady Experimental bez zmian. Użytkownik potwierdził WPF i skaner po próbach P4.2, bez osobnych logów per układ/tryb. Release: 1962/1962 OK, 20721/20721 masek i uporządkowanych faz, przesuwów, CUT i pozycji noża identycznych z ponownie uruchomionym p4_prototype.py (None sweeps=0, Force 2, Joint 2). Wszystkie okresy przeszły verify(); zgodność RMS/CV/max moment/mean i max mimośrodu z tolerancją numeryczną do 9,1e-13. Regresja P4.3: 218/218 OK, 1612/1612 masek zgodnych z P3; 46/47 kolumn identycznych w każdym wierszu, różni się tylko PlanningMs. Surowe raporty poza repozytorium. Nie kwalifikowano PLC, fizycznej prasy ani stanów przejściowych. Następny etap P5A: minimalizacja momentu przy stałych fazach/K; None, Force, Joint zachować jako referencje. Nie wybierać fizycznego układu przed P5D/P6.

P5A zacząć od analizy lokalnego celu leksykograficznego (deltaH, deltaB), pozostawiając referencje i zestaw faz bez zmian. Maksimum |M| oceniać osobno; hierarchia maksimum i RMS nieuzgodniona. Zachować deterministyczność i niepustość faz.

# Archiwum ścieżki M — stan bazowy f9b53c9

Poniższy zapis jest zachowany dla odtwarzalności. Dawne cele, następne etapy, polecenia i statusy odnoszą się wyłącznie do zamrożonej ścieżki M; nie obowiązują w ścieżce P. Historyczne oznaczenia P0/P1 w raportach M oznaczają odpowiednio dopuszczalność i dowód minimum, nie etapy P0/P1 nowej ścieżki.

# Model i algorytmy optymalizacji

Stan: M4B.2, 2026-12-10 (M3A.1 zamknięty analitycznie; ostatnia zmiana produkcyjna M3A.2). Model matematyczny z M0 pozostaje bez zmian. Wymagania technologiczne: [MACHINE.md](MACHINE.md). Poniższy model docelowy zawiera warunki, których kod jeszcze nie implementuje.

## 1. Kryterium obowiązkowe i cele opcjonalne

- P0: harmonogram musi być dopuszczalny technologicznie.
- P1: minimalna liczba taktów z dowodem optimum. Czas produkcji jednego detalu w stanie ustalonym to `liczba taktów * CycleTimeSeconds`.
- P2 (zatwierdzony M4A.1): minimalizacja B=Σ(STD_i+SER_i)², czyli wariancji łącznej liczby aktywnych stempli przy stałym N i K.
- P3 (drugorzędny, odłożony): symetria sił względem środka prasy.

Balans jest opcjonalny; P2 jest głównym celem, P3 nie jest obecnie optymalizowany. Nie maksymalizujemy minimum jako osobnego celu; małe takty raportujemy diagnostycznie. Nie wolno pogorszyć P0 ani P1 dla poprawy balansu. Nie analizujemy zużycia poszczególnych stempli. Próg 8 stempli nie ma podstawy technologicznej. Dowód globalnej optymalności balansu nie jest wymagany.

## 2. Współrzędne i powtarzalny okres

Stosujemy `PositionMath` z `Scale = 100` (1 tick = 0,01 mm). Przeliczenie współrzędnych na ticki odrzuca wartości poza siatką z uwzględnieniem wyłącznie tolerancji numerycznej konwersji, nie tolerancji wykonania.

Od M1C geometria STD/SER w `ProductionLogic` jest liczona całkowitoliczbowo, z zachowaniem publicznych list współrzędnych w mm. Generator kandydatów nadal konwertuje je przez `ToTicks()`. Faza SER jest wyznaczana jako `PositiveModulo(-ToTicks(SerrationToolOffsetX), ToTicks(SerrationPitch))`; krawędzie oczka sprawdza się bez dzielenia szerokości przez dwa. Nie zmieniono modelu solverów ani walidatora. Benchmark fazowy bez balansu potwierdził zgodność liczby operacji i taktów z referencją M0 (109/109); nie jest to dowód dopuszczalności konkretnych planów względem jeszcze nieegzekwowanego Dmax.

Niech `T` oznacza okres w tickach (`L + BladeWidth`), a `x_o` współrzędną wymaganej operacji na detalu. Dla fizycznej pozycji narzędzia `p_i`:

```
rawDelta = x_o + p_i
phase = positiveModulo(rawDelta, T)
cycleOffset = (rawDelta - phase) / T
```

Generator enumeruje każdą parę operacja–zgodne narzędzie i grupuje ją według fazy. Operacje z różnych detali mogą występować w tej samej fazie. Wymaganie dotyczące cięcia: `(phase - knife + halfBlade) mod T = 0`, przy `ShearMin <= knife <= ShearMax`. Najniższa dopuszczalna pozycja dla fazy to `ShearMin + positiveModulo(phase + halfBlade - ShearMin, T)`, o ile nie przekracza `ShearMax`.

## 3. Docelowy model dokładny

Zmienne: aktywność fazy, wybór przypisania operacji do stempla w fazie oraz decyzja o cięciu w fazie.

Warunki:

- Każda wymagana operacja ma dokładnie jedno wybrane przypisanie.
- Każdy stempel jest używany najwyżej raz w fazie i tylko do właściwego rodzaju operacji.
- Wybrane przypisanie wymaga aktywnej fazy; każda aktywna faza wymaga co najmniej jednego przypisania.
- Dokładnie jedna aktywna faza zawiera cięcie możliwe przy stałej pozycji gilotyny. Cięcie bez stempla niedopuszczalne.
- Dla uporządkowanych rosnąco faz `f_0 ... f_(k-1)` wszystkie różnice kolejnych faz są dodatnie i nie przekraczają `Dmax`. Różnica cykliczna `T + f_0 - f_(k-1)` również musi spełniać ten warunek. Przy jednej fazie różnica wynosi T.
- Suma cyklicznych przesuwów wynosi T. `Dmax` pochodzi z `MachineConfig.MaxDisplacement` (dodano w M1B; domyślnie 900 mm). Od M1D walidator egzekwuje warunek dla każdego przesuwu; dodatniość limitu sprawdza lokalnie, reprezentowalność przez `PositionMath.ToTicks()`. Od M1E ograniczenie jest egzekwowane w pełnym modelu referencyjnym; od M1F również w modelu fazowym, przez wspólną metodę. Nie zmieniać ogólnej polityki `MachineConfig.Load()` bez osobnej decyzji.

Cel: minimalizować `k`, liczbę aktywnych faz. Po uzyskaniu optimum można ograniczyć `k` do tej wartości i poprawić kryteria miękkie w dostępnym budżecie czasu. Wyjściowa pętla jest rotowana do postaci kończącej się cięciem. Po rotacji trzeba zachować przesuwy lub obliczyć je na rozwiniętej osi, a nie odejmować bezpośrednio nieuporządkowanych faz modulo.

### Dolna granica

Niech `n_STD`, `n_SER` oznaczają liczby operacji, a `c_STD`, `c_SER` pojemności odpowiednich stref. Pomijamy składnik danej strefy, gdy nie ma operacji tego rodzaju. Przy braku dostępnych narzędzi do wymaganej operacji przypadek jest niedopuszczalny.

```
LB = max(ceil(n_STD / c_STD),
         ceil(n_SER / c_SER),
         ceil((n_STD + n_SER) / MaxPunches),
         ceil(T / Dmax),
         1)
```

Granica nie jest automatycznie osiągalna: geometria przypisań, synchronizacja cięcia i przesuwy mogą wymagać większej liczby taktów. Znalezienie poprawnego harmonogramu osiągającego udowodnioną LB stanowi dowód optimum, nawet bez statusu `Optimal` solvera.

### Wzmocnienie granicy w M1E

Zbudować graf operacji, łącząc operacje dostępne w jednej fazie. Każdy niepusty takt należy do dokładnie jednej składowej spójności; zatem można sumować maksimum granic pojemności STD, SER i wszystkich stempli dla poszczególnych składowych. Wynik połączyć przez max z ceil(T/Dmax). Implementacja korzysta z istniejącego BuildOperationComponents. To dolna granica, nie gwarancja osiągalności. W STD cztery wcześniej nierozstrzygnięte przypadki uzyskały dowód (1492,5 mm i 2500 mm, podziałka 11,1, P/T); benchmarki nie zmieniły liczby taktów.

### Modelowanie maksymalnego przesuwu wdrożone w M1E

Dla `T > Dmax`, każda aktywna faza musi mieć co najmniej jedną inną aktywną fazę w kierunku podawania w otwarto-domkniętym cyklicznym przedziale `(f, f + Dmax]`. Gdy `T <= Dmax`, pojedyncza faza jest dopuszczalna z punktu widzenia przesuwu. Warunek lokalnego następcy jest równoważny ograniczeniu kolejnych odstępów na okręgu, jeżeli fazy są unikalne, wybrano co najmniej jedną i odległości liczy się cyklicznie. Alternatywa: model pokrycia okien. Zweryfikować równoważność oraz wydajność testami małych instancji, zwłaszcza dla przejścia przez zero. W M1E zastosowano klauzule AddBoolOr z negacją bieżącej fazy i dodatnimi literałami wszystkich dopuszczalnych następników. Brak następników wymusza nieaktywność fazy. Testy wymuszonych faz potwierdzono dla obu kierunków przekroczenia o jeden tick.

## Walidacja P0 po M1D

`ProductionValidator` kontroluje przesuwy (w tym cykliczny Dmax), maski PLC, niepuste takty, liczności operacji STD/SER oraz jedno zsynchronizowane cięcie w stałej pozycji gilotyny. Zakaz samodzielnego cięcia jest egzekwowany przez ValidatePeriod; pełna walidacja nadal wymaga wszystkich trzech istniejących metod. Wymagane operacje pochodzą z BuildRequiredOperations, dlatego niezależne oczekiwania testowe i regresje geometrii są niezbędne. Walidacja nie dowodzi optimum i nie zastępuje ograniczeń modelu. Wynik testów 22/22 Passed oraz WPF i benchmark OK zgłosił użytkownik; brak szczegółowego CSV M1D.

## 4. Aktualne algorytmy

| Algorytm | Stan i ograniczenia |
|---|---|
| `ProductionLogic` legacy | Pakiety, przeploty z wykryciem stosunku wymiernego, szukanie gilotyny przez zwiększanie liczby pakietów, globalne sortowanie i łączenie masek. Heurystyka, bez ogólnego dowodu optimum. |
| `TryOptimizePasses` | Przesuwanie całych pakietów w strefach i kojarzenie STD–SER o wspólnej fazie; zachowuje poprawę tylko po określonych kontrolach. Nie przeszukuje wszystkich harmonogramów. |
| `CycleCandidateGenerator` | Enumeracja faz i przypisań z zachowaniem typów narzędzi. Nie rozstrzyga dopuszczalności pełnego harmonogramu. |
| `CpSatReferenceOptimizer.Optimize` | Model boolowski faz, cięcia i przypisań, dokładnie jedno przypisanie każdej operacji. Cykliczny Dmax i wzmocniona granica komponentów od M1E. Domyślnie 10 s na solve; od M1F maxCycleSeconds konfiguruje pierwszy solve (także bez limitu), drugi etap opcjonalny (balance: false). |
| `CpSatPhaseOptimizer` | Model pokrycia, cięcia i cyklicznego Dmax; wspólna granica komponentów, K <= liczba operacji. Sprawdza brak konfliktów stempli, odtwarza przypisania przez skojarzenie i przydział pozostałych operacji. Waliduje rekonstrukcję przed dowodem P1; fallback do pełnego modelu w razie potrzeby. Limit pierwszego solve domyślnie 1,5 s, budżet balansu 1,8 s, fallback 10 s lub tryb unlimited. |
| `FixedPhaseBalancer` | Zmienia przypisania, zachowuje wszystkie fazy, liczbę taktów i fazę cięcia. Może udowodnić optimum dla ustalonych faz. Sprawdzić `FixedPhaseBalanceOptimal`. |
| `CpSatReferenceOptimizer.RefineBalance` | Zmienia fazy i przypisania przy ustalonej minimalnej liczbie taktów, z ograniczeniem pogorszenia funkcji balansu. Od M1E wspólny Dmax oraz kontrola poprawności wejścia przed wcześniejszym zwrotem. |

Aktualna funkcja balansu to `(MaxPunches + 1) * suma kar za małe samodzielne pakiety + rozpiętość STD + rozpiętość SER`. Progi wynoszą połowę pojemności strefy zaokrągloną w górę. Rozpiętości liczone są tylko dla niezerowych pakietów danej strefy. Wynik nie mierzy wprost sił, ich momentów ani zużycia poszczególnych narzędzi. Zachować funkcję jako historyczny punkt odniesienia, nie jako docelowy wymóg.

## 5. Krytyczna uwaga o uproszczonym modelu faz

Samo pokrycie wszystkich operacji przez aktywne fazy nie gwarantuje, że każda aktywna faza otrzyma odrębną operację. Kod sprzed M1F przypisywał operacje zachłannie i pomijał fazy, które pozostawały puste. Przy samym pokryciu i minimalizacji liczby faz pewne redundantne fazy mogą być usunięte. Po wprowadzeniu limitu przesuwu nie wolno tego robić bez sprawdzenia wszystkich warunków: faza może być potrzebna do ograniczenia odstępu, mimo że nie jest potrzebna do pokrycia operacji.

Dla wybranego zbioru faz, przy potwierdzonym braku konfliktów fizycznego stempla w fazie, dopuszczalność przypisań z niepustymi fazami można sprawdzić przez skojarzenie dwudzielne: każda faza otrzymuje różną reprezentatywną operację, a każda pozostała operacja jest przypisywana do jednej dostępnej fazy. Wymagane są zarówno pokrycie wszystkich operacji, jak i skojarzenie nasycające wszystkie aktywne fazy. Nie wystarczy zachłanne usuwanie pustych faz. Jeżeli konflikty stempli są możliwe, należy uwzględnić je w pełnym modelu przypisań.

Model referencyjny, również w `RefineBalance`, musi otrzymać identyczne twarde ograniczenia przesuwów. Balancer ustalonych faz nie zmienia odległości, ale jego wejście i wynik muszą być prawidłowe.

## 6. Możliwości przyspieszenia modelu

Badamy strukturę problemu i możliwość wyspecjalizowanego algorytmu dokładnego. CP-SAT pozostaje punktem odniesienia, nie wymogiem produkcyjnym. Propozycje do oceny:

- Analiza struktury arytmetycznej faz, podziałki i okresu; grupy operacji o wspólnych możliwych fazach.
- Silniejsze udowodnione dolne granice, redukcje kandydatów zachowujące optimum, szybka heurystyka tylko jako dostawca górnej granicy.
- Dokładny algorytm branch and bound lub programowanie dynamiczne, jeżeli struktura problemu pozwoli na wystarczająco mały stan. Wykorzystanie masek bitowych i skojarzeń jako możliwych narzędzi.
- Rozkład na składowe nie może ignorować sprzężenia przez warunek cięcia i cykliczne ograniczenia przesuwów. Usunięcie zdominowanej fazy na podstawie samego pokrycia również nie musi zachowywać optimum.
- Porównanie z pełnym modelem referencyjnym na identycznych danych. Przed zastąpieniem solvera wymagany argument kompletności przestrzeni rozwiązań i poprawności wszystkich redukcji. Zgodność benchmarków sama nie jest dowodem.

Nie przesądzamy, czy istnieje szybki algorytm o złożoności wielomianowej ani czy nowy algorytm okaże się szybszy od CP-SAT.

## 7. Opcjonalne równoważenie po uzyskaniu optimum

STD i SER generują porównywalne siły. Propozycje wskaźników do porównania, nie wymagania technologiczne:

- `load_j = STD_j + SER_j` — przybliżenie obciążenia taktu.
- Rozpiętość całkowitej liczby stempli `max(load) - min(load)`; wariant: maksymalizacja najmniejszego obciążenia albo suma kwadratów odchyleń od średniej.
- `abs(sum(X_i))` po aktywnych stemplach — przybliżenie niezrównoważonego momentu sił przy założeniu równych sił. Symetria i fizyczna bliskość środka to różne kryteria; do rozważenia także `sum(abs(X_i))`. To wskaźniki zastępcze, nie obliczenia rzeczywistych naprężeń.
- Nie wprowadzać twardej dolnej liczby stempli w takcie. Nie optymalizować zużycia narzędzi.
- W pierwszej kolejności badać tanią optymalizację przy ustalonych fazach. Globalne równoważenie jest opcjonalne i nie powinno zużywać budżetu koniecznego do udowodnienia minimum taktów.

## 8. Interpretacja wyników i dowód

`Feasible` oznacza rozwiązanie modelu, a nie potwierdzenie prawidłowości procesu. Niezależna walidacja technologiczna jest obowiązkowa. W M0 `CycleCountOptimal` dotyczy modelu, który nie uwzględnia jeszcze `Dmax`. Docelowo oznacza dowód minimalnej liczby taktów dla kompletnych wymagań, uzyskany z wyniku solvera lub osiągnięcia udowodnionej granicy przez poprawny plan. `FixedPhaseBalanceOptimal` nie jest dowodem globalnego optimum balansu. Obecne `OptimizationStatus.Optimal` łączy dowody liczby taktów i balansu; od M1G raport rozdziela P0OK i P1OK, niezależnie od BalanceOptimal oraz unlimited.

Wersja produkcyjna wymaga poprawnego harmonogramu i dowodu P1. Jeżeli limit obliczeń zostanie osiągnięty bez dowodu, nie wolno przedstawiać wyniku jako optimum ani automatycznie dopuszczać go do produkcji. Dokładna polityka komunikatu, ewentualnego dalszego obliczania i anulowania pozostaje do uzgodnienia przed integracją. Cel ok. 2 s jest celem wydajności, nie bezwzględnym timeoutem pozwalającym pominąć dowód.

## 9. Algorytm przedziałowy i dowód minimum w pełnym modelu

### Dwa porządki faz

Dla jednej operacji, pierwszego zgodnego narzędzia i `m` kolejnych pozycji w strefie dopuszczalne fazy mają postać `(a + j·s) mod T` dla `0 ≤ j < m`. Wartość `a` zawiera fizyczny offset, a `s` oznacza skok **narzędzi**. Wymagane są dodatnie `T` i `s`, wspólny skok oraz spójne zakresy indeksów w strefach. Dla każdej operacji zweryfikować równość zbioru faz z `CycleCandidateGenerator` oraz zachować wszystkie możliwe przypisania fizyczne.

1. Wyliczyć `g = NWD(T, s)`, `N = T/g` i klasę reszty `r = a mod g`. Stosować dodatnią resztę.
2. Dla `N > 1` wyliczyć odwrotność modularną `u` liczby `s/g` modulo `N`. Istnieje, gdyż `NWD(s/g, N) = 1`.
3. Fazę fizyczną `f` przeliczyć na indeks `q = (((f − r)/g)·u) mod N`. Powrót do osi fizycznej daje `f = (r + q·s) mod T`. Kolejny stempel zwiększa indeks o jeden. Używać kontrolowanej arytmetyki całkowitej.
4. Operacja zajmuje na okręgu `min(m, N)` kolejnych punktów, wliczając początek. Dla `N = 1` istnieje tylko indeks 0. Jeśli `m ≥ N`, powtórzone fazy scalić do celów pokrycia, zachowując alternatywy stempli do przypisania dokładnie jednej operacji.

Przykład w tickach dla `T = 99 900` i `s = 3330` daje `N = 30`. Dla `T = 100 000` ten sam skok daje `g = 10` i `N = 10 000`. Przeskok o jeden indeks na okręgu nie określa następnego fizycznego taktu. Po odtworzeniu faz zawsze sortować je w rosnącym porządku fizycznym i kontrolować przerwę przez zero.

### Co rozwiązuje sam algorytm

W problemie uproszczonym wymagamy pokrycia każdej operacji i obecności fazy dopuszczającej cięcie. Pomijamy `Dmax` i na tym etapie nie wymuszamy odrębnej operacji dla każdej wybranej fazy. Każdy plan spełniający P0 spełnia również te słabsze warunki. Dlatego dokładne minimum uproszczonego problemu jest **dolną granicą** dla pełnego modelu.

- **Bez wymuszenia cięcia w grupie.** Wybrać dowolny wymagany łuk, rozważyć każdy jego punkt jako ustalony i usunąć wszystkie trafione łuki. Każde pokrycie zawiera któryś z tych punktów. Po rozcięciu okręgu w ustalonym punkcie pozostałe łuki są przedziałami liniowymi.
- **Na prostej.** Wybrać najwcześniejszy prawy koniec i usunąć trafione przedziały. W dowolnym optimum punkt trafiający przedział o tym końcu można przesunąć do jego prawego końca bez utraty trafienia pozostałych przedziałów zawierających ten punkt. Powtórzenie daje minimum.
- **Z wymuszeniem cięcia.** W roli punktu ustalonego sprawdzić każdą kandydacką fazę grupy pozwalającą na cięcie. Faza musi mieć dostępny stempel. Jeżeli grupa nie zawiera takiej fazy, nie może obsłużyć cięcia.
- **Złożenie.** Dla każdej grupy policzyć minimum `b_r` oraz minimum z cięciem `c_r`. Dolna granica z cięciem to `LB_arc = suma(b_r) + min(c_r − b_r)` po grupach z dopuszczalnym cięciem. Wystarczy jedna grupa z wyróżnionym cięciem. Pozostałe mogą zawierać fazy zdolne do cięcia przy wyłączonej gilotynie. Brak jakiejkolwiek fazy cięcia dowodzi niewykonalności tylko przy kompletnej enumeracji kandydatów i poprawnych danych.

### Kiedy wolno zakończyć optymalizację

Przyjąć `LB_full = max(LB, LB_arc)`, jeśli obie granice są udowodnione dla tych samych wymagań. Nie dodawać ich do siebie. Dla planu z `K` taktami sprawdzić pełne pokrycie, skojarzenie lub pełny przydział, maski, cięcie, geometrię i wszystkie przesuwy.

| Wynik | Decyzja |
|---|---|
| P0 spełnione i `K = LB_full` | Minimum udowodnione, ponieważ żaden plan P0 nie ma mniej niż `LB_full` taktów. |
| P0 spełnione i `K > LB_full` | Plan jest górną granicą lub podpowiedzią. Do P1 brakuje dowodu. |
| Wybrany wariant łuków nie spełnia P0 | Zbadać inne warianty lub rozwiązać pełny model. Samo odrzucenie jednego pokrycia niczego nie dowodzi o wykonalności całego problemu. |
| Transformacja nie obsługuje przypadku | Pominąć tę granicę i wykorzystać poprawiony model referencyjny. |
| Przekroczony czas bez dowodu | Zachować diagnostykę. Wstrzymać akceptację produkcyjną. |

**Przykład.** Bez SER, dla `L = 895 mm`, `ML = MP = 420 mm`, `HolePitch = 33,3 mm`, obie operacje można pokryć jednym taktem. Jego przesuw cykliczny wyniósłby jednak 901 mm. Pełny model potrzebuje dwóch taktów. Dla marginesów po 440 mm pozostaje jedna operacja, która nie może obsłużyć dwóch niepustych taktów. Szczegóły podaje [zestaw regresji](BENCHMARKS.md).

### Uproszczony CP-SAT po wprowadzeniu limitu

W M1E do `CpSatReferenceOptimizer.Optimize` i `RefineBalance` dodano te same ograniczenia następnika z sekcji 3. Pełny model przypisań pozostaje drogą rozstrzygania przypadków, w których szybka ścieżka nie daje dowodu.

Od M1F w `CpSatPhaseOptimizer` po wyborze faz sprawdzane jest skojarzenie z sekcji 5. Przy braku skojarzenia uruchamiany jest pełny model. Alternatywa na przyszłość to kontynuacja wyszukiwania po dodaniu poprawnego ograniczenia. Przykładowo, jeżeli zbiór faz `S` ma tylko `|N(S)| < |S|` dostępnych różnych operacji w całym grafie wejściowym, każdy poprawny plan spełnia `suma(active[f] dla f w S) ≤ |N(S)|`. Każda wybrana faza zużywa co najmniej jedną odrębną operację. Nie stosować ograniczenia na podstawie samego niepowodzenia zachłannego przydziału. Samo skojarzenie nie wystarcza w razie konfliktów fizycznych stempli.

Algorytm zwracający jedynie minimum pokrycia nie może oznaczyć pełnego wyniku jako `CycleCountOptimal` bez sprawdzenia warunków powyżej. W `RefineBalance` nie wolno przenosić dowodu z błędnego wejścia. Po zmianie faz zweryfikować ponownie P0 i zachowanie K.
| M1D, [2bd32d5](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/2bd32d565ec5a644da81df2864d131b6ca8dab38) | Walidator egzekwuje Dmax, poprawne maski i niepuste takty; 22/22 Passed, WPF i benchmark OK wg użytkownika. | [M1E — pełny model referencyjny](PROMPTS.md#m1e). |


## Stan po M1E (historyczny)

Kod [af5713a](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/af5713a03608ac59a1f5216bd04f0e2388c7d7c5). Pełny model z kompletnymi kandydatami i allowCutOnly=false jest referencją dla P0/P1. Nie przyjmować dowodu dla ograniczonego podzbioru kandydatów jako dowodu globalnego. RefineBalance nie dowodzi od nowa minimum poprawnego wejścia; M1F musi zapewnić poprawną flagę CycleCountOptimal. Wyniki 12/12 testów i 218/218 minimów opisano w BENCHMARKS.md. Model fazowy nadal nie egzekwuje Dmax i może usuwać fazy przy zachłannej rekonstrukcji.


## Stan po M1F (historyczny)

Kod [b40249d](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/b40249d4cfe2915e352de0cc4b846ff4429189dd). Model fazowy jest relaksacją pełnego modelu bez zmiennych przypisań, z tym samym Dmax i granicą komponentów oraz warunkiem K <= liczba operacji. TryBuildCycles stosuje maksymalne skojarzenie faz i operacji przez ścieżki powiększające (Kuhn); następnie przypisuje resztę operacji. Przy braku konfliktów stempli w fazie nie ma nowych konfliktów podczas tego przydziału. Dla poprawnego planu o K taktach zachodzi K_R <= K_P <= K, gdzie K_R jest minimum relaksacji, a K_P minimum pełnego problemu. Zachowanie wszystkich wybranych faz i kontrola IsValidIncumbent pozwalają przenieść dowód optimum relaksacji na pełny problem; osiągnięcie udowodnionej dolnej granicy przez poprawny plan również wystarcza. Dowód dotyczy dostarczonego zbioru kandydatów; dla problemu produkcyjnego musi on być kompletny.

Fallback do pełnej referencji bez balansu przy Unknown, braku skojarzenia, błędnej rekonstrukcji lub braku dowodu P1. Nieudana próba nie stanowi dowodu niewykonalności. Infeasible relaksacji dowodzi niewykonalności pełnego problemu. Poprawny plan fazowy nie jest zastępowany gorszym K; sprzeczność Infeasible referencji z poprawnym planem jest wyjątkiem. ReferenceFallbackUsed rejestruje również próbę bez zastąpienia planu. Fallback może przekroczyć 2 s, wcześniejsze zwroty nie gwarantują opcjonalnego balansu. Nie implementowano dodatkowych ograniczeń Halla. Niezależna walidacja technologiczna pozostaje obowiązkowa. 218/218 P1, identyczne K względem M1E, 0 fallbacków, maksymalny TotalSeconds 0,449 s w badanym zestawie. Nie jest to gwarancja dla dowolnych konfiguracji.


## Stan po M1G (historyczny)

Kod [82efb9d](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/82efb9d5f56f630b48b1cb0a511548ad42fe2ba7). Solwery bez zmian względem M1F. Nowy wspólny raport P0/P1 (P1OK = P0OK && CycleCountOptimal) oddziela dowód minimum od balansu. Status Optimal nadal oznacza obydwa dowody wewnątrz OptimizationResult, Feasible może mieć udowodnione P1. Raport zawiera fizyczne fazy i cykliczne przesuwy, a TotalSeconds obejmuje walidację. 436/436 P0/P1, identyczne K w 218/218 par, 0 fallbacków. W 79/109 STD oraz 37/109 SER osiągnięto dotychczasową granicę komponentów/przesuwu; nie jest to pomiar skuteczności przyszłego algorytmu łukowego. M2A bada transformację z sekcji 9 i zgodność z generatorem, M2B dokładną granicę pokrycia z cięciem, M2C rekonstrukcję P0 i drogę awaryjną. Model fazowy pozostaje szybką sprawdzoną alternatywą. Nie traktować porządku modularnego jako kolejności przesuwów.


## Stan po M2A (historyczny)

Kod [0ecf57c](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/0ecf57c54164ec3f9a478559ef408772d9d06d7c). W `Optimization/Intervals/` istnieją trzy niezależne od CP-SAT klasy (namespace Core.Optimization):

- `ModularPhaseTransform`: dodatnie T i skok narzędzi s w tickach, NWD algorytmem Euklidesa, N=T/g, odwrotność modularna przez rozszerzony algorytm Euklidesa (dla N=1 indeks 0 i odwrotność 0). `GetResidue`, `ToIndex`, `ToPhase` implementują transformację z sekcji 9. Mnożenia w transformacji i obliczaniu odwrotności są kontrolowane przez checked; nie deklarujemy obsługi dowolnych skrajnych wartości long.
- `OperationArc`: operacja, klasa reszty, początkowy indeks, liczba unikalnych punktów, indeks pierwszego stempla, liczba fizycznych stempli i początkowa surowa delta. `GetIndices` wylicza unikalne indeksy modulo N, `ContainsIndex` sprawdza przynależność w O(1), `GetAssignments` odtwarza wszystkie fizyczne przypisania (PhaseTicks, OperationAssignment wraz z CycleOffset).
- `OperationArcGenerator`: wyznacza T z długości i rzazu, s z MachineConfig.Pitch (nie HolePitch ani SerrationPitch), wybiera zakres stempli jak CycleCandidateGenerator. Pierwszą pozycję pobiera z GetPhysicalPunchPosition, co obejmuje offset SER. Przy regularnym rozstawie kolejne pozycje różnią się o s. PointCount=min(PunchCount,N); powtórzone fazy nie usuwają alternatyw fizycznych. Dla L=993, T=99900 i s=3330, g=3330, N=30; 32 STD daje 30 punktów, 32 przypisania. Dla L=994, T=100000, g=10, N=10000, odwrotność 6997.

7/7 Passed wg użytkownika; sprawdzono 3 przypadki transformacji (w tym N=1), oraz pełną równość krotek faz/przypisań z dotychczasowym generatorem dla 4 przypadków STD/SER. Zob. BENCHMARKS.md. Kod zakłada wspólny regularny skok fizyczny i reprezentowalność pozycji w tickach; nie wprowadzono osobnej ścieżki obsługi geometrii spoza tych założeń. Nie używa się jeszcze łuków w produkcji ani benchmarku. M2B wyznaczy minimum relaksacji: dokładne pokrycie na prostej, na okręgu, grupowanie po Residue i wymuszenie co najmniej jednej dopuszczalnej fazy cięcia. Wynik jest dolną granicą pełnego problemu, nie dowodem P1 bez P0. Fizyczne odstępy, skojarzenie i walidacja nadal wymagane w M2C.


## Stan po M2B

Kod [685c32e](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/685c32e037c5c60bd2e23b39f27f15945732fcd7). `CircularArcOptimizer.SolveLinear` sortuje domknięte przedziały wg prawego końca i wybiera koniec najwcześniej kończącego się niepokrytego przedziału. Dowód wymiany w sekcji 9. `SolveCircular` rozważa każdy punkt najkrótszego łuku jako obowiązkowy, usuwa łuki już pokryte, pozostałe liniaryzuje i wywołuje SolveLinear; minimum po wariantach jest dokładne. `SolveGroups` rozwiązuje niezależne klasy reszt, `BuildPhysicalPhases` odtwarza i sortuje rzeczywiste fazy. `SolveWithCut` sprawdza istniejące minimum, w razie potrzeby wszystkie unikalne dopuszczalne indeksy w grupach (tylko fazy należące do operacji), wymusza punkt cięcia i minimalizuje koszt dodatkowego pokrycia. Koszt nieujemny, zero kończy poszukiwanie. Pozycja noża zgodna z sekcją 2; brak dopuszczalnej fazy daje null. Przy kompletnych kandydatach, poprawnej geometrii i braku taktów wyłącznie cięcia jest to dowód niewykonalności relaksacji; nie utożsamiać null przy nieobsługiwanej geometrii z dowodem. `ArcCoverResult.MinimumCycles` to LB_arc, nie CycleCountOptimal pełnego modelu.

26 testów M2 zgłoszonych jako Passed, w tym niezależna enumeracja 300 instancji. W 218 rzeczywistych przypadkach porównano pełne przypisania generatorów, zgodność pokrycia oraz cykliczne przesuwy. LB_arc równe pełnemu optimum w 203/218; max(LB_arc, LB_CP) w 216/218. Ograniczenie przesuwu spełnia 157/218 pokryć (48 STD, 109 SER). W 46 STD wybrane fazy naruszają Dmax mimo K równego optimum; w 15 STD granica jest zbyt niska. Nie oznacza to, że każdy wariant o danym K narusza Dmax. Dla L=1193, pitch=77,7, typ P/T obie granice 3, optimum 4. Szczegóły i oryginalne raporty: [BENCHMARKS.md](BENCHMARKS.md#m2b--2026-12-08), [archiwum](benchmarks/README_M2B.md).

M2C: przydział każdej operacji dokładnie raz, niepuste fazy, konflikty fizycznych stempli, maski i pełna walidacja P0. Dopiero poprawny plan z K równym granicy daje P1. W razie niepowodzenia rekonstrukcji lub braku dowodu użyć fazowego CP-SAT z istniejącym fallbackiem do referencji. Nie odrzucać rozwiązania produkcyjnego na podstawie pojedynczego niepoprawnego pokrycia; nie sumować granic. Wzmocnienie granic w solverze i pomiar rzeczywistego czasu pełnej ścieżki dopiero po weryfikacji. Dotychczasowe solwery pozostają bez zmian w M2B.


## Stan po M2C

Kod [813a409](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/813a4098005e00ea8f134d05720d31f71ad4dc2b). PhaseCycleBuilder wydziela istniejące skojarzenie faza–operacja (ścieżki powiększające), po czym przypisuje pozostałe operacje jednokrotnie. Zakłada brak konfliktów stempli w kandydatach. ArcCycleBuilder mapuje wybrane fizyczne fazy na pełne CycleCandidate, sprawdza kompletność/unikalność i wybraną fazę cięcia, odrzuca konflikty. ArcOptimizer generuje łuki, zachowuje LB_arc nawet gdy nie uda się zrekonstruować planu, stosuje max(LB_arc, LB_capacity, ceil(T/Dmax)); jeśli K nie osiąga granicy, zwraca null. Po rekonstrukcji wywołuje IsValidIncumbent (przypisania, niepustość, noż, Dmax wraz z granicą okresu) przed CycleCountOptimal=true. Oblicza BalanceScore bez optymalizacji, BalanceOptimal tylko gdy wynik 0; SolverTimeSeconds=0 oznacza brak solve, nie zerowy czas planowania. Status Feasible może mieć udowodnione P1.

HybridOptimizer: Arc → Phase → istniejący Reference fallback; przy konfliktach fizycznych kandydatów bezpośredni Reference. Null z Arc nie jest dowodem niewykonalności. Opcjonalny argument arcMinimumCycles przekazuje udowodnioną granicę do Phase i Reference (Reference ignoruje ją przy allowCutOnly=true); zachowano domyślne zachowanie pozostałych wywołań. Założenie: kompletne operacje i kandydaci odpowiadają tej samej geometrii łukowej. Nie przekazywać dowolnego oszacowania jako granicy; sprawdzenie kontraktu dla nietypowych konfiguracji pozostaje M3. Brak specjalnego catch dla wszystkich wyjątków geometrii, nie należy utożsamiać fallbacku z gwarancją obsługi każdego wyjątku. Budżet Phase/Reference nie jest globalnym limitem 2 s; do rozstrzygnięcia M3B.

Benchmark M2C potwierdza pełne P0/P1 dla obecnych 218 przypadków, 157 bez solve, pozostałe Phase, zero Reference. Wspólna granica równa K w 216/218. Nie ma jeszcze produkcyjnej integracji Hybrid ani opcjonalnego balansu hybrydowego. Zob. [archiwum M2C](benchmarks/README_M2C.md). Niezależna walidacja ProductionValidator w benchmarku pozostaje dodatkowa względem IsValidIncumbent; M3 rozszerzy zakres danych i sprawdzi poprawność dowodów.


## Wnioski audytu M2C i kontrakty do realizacji w M3

[Audyt M2C z 9 grudnia 2026](audits/AUDIT_M2C_20261209.md), §2–6. Zachować matematykę modularną i dokładne pokrycie z cięciem. Założenia: dodatni regularny skok fizyczny w ciągłej strefie, kompletne zgodne akcje, spójne ticki i okres; PointCount nie zastępuje PunchCount. Różne klasy reszt są niezależne tylko dla relaksacji pokrycia, nie Dmax. Poprawny plan o K=LB_arc sam wystarcza do dowodu P1, pod warunkiem pełnego P0 i wiarygodnej LB. Nie trzeba liczyć komponentów dla samego dowodu takiego planu; ewentualne uproszczenie po profilu.

**Usterki i rekomendacje audytu stanu M2C (historyczny punkt wyjścia; aktualne decyzje i implementacja poniżej).**
- RefineBalance ufa CycleCountOptimal po sprawdzeniu dopuszczalności starego planu. D03 L=895, ML=MP=420, pitch=33,3, rzaz 6: Dmax=900 wymaga K=2, Dmax=901 dopuszcza K=1 przy fazie 458,35 i nożu 2263,35. Stary K=2 nadal P0, ale nie P1. Dowód i LB przypisać do tej samej niezmiennej instancji; przy zmianie problemu ponownie dowodzić P1.
- Publiczne int? arcMinimumCycles może sztucznie zawyżyć LB i zmienić optimum lub wymusić Infeasible. Zamknąć surowy parametr wewnątrz zaufanej ścieżki, zapewnić zgodność operacji i kandydatów z geometrią i regułą cięcia. Reference w niezależnej kontroli bez LB_arc. Zawężone sztuczne modele nie dowodzą optimum pełnego problemu.
- IsValidIncumbent to walidacja względem dostarczonych kandydatów, nie pełna samodzielna kwalifikacja fizyczna. Benchmark dodatkowo wykonuje ProductionValidator z masek. Wspólna kwalifikacja danych i wyniku musi sprawdzić okres względem detalu, normalizację i unikalność faz, indeksy przed przesunięciem bitowym, strefy, przypisania, niepustość, cięcie, Dmax i fizyczne maski. Nie przepuszczać pozaproduktowych operacji (L=300, ML=-1, MP=300, pitch=33,3 → oś 301).
- Nieobsługiwana poprawna geometria różni się od błędu danych; nie dodawać ogólnego catch maskującego błędy. Zweryfikować reprezentowalność półrzazu i fizycznych osi oraz arytmetykę przy granicach wejścia. Domyślna geometria z audytu nie powoduje przepełnienia.
- Fallback obecnie ma niezależne limity (Phase 1,5 s, Reference 10 s; opcjonalny balans kolejne limity), nie globalne 2 s. Wynik planu, źródło dowodu, przyczyna zakończenia i status próby awaryjnej muszą być rozróżniane. Przed M4 uzgodnić budżet od wejścia do końcowej P0 i anulowanie.
- FixedPhaseBalancer zakłada brak konfliktów stempli, którego nie gwarantuje każda ścieżka Reference. Przed wykorzystaniem w Hybrid potwierdzić założenie lub dodać więzy konfliktowe; walidować wynik ponownie. Eksperymentalne allowCutOnly nie jest kompletną referencją dla Dmax; nie używać w odbiorze produkcyjnym, który wyklucza samodzielne cięcie.

M4 wybierze miarę miękką na przykładach (całkowite obciążenie i małe takty, rozrzut, moment sił względem środka jako drugorzędny); obecny BalanceScore pozostaje historyczną miarą, nie pomiarem sił. M5 wymaga kwalifikacji finalnej receptury po rotacji, a nie samego wyniku modelu lub komunikatu sukcesu WPF. Nie wydawać niecertyfikowanego planu. Szczegóły etapów w ROADMAP.md.


## Stan po M3A.1 i M3A.2

M3A.1 zakończony analitycznie, bez zmian kodu: użytkownik potwierdził, że Dmax jest stałym ograniczeniem technologicznym maszyny, ustalanym przez konfigurację i niezmienianym w czasie pracy. WPF faktycznie wywołuje MachineConfig.Load() w kilku miejscach; w pojedynczym przebiegu Hybrid, Arc, Phase i Reference otrzymują tę samą efektywną konfigurację, operacje i kandydatów. Dowód P1 i LB_arc wolno używać tylko w tej samej instancji planowania. Nie używać wyników historycznych po zmianie detalu/ograniczeń; nie przekazywać arbitralnej LB. Nie wdrażamy identyfikatorów instancji, certyfikatów, zmian widoczności API ani testu Dmax 900→901. Ryzyko błędnego użycia publicznego API pozostaje poza kontrolowaną ścieżką. Reference w niezależnych testach bez arcMinimumCycles (allowCutOnly=false).

M3A.2 zakończony w ograniczonym zakresie, kod [f118866](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/f1188663af978f2df021a3d6b76c63061a06964d). Użytkownik potwierdził, że aplikacja nadrzędna Z25023_Mostostal waliduje długość, marginesy, podziałkę i typ narzędzia; nie powielamy tego w module cięcia ani nie przebudowujemy MachineConfig.Load(). ProductionValidator.ValidateResult przeniesiono z OptimizationBenchmark i rozszerzono o kontrolę kompletności wyniku, okresu względem detalu, faz w [0,T), indeksów stempli (0..MaxPunches-1 oraz <32) i powielonych fizycznych stempli przed utworzeniem maski. Sortuje fazy, wyznacza cykliczne przesuwy (min/max), tworzy SimulationStep i używa ValidatePeriod, ValidateDisplacements oraz ValidateKnife. Duplikaty faz ujawniają się jako zerowy przesuw. Hybrid ma jedno miejsce zwracania wyniku; każdy result.HasSolution przechodzi tę kontrolę niezależnie od ścieżki Arc/Phase/Reference. Błędy fizyczne powodują InvalidOperationException, nie Infeasible; brak rozwiązania przekazywany bez zmian. P1 nadal wymaga CycleCountOptimal z tej samej instancji; fizyczna walidacja nie jest dowodem P1. Kontrola identyfikatorów operacji CheckOperationCoverage nadal osobno w benchmarku. Bez zmian solverów, WPF produkcyjnego, PLC, testów i formatu danych. Użytkownik potwierdził lokalną weryfikację trzech kroków jako OK; brak nowych surowych CSV/JSON, dokładnych liczników testów i pomiarów, nie deklarujemy ich jako zweryfikowanych.

IsValidIncumbent pozostaje kontrolą względem kandydatów. Wspólny ValidateResult rekonstruuje rzeczywistą geometrię z masek; nie zastępuje niezależnego dowodu optimum ani kontroli identyfikatorów/offsetów przypisań. Bezpośrednie wywołania Phase i Reference nadal mogą zwracać wynik modelu bez wspólnej końcowej kontroli fizycznej; benchmark wywołuje ją osobno, docelową ścieżką jest Hybrid. W M4 walidować również każdy zastępujący plan, w M5 finalną recepturę po rotacji. Brak P1 nie uprawnia do wydania receptury. Nieobsługiwana geometria, polityka błędów/fallbacku i globalny budżet pozostają zadaniami dalszych etapów. Nie otwierać ponownie M3A.1 bez zmiany założeń (np. ponownego używania planów dla innej instancji).


## Weryfikacja po M3A.3

M3A.3 zakończony w uzgodnionym zakresie, kod testów [3e562b4](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/3e562b48d3c49161e6d2a13ca0c016b8fe0711c0). Użytkownik potwierdził lokalnie 10/10 wybranych porównań Hybrid–Reference, 2/2 testy parametryzowane obejmujące 100 losowych porównań (50 STD i 50 SER), 6/6 niezależnych enumeracji STD, 1/1 test 10 000 prób reprezentacji łukowej (622 ms) oraz Passed po rozszerzeniu testu warunku Halla o ReferenceFallbackUsed i dodaniu wymuszonego timeoutu Phase. Łącznie 20 nowych przypadków xUnit i dwie istniejące instancje testu Halla z dodatkową asercją. Kod produkcyjny bez zmian. Nie uruchamiano testów poza środowiskiem użytkownika; brak pełnego raportu całej solucji.

110 porównań pełnych dotyczy wykonalnych zleceń, z Reference bez LB_arc i bez balansu (limit Reference 60 s wyłącznie w teście); oba wyniki muszą mieć P1, równe K, fizyczne P0 i zgodną liczbę przypisań. Współdzielą generator operacji/kandydatów i walidator, więc nie są całkowicie niezależnym dowodem geometrii. Niezależna enumeracja sześciu detali STD (1–3 otworów, wszystkie przypisania fizycznych stempli) obejmuje także niewykonalność; wykorzystuje stałe parametry domyślnej maszyny, niezależne ticki i wzory faz, Dmax oraz cięcie. Próby 10 000 dotyczą pojedynczej wylosowanej operacji na detal, a nie pełnego harmonogramu ani niezależnego wyznaczenia wszystkich osi STD/SER; potwierdzają fizyczne przypisania, offsety i unikalne fazy łuku. Nie są dowodem poprawności dla całej dziedziny wejść. Celowane testy awaryjne dotyczą Phase (w tym dotychczasowe sztucznie zawężone kandydatury); nie potwierdzono osobnego nowego testu bezpośredniego konfliktu stempli w Hybrid. Nie mnożymy testów bez wykazanej potrzeby; pozostałe ryzyka rozpatrzyć przy profilowaniu i integracji, nie deklarować ich jako przebadanych.

Wyniki uzasadniają dalsze pomiary istniejącej implementacji, nie zmianę matematyki przed profilem. M3A.4 dostarczył bazowy Release; M4 realizujemy przed M3B, który nadal odpowiada za wspólny budżet i decyzję końcową. Rotacja receptury i WPF produkcyjny pozostają M5.


## Plan matematycznego balansowania — M4

M3A.4 zakończony w ograniczonym zakresie: [bazowy Release](benchmarks/README_M3A4.md), [commit archiwum 7eb3397](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/7eb339707c17f3253c4565131ff6a46c885e68e5). 436/436 P0/P1, 218/218 zgodnych K, brak przekroczeń 2 s; Hybrid maks. 235,328 ms STD i 3,682 ms SER, 157/218 przypadków bez CP-SAT. Pojedyncze serie, nie gwarancja wydajności. Kod produkcyjny bez zmian.

Uzgodniona kolejność: M3A.4 (bazowy Release, zakończony) → M4A.1 (zakończony) → M4A.2 (zakończony) → M4B.1 (zakończony) → M4B.2 (zakończony) → M4B.3–M4B.5 → M3B.1 → M3B.2 → M5A/M5B → M6. Szczegółowe profilowanie, powtórzenia i decyzje wydajnościowe po wdrożeniu balansu; nie rozwijać minimalizacji K bez zmierzonej potrzeby. Uzgodniono miękki budżet 100 ms dla pojedynczego MCF wraz z LB, budową, odtworzeniem i walidacją; po przekroczeniu zachować bazę. Natywne Solve() nie ma udostępnionego limitu czasu/anulowania w C# v9.15. Produkcyjny wspólny termin/anulowanie w M3B.1. Cel całego procesu <2 s bez zmian; P0/P1 obowiązkowe, dowód optimum balansu opcjonalny.

[BALANCING.md](BALANCING.md) opisuje zatwierdzoną funkcję sumy kwadratów całkowitych obciążeń, zaimplementowane granice globalne i komponentów grafu, dokładny model przepływu dla ustalonych faz, heurystyczne poszukiwanie faz, warunkowe DP oraz opcjonalny CP-SAT. Rozróżniamy globalny dowód K/P1, optimum nowego celu B dla ustalonych faz i globalne optimum B. P0 sprawdzane po zmianie; stare miary nie stanowią dowodu nowego celu. M4A.1 i M4A.2 zakończone. `BalanceLowerBoundCalculator` wyznacza idealną granicę i silniejszą granicę komponentową na pełnym zbiorze kandydatów przez Union-Find, pojemności i DP po liczbie taktów. Konflikty slotów, Dmax i cięcie są w tej granicy rozluźnione; LB nie dowodzi wykonalności. MCF dla ustalonych faz zaimplementowano w M4B.1; zmiana faz i integracja pozostają planem. M4A.1 zakończony: zatwierdzono B=Σ(STD_i+SER_i)² jako jedyny główny cel opcjonalnego balansu (minimalizacja wariancji przy stałym N i K). M4A.2 zakończony w zakresie implementacji i benchmarku, kod [1757073](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/175707382e9b63b251589d8e01ec6110c082718b), 5/5 Passed według użytkownika, 218/218 P0/P1, 59/218 silniejszych granic geometrycznych, 54/218 bazowych planów z dowodem globalnego optimum B. Wyniki i ograniczenia: [README_M4A2.md](benchmarks/README_M4A2.md). M4B.1 zakończony w zakresie implementacji i trzech regresji, kod [1dab317](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/1dab3170b88a756534f3ddf60a7dd91e657719e7), HEAD po merge [363c956](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/363c956ce69777a5addc1711bd49bef3ba10c9fd). Użytkownik potwierdził 3/3 Passed: B 785→421, 637→625, 386→384; optimum ustalonych faz we wszystkich, globalne w A i C. Szczegóły: [README_M4B1.md](benchmarks/README_M4B1.md).

M4B.2 zakończony w zakresie pięciu testów i benchmarku, kod [31969b0](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/31969b0cd71a7790982bb27e714b7ef3ee421213). 5/5 Passed według użytkownika; 872/872 P0/P1, 436/436 par o zgodnym optimum ustalonych faz; zero timeoutów w serii 100 ms. MCF średnio 0,578 ms vs CP-SAT 6,622 ms (11,47×), maks. 2,657 ms w tej serii. 104/218 globalnych dowodów, 114/218 pozostaje bez dowodu; B 355640→350944, LB 319724. MCF wybrany jako docelowy balancer ustalonych faz, CP-SAT jako referencja; integracja dopiero M4B.5. [Raport M4B.2](benchmarks/README_M4B2.md).
Nie wykonano osobnej regresji wymuszonego łańcucha przeprzypisań ani kontrolowanych powtórzeń/serii wielowątkowej; test konfliktu syntetyczny, timeout sprawdzony przy zerowym budżecie. Benchmark nie gwarantuje <2 s ani osiągalności LB. Metadane wskazują 58c3a5f (lokalna implementacja przed commitem 31969b0).
