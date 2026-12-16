# Specyfikacja technologiczna produktu, maszyny i PLC

## Aktualizacja P6.1 — 2026-12-16 (nadrzędna wobec historii)

Stan 2026-12-16: P6.1 zakończony w zakresie prób potwierdzonych przez użytkownika. Aktualna konfiguracja produkcyjna: układ 1 SER–SER–STD–STD, klasyczny ProductionLogic z optimizePackages:true, bez dodatkowego balansowania. Układ 6 i Balanced AutoTarget pozostają kierunkiem badawczym, nie domyślną recepturą PLC. Szczegóły: [P6_1.md](P6_1.md).
PLC: osobne cięcie przygotowawcze, okres zaczyna się dodatnim przesuwem i kończy jednym cięciem. Suma L+6 mm, przesuw <=900 mm, offset SER +5,55 mm, maska SER 0x0000FFFF; bez SER wszystkie 32 STD. Limit 50 pozycji PLC pozostawiony na decyzję użytkownika; poprawność konfiguracji JSON zapewnia użytkownik.

---

## Aktualizacja P6 — 2026-12-13

Decyzja projektowa użytkownika: układ 6 StdSerSerStd, 1–8 STD, 9–24 SER, 25–32 STD, fizyczna maska SER 0x00FFFF00. Bez zmiany kontraktu PLC, geometrii, offsetów i limitu posuwu. Bez SER nadal 32 STD. Nie zmieniono domyślnej konfiguracji JSON; zachować obsługę wszystkich układów. Próg 1750 i +3 takty są badawczymi parametrami algorytmu, nie limitami mechaniki. P7.1: wartość początkowa progu z konfiguracji maszyny; adaptacyjne rozszerzenie opcjonalne i odłożone. [P5C_P6.md](P5C_P6.md).

---

## Aktualizacja P5B — 2026-12-13

Bez zmiany technologii i kontraktu PLC. Balanced obsługuje SER dla sześciu układów, wykorzystuje istniejące MachineConfig, PhasePackagePlanner.CreatePeriod i ProductionValidator. Budżet do +3 taktów względem bazowego V3 jest badawczym ograniczeniem algorytmu, a nie fizyczną właściwością maszyny. Zachować fizyczne bity, offsety, okres L+BladeWidth, dodatni przesuw <= MaxDisplacement, jedno cięcie na końcu. Peak/Guarded i progi modelowego momentu nie stanowią dopuszczalnych obciążeń rzeczywistej prasy. STD i Auto bez zmian. [P5B.md](P5B.md).

---

Stan: 2026-12-10, P0A (ścieżka Seratacja-Pakiety; twarde wymagania technologiczne M0 bez zmian). Poniższe wymagania potwierdził użytkownik. Uwagi o brakach implementacji są oddzielone od wymagań.

## 1. Geometria gotowego produktu

Wszystkie długości podawane są w milimetrach.

| Parametr | Wymaganie |
|---|---|
| Długość `Length` | 300–2500 mm włącznie. |
| Podziałka standardowa `HolePitch` | 11,1–99,9 mm, wyłącznie wielokrotności 11,1 mm. |
| `MarginLeft` | Stały lewy margines, od krawędzi do osi otworu. |
| `MarginRight` | Minimalny prawy margines, od krawędzi do osi otworu; przejmuje resztę podziałki. |
| Zakres marginesów | Brak dodatkowych technologicznych ograniczeń min./maks.; geometria musi pozostać sensowna. |
| Typ P | Narzędzia/profil 1, 3, 4, 5. |
| Typ T | Narzędzia/profil 2, 6. |
| Szerokość standardowego otworu | 1,5 mm w kodzie, wyłącznie wizualizacja. |

Współrzędna detalu rośnie od jego prawej krawędzi (czoła) ku lewej. Dla nieujemnej dostępnej długości `A = L - ML - MP` liczba otworów wynosi `N = floor(A / P) + 1`. Rzeczywisty prawy margines wynosi `MP_real = L - ML - (N - 1) * P`. Otwory leżą na pozycjach `MP_real + i * P`, dla `i = 0..N-1`. Kod zwraca pustą listę przy ujemnym A. Nie dodajemy promienia standardowego stempla do marginesów. Przypadki bez wymaganych operacji i sprzeczne dane wymagają jawnego rozpoznania — nie mogą skutkować wysłaniem pustego harmonogramu.

**Odpowiedzialność za dane zlecenia (ustalenie M3A.2):** użytkownik potwierdził walidację długości, marginesów, podziałki i typu narzędzia w aplikacji nadrzędnej Z25023_Mostostal. Moduł cięcia przyjmuje poprawne dane produktu; nie powiela tej walidacji. Samodzielne wejście WPF i niepoprawne dane poza tym kontraktem nie uzyskały dodatkowych zabezpieczeń w M3A.2. Pusta lub błędna fizycznie receptura nie może być wydana.

### Seratacja

- Podziałka na produkcie: 11,1 mm.
- Szerokość oczka `SerrationWidth = 7,0 mm` jest parametrem technologicznym, a nie tylko wizualizacyjnym. Oś oczka musi znajdować się co najmniej 3,5 mm od fizycznej krawędzi przy tej szerokości.
- Próg umożliwiający seratowanie obszaru marginesu: 10,0 mm dla typu P oraz 20,5 mm dla typu T. Dotyczy rzeczywistego marginesu standardowego otworowania. Nie należy interpretować tych progów jako minimalnej odległości osi każdego oczka od krawędzi.
- Pozycja seratacji na detalu wynika z fizycznego offsetu narzędzi. Nie istnieje niezależny technologiczny parametr fazy produktu ani możliwość przesuwania narzędzia w trakcie produkcji.
- Przy domyślnym offsecie +5,55 mm siatka oczek jest przesunięta o pół podziałki względem standardowych otworów. W zwrocie osi detalu faza to `positiveModulo(-SerrationToolOffsetX, SerrationPitch)`. Przykład: offset maszyny +5,50 mm oznacza fazę -5,50 mm, równoważną +5,60 mm modulo 11,1 mm. Nie jest to zmiana fizycznego wymagania użytkownika, lecz konwencja znaku.

Aktualne `CalculateSerrationPositions()` wyznacza siatkę względem pierwszego otworu standardowego. Jeżeli nie ma standardowych otworów, nie generuje seratacji. Przy więcej niż jednym otworze wymaga podziałki standardowej będącej wielokrotnością podziałki SER. Liczba oczek w każdym marginesie wynika z `0`, gdy margines jest poniżej progu, w przeciwnym razie `floor((margines - próg)/11,1) + 1`; następnie pozycje są filtrowane względem fizycznych krawędzi. Reguły zachowano w M1C, przenosząc obliczenia STD i SER na ticki 0,01 mm; filtr krawędzi porównuje podwojoną odległość osi z pełną szerokością oczka. Wybrane progi i krawędzie sprawdzono w testach regresyjnych (BENCHMARKS.md).

## 2. Fizyczna geometria maszyny

Wartości domyślne konfiguracji (aktualny `MachineConfig` i uzgodnienia M0):

| Parametr | Wartość |
|---|---:|
| `MaxPunches` | 32 |
| `Pitch` (narzędzia) | 33,3 mm |
| `MachineCenterIndex` | 15,5 |
| `SerrationMaxPunches` | 16 |
| `SerrationPitch` (produkt) | 11,1 mm |
| `SerrationToolOffsetX` | +5,55 mm |
| `SerrationWidth` | 7,0 mm |
| `PunchWidth` (wizualizacja) | 1,5 mm |
| `ShearMin` | 1906 mm |
| `ShearMax` | 2790 mm |
| `BladeWidth` | 6 mm |
| `CycleTimeSeconds` | 2,01 s (wartość nominalna w konfiguracji) |
| `MaxDisplacement` | 900 mm |

Konfiguracja fizyczna pochodzi z `machine_config.json` poprzez `MachineConfig.Load()`; aktualnie zakres gilotyny i włączenie SER mogą być nadpisane w UI. Docelowo wszystkie komponenty korzystają z jednej efektywnej konfiguracji. Dmax jest stałym ograniczeniem technologicznym maszyny, zgodnie z deklaracją użytkownika niezmienianym w czasie pracy. Kod WPF wywołuje Load() w kilku miejscach, ale pojedynczy przebieg optymalizacji korzysta z jednej efektywnej konfiguracji. Dowód P1 i LB dotyczą wyłącznie tego przebiegu. Nie zmieniono sposobu ładowania konfiguracji. Stary zakres 1850,7–2650,7 mm jest nieaktualny. Nie utrwalać go w nowych testach jako rzeczywistego zakresu maszyny.

### Strefy i układ współrzędnych

- 32 pozycje narzędziowe są niezależnie sterowane; indeksy 0–31.
- Bez seratacji: wszystkie pozycje wykonują STD. Z seratacją: indeksy 0–15 wykonują SER, 16–31 wykonują STD.
- Zmiana trybu wymaga fizycznej wymiany narzędzi przez operatora. Nie jest decyzją optymalizatora.
- Zero układu maszyny znajduje się w jej środku, między nominalnymi pozycjami 15 i 16. Jest to rzeczywisty układ współrzędnych, wspólny dla stempli i gilotyny.
- Nominalna pozycja stempla `i`: `X_i = (i - 15,5) * 33,3`.
- Gdy pozycja jest w aktywnej strefie SER, dodać `SerrationToolOffsetX`. Dodatni offset jest zgodny z kierunkiem podawania materiału.
- Przykładowe pozycje: STD 0 bez SER = -516,15 mm; SER 0 = -510,60 mm; SER 15 = -11,10 mm; STD 16 = +16,65 mm; STD 31 = +516,15 mm.

## 3. Twarde ograniczenia technologiczne

1. Każda wymagana operacja STD i SER musi zostać wykonana dokładnie raz. Powtórne uderzenia w wykonany otwór są zabronione. Nie wykonywać nadmiarowych otworów.
2. Każdy takt zawiera co najmniej jeden aktywny stempel. Puste takty i samodzielne cięcie są zabronione.
3. Materiał nie może się cofać ani pozostawać w tej samej pozycji pomiędzy kolejnymi uderzeniami. Nie ma dodatkowego fizycznego minimum przesuwu, lecz dodatnia jednostka obliczeniowa wynosi 0,01 mm.
4. Maksymalny przesuw między kolejnymi taktami wynika z `MaxDisplacement` (domyślnie 900 mm), także na przejściu między okresami. Wymóg egzekwowania limitu pozostaje obowiązkowy.
5. Wszystkie kombinacje aktywnych stempli są dopuszczalne, w tym jednoczesne wykorzystanie 32. Każdy fizyczny stempel wykonuje najwyżej jedną operację w danym takcie. Nie ma dodatkowych ograniczeń sąsiedztwa ani siły nacisku w modelu.
6. Gilotyna może pracować jednocześnie z dowolną niepustą kombinacją stempli. Jest od nich niezależna. Pozycjonuje się automatycznie przed startem i pozostaje nieruchoma podczas produkcji. Brak dodatkowego skoku nastawczego poza rozdzielczością 0,01 mm; pozycja należy do domkniętego zakresu `ShearMin..ShearMax`.
7. Dokładnie jedno cięcie na okres. Pozycja gilotyny oznacza środek rzazu. Każde cięcie usuwa 6 mm materiału, niezależnie od typu P/T. Okres powtarzania wynosi `T = L + BladeWidth`.

## 4. Sterowanie PLC i zakres harmonogramu

Kontrakt PLC uzgodniony 2026-12-12: przed uruchomieniem zgeneralizowanej pętli materiał jest przeprowadzony do noża, PLC samodzielnie wykonuje jednorazowe cięcie przygotowawcze. Nie jest ono częścią okresu ani osobnym krokiem wizualizacji. Pętla od kroku po cięciu do kroku z cięciem, pierwszy i każdy kolejny posuw dodatni, suma L+BladeWidth, dokładnie jedno cięcie na końcu. Pierwsze i kolejne wykonania identyczne; StartupDisplacement zachowany dla kompatybilności, równy StandardDisplacement, kolumna startowa usunięta z WPF. Zakaz samodzielnego cięcia i pustych taktów dotyczy okresu produkcyjnego, nie osobnej procedury przygotowawczej PLC. Materiał rozruchowy nie jest produktem pełnowartościowym. Sterownik i projekt nadrzędny nie były kwalifikowane.


- Sterownik i napędy obsługują rozdzielczość zadawania 0,01 mm. Obliczenia przyjmują idealną zgodność w tej siatce; rzeczywiste tolerancje pozycjonowania pozostają po stronie automatyki.
- Nie ma ograniczenia liczby kroków w recepturze. Nie mylić tego z 32-bitową maską stempli.
- Zachować aktualny format danych PLC. W szczególności nie zmieniać mapowania bitów ani interfejsu komunikacyjnego. `PunchesMask` jest typu `uint` (bit i odpowiada pozycji i), `IsCutActive` oznacza aktywację gilotyny. W istniejących danych występują też przesuw i pozycja gilotyny; szczegóły integracji sprawdzić w kodzie przed wdrożeniem.
- Pętla zaczyna się pierwszym taktem po cięciu i kończy taktem zawierającym cięcie. Przesuw pierwszego taktu to przesuw od poprzedniego cięcia, nie 0.
- Optymalizator dostarcza tylko standardowe przesuwy produkcyjne. Rozruch i zakończenie nie są optymalizowane, ponieważ materiał tych odcinków jest odrzucany. Nie zmieniać obsługi rozruchu przez PLC ani istniejących pól danych bez osobnego uzgodnienia. Patrz kontrakt z 2026-12-12 powyżej.

## 5. Preferencje, nie ograniczenia

Czas pełnego taktu jest stały i obejmuje przesuw. Nie zależy od długości przesuwu w dopuszczalnym zakresie, aktywacji gilotyny ani liczby stempli. Siły STD i SER są porównywalne. Priorytetem jest rozłożenie i centrowanie siły nacisku w każdym takcie, ograniczenie nierównomierności sił między taktami oraz rozsądna wydajność. Dopuszczamy dodatkowe takty; dowód minimum nie jest wymagany. Nie ma wymogu co najmniej 8 stempli. Zużycie narzędzi nie jest optymalizowane.

## 6. Różnice względem kodu w M0

- W M0 limit 900 mm nie był zaimplementowany. Od M1B parametr istnieje w konfiguracji, a od M1D walidator egzekwuje go w tickach dla każdego przesuwu, także cyklicznego. Od M1E wymusza go pełny model referencyjny, od M1F również model fazowy.
- W legacy istnieje tolerancja cięcia < 0,1 mm i zaokrąglanie `double`; docelowy solver i walidacja stosują 0,01 mm bez tolerancji dodatkowej.
- W M1C poprawiono nieaktualny komentarz `CalculateHolePositions()` i usunięto błędy dzielenia zmiennoprzecinkowego przy granicach podziałki. Marginesy STD nadal oznaczają odległość do osi otworu, bez dodawania promienia.
- Referencyjny parametr `allowCutOnly` jest opcją eksperymentalną, nie dopuszczalnym trybem produkcji.
- Od M1D walidator odrzuca puste takty, samodzielne cięcie i niedozwolone bity maski. Nie przebudowano ogólnej walidacji konfiguracji ani wejścia. Komunikaty diagnostyczne UI nie zastępują blokady przekazania niepoprawnego planu.

## 7. Jak sprawdzać zgodność implementacji

Ustalenia M0 pozostają w mocy. Poniższe punkty opisują miejsca kontroli w kodzie z commita `1505788`.

- **Precyzja wejścia.** Od M1B `MainWindow.xaml.cs` formatuje granice gilotyny przez `F2`; symulacja i oba benchmarki odczytują zakres z UI. Pełny obieg JSON → UI → konfiguracja pozostaje do potwierdzenia ręcznie.
- **Konfiguracja awaryjna.** W M1B zachowano oryginalne `MachineConfig.Load()` i jego fallback po błędach. Nie wprowadzano wybiórczej walidacji parametrów. Konstruktor używa obecnie domyślnego `MachineConfig`, a benchmark legacy zakresu z UI. Znane ryzyko: błąd JSON może pozostać niezauważony. Przy późniejszym użyciu limitu w obliczeniach sprawdzić jego dodatniość i reprezentowalność w tickach. Od M1G benchmark CP-SAT raportuje faktycznie używaną konfigurację w JSON schema 2 oraz fizyczne fazy i przesuwy w CSV; nie zmienia to formatu machine_config.json.
- **Przesuw.** Od M1E pełny model referencyjny egzekwuje cykliczny Dmax w Optimize i RefineBalance, a od M1F model fazowy wykorzystuje to samo ograniczenie. Sprawdzać kolejność faz na osi fizycznej. Kolejność indeksów po transformacji modularnej algorytmu przedziałowego służy wyłącznie do pokrywania operacji.
- **Interfejs.** `StandardDisplacement` pierwszego kroku musi zachować rzeczywisty przesuw przez granicę okresu. `StartupDisplacement` jest oddzielnym polem. Przed zmianami potwierdzić istniejące mapowanie w odbiorcy. Zakres M5 obejmuje pętlę produkcyjną i test zgodności formatu.

Przypadki kontrolne dla granicy przesuwu i dokładności geometrii są w [BENCHMARKS.md](BENCHMARKS.md).

Od M3A.2 wspólny ProductionValidator.ValidateResult kontroluje wynik Hybrid przed zwróceniem: okres i fazy, indeksy i powielone stemple przed maską, fizyczną geometrię, cykliczne przesuwy i cięcie. Nie jest to jeszcze walidacja finalnej kolejności receptury po rotacji ani kwalifikacja po stronie PLC (M5/M6).


## Historyczne doprecyzowanie kierunku M4 (nie obowiązuje w ścieżce P)

Wymagania technologiczne bez zmian: najpierw poprawny harmonogram i udowodnione minimum taktów. Balans opcjonalny, siły STD/SER porównywalne, preferować równomierne łączne obciążenie i unikać małych taktów, centrowanie sił drugorzędne. Bez progu 8 i celu zużycia narzędzi. W M4A.1 zatwierdzono B=Σ(STD_i+SER_i)², równoważne minimalizacji wariancji przy stałych N i K. Minimum, maksimum, rozstęp, odchylenie standardowe i liczba taktów n=1/≤3 są diagnostyką, nie dodatkowymi celami ani twardymi progami. Centrowanie sił pozostaje drugorzędne i odłożone. Liczba stempli jest przybliżeniem obciążenia, nie obliczeniem naprężeń. Szczegóły planu: [BALANCING.md](BALANCING.md).


## Aktualizacja P0A — narzędzie modułowe i limit przesuwu

Fizycznie narzędzie składa się z czterech modułów po osiem stempli: indeksy 0–7, 8–15, 16–23, 24–31. Aktualny układ SER–SER–STD–STD pozostaje rzeczywistą konfiguracją. Układy alternatywne są hipotezami badawczymi, nie dopuszczeniem do fizycznej pracy; porównamy wszystkie sześć kombinacji dwóch modułów SER i dwóch STD. Zachować offset +5,55 mm dla wszystkich SER, jeśli konstruktor potwierdzi jego stosowalność do każdego modułu. Bez SER nadal 32 STD. Nie zmieniać mapowania bitów PLC.

Aktualny generator pakietowy nie wymusza MaxDisplacement; walidator już sprawdza limit. P0C ma wymuszać go także w generatorze, w tym od ostatniego do pierwszego taktu kolejnego okresu. Zakaz pustych taktów, nadmiarowych otworów, powtórzeń i samodzielnego cięcia pozostaje. W razie braku znalezionego poprawnego planu nie wydawać receptury. Nie zmieniać rozruchu PLC.

Model sił względnych i plan badań: [TOOL_LOAD.md](TOOL_LOAD.md). Bez charakterystyki sił STD/SER, wpływu gilotyny, rozkładu reakcji i dopuszczalnego obciążenia mimośrodowego konkretnej prasy nie można wyznaczyć bezpiecznych limitów mechanicznych. Nie traktować modelu jednostkowego jako potwierdzenia bezpieczeństwa.

## Stan implementacji po P0B — 2026-12-10

Kod: [7fafd98](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/7fafd986a1aaa65d1cd932d1baa952bb6765f5a3). PositionMath i RequiredOperation są w Core, walidacja wyników solverów w Experimental/OptimizationResultValidator. Wcześniejsze ścieżki Optimization i ProductionValidator.ValidateResult w opisach M dotyczą historii. ProductionValidator zachowuje ValidatePeriod, ValidateDisplacements i ValidateKnife. Parametry i wymagania technologiczne bez zmian. Generator pakietowy nadal nie wymusza MaxDisplacement; to zadanie P0C. Bez zmian fizycznego układu i formatu PLC.

## P0C — aktualny stan, 2026-12-10

HasValidCyclicDisplacements normalizuje fazy do okresu L+BladeWidth w tickach, usuwa powtórzenia i sprawdza cykliczne odstępy. CalculateOptimalKnifePosition w STD odrzuca zbyt duże odstępy i próbuje kolejnej liczby pakietów przed wyborem noża; przy wyczerpaniu prób zgłasza wyjątek. TryOptimizePasses odrzuca połączenia naruszające Dmax, GenerateProductionSteps sprawdza fazy pełnego kompletu pakietów (pierwszy detal, STD/SER, także bez optymalizacji). MainWindow.RunSimulationButton_Click odrzuca brak pełnego okresu lub błędy trzech walidatorów przed wyświetleniem receptury. Nie zmieniono formatu PLC. Kontrola dotyczy stanu ustalonego; rozruch i wygaszanie nie są objęte tym dowodem. Bezpośredni odbiorcy ProductionLogic nadal muszą walidować końcowy okres. Nie wdrażamy ogólnej heurystyki naprawy przez przesuwanie/dzielenie pakietów SER: przy braku poprawnego planu zgłaszamy wyjątek, nie dowód niewykonalności. W P5 ponownie sprawdzić Dmax dla nowych układów.

Weryfikacja 109 STD + 109 SER bez błędów w benchmarku; kod [d870099](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/d8700991184afb841cda0e79cc6e3543f64b3a5c). Wcześniejszy opis braku kontroli Dmax dotyczy P0B. Wymagania technologiczne bez zmian.

## P3–P4 — planowana konfiguracja narzędzia po P2

Decyzja użytkownika 2026-12-10: zmiana kolejności. STD bez seratacji pozostaje bazą, bez optymalizacji na tym etapie. Najpierw konfigurowalny układ modułów, następnie generator dla różnych układów, porównanie sześciu układów, wybór i dopiero optymalizacja SER. Konfiguracja 6 (STD–SER–SER–STD) pierwszym kandydatem, nie zatwierdzonym optimum. Dominująca seratacja: 11948 z 15655 aktywacji (76,32%). Ciągłe SER 8..23 pozwala zachować obecny przeplot; STD 0..7 i 24..31 wymaga uwzględnienia fizycznych przerw. Nie wolno traktować listy 16 dostępnych indeksów jak 16 kolejnych pozycji o skoku 33,3 mm. Zachować fizyczne bity PLC.

Cztery moduły po 8 fizycznych pozycji. Układy 1 SER-SER-STD-STD, 2 STD-STD-SER-SER, 3 SER-STD-SER-STD, 4 STD-SER-STD-SER, 5 SER-STD-STD-SER, 6 STD-SER-SER-STD. W chwili [5367852](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/5367852a2e3bff733d7cf814fef88ca271e5e52d) obsługiwany jest nadal wyłącznie układ 1 oraz STD bez seratacji. Zmiana modułów musi odpowiadać rzeczywistemu montażowi i offsetowi, nie decyzji optymalizatora w czasie pracy. W P3/P4 nie zmieniać wymagań technologicznych i kontraktu PLC; potwierdzić fizyczną wykonalność przed wdrożeniem.

## Stan po P3 — 2026-12-11

P3 zakończony 2026-12-11 w [18a0df5](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/18a0df5628431680813dcd057456435372406cfa). MachineConfig.ToolLayout (SerrationModuleLayout, wartości 1–6, domyślnie 1) i IsSerrationPunch rozpoznają fizyczne moduły; GetPunchIndices(bool) i GetSerrationZoneMask udostępniają indeksy i maskę. ProductionLogic deleguje maskę, StepVisualizerControl używa IsSerrationPunch w obu miejscach. GetPhysicalPunchPosition, ProductionValidator i ToolLoadAnalyzer korzystają ze wspólnej klasyfikacji. Bez SER nadal 32 STD; w układzie 1 zachowano starszy SerrationMaxPunches. Dla układów 2–6 generator ma tymczasową blokadę w konstruktorze. OptimizationBenchmark.Run, RunArcCover i RunFixedPhaseComparison mają niezależną blokadę eksperymentów; RunBaseline pozostaje ścieżką aktywną. Użytkownik potwierdził 8/8 MachineConfigTests i zmianę WPF. Nie uruchamiano kompilacji przez asystenta. Regresja P2/P3: porównano rzeczywiste CSV, 109+109 OK, 1612/1612 identycznych masek, 46/47 kolumn identycznych w każdym wierszu, jedyne różnice w PlanningMs. Nowe układy nie są jeszcze obsługiwane przez generator.

Maski SER dla układów 1..6: 0x0000FFFF, 0xFFFF0000, 0x00FF00FF, 0xFF00FF00, 0xFF0000FF, 0x00FFFF00. Bez SER maska 0. Konfiguracja ToolLayout w JSON jest liczbą 1–6; brak pola zachowuje wartość 1. Układ 1 nadal respektuje SerrationMaxPunches dla zgodności; pozostałe zakładają 4×8. Nie ma jeszcze selektora układu w UI. Nie przestawiać fizycznego narzędzia na podstawie samej symulacji.


## Stan po P4.1f — 2026-12-12

P4.1f zakończony funkcjonalnie 2026-12-12, kod [58ec345](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/58ec34505255feb87c028beae3f10e22e3930ef6). Użytkownik potwierdził WPF i 0 błędów skanera. MainWindow: V3 dla SER w układzie 6, None/Force/Joint (Force domyślny porównawczo), STD i układ 1 pozostają na starym generatorze. GeneratePeriod jest źródłem okresu V3; wspólne RenderLoopSequence dla obu ścieżek. ExpandPeriod odtwarza maski skończonej partii z faz i fizycznych pozycji stempli (dT+h+x_i), dynamicznie dobiera ujemne indeksy odcinków rozruchowych do noża, zaczyna od zsynchronizowanego taktu z CUT i przesuwem 0; StepVisualizerControl rysuje je pomarańczowo. STD także używa ExpandPeriod do kaskady; terminal STD pozostaje na dawnych allSteps. Użytkownik zaakceptował tę wizualizację bez osobnego cięcia przygotowawczego. Kaskada to podgląd, nie kompletna receptura skończonej partii: pierwsza ramka z CUT i stemplem jest taktem symulacyjnym, nie dodatkowym poleceniem PLC; wygaszanie, kompletność wszystkich cięć i przejściowe posuwy nie są niezależnie kwalifikowane. Statystyki i tabela pętli dotyczą wyłącznie okresu ustalonego. Skaner RunLegacyFuzzTestButton_Click działa przez Task.Run, dobiera generator jak WPF, pobiera marginesy, typ, zakres noża, SER i balans z formularza, waliduje geometrię, posuwy, nóż i ostatni CUT. 2201 długości całkowitych 300–2500 mm × 9 podziałek 11,1–99,9 mm = 19809 przypadków, 0 błędów zgłoszone przez użytkownika po poleceniu uruchomienia Release/SER/6/Force; dokładne marginesy, typ, konfiguracja i czas nie zostały przesłane w raporcie. To nie jest niezależnie odtworzony benchmark ani test wszystkich trybów/układów. Asystent sprawdził kod i HEAD, nie kompilował. P4.3 regresja 109+109 starej ścieżki nadal do wykonania.

## Odbiór P4.2–P4.3 — 2026-12-12

P4.2–P4.3 zakończone 2026-12-12, kod [90eaf55](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/90eaf55ec3efe913f27d32517930a2d19902b9d5). Bez zmian rdzenia PhasePackagePlanner, ProductionLogic, ProductionValidator i OptimizationBenchmark. WPF: Generator SER Auto (STD i SER/1 legacy, SER/2–6 V3) lub V3 (SER/1–6, STD nadal legacy). ShouldUsePhasePackagePlanner wspólna dla wizualizacji i skanera; ToolLayout z JSON, Force nadal domyślny porównawczo, blokady Experimental bez zmian. Użytkownik potwierdził WPF i skaner po próbach P4.2, bez osobnych logów per układ/tryb. Release: 1962/1962 OK, 20721/20721 masek i uporządkowanych faz, przesuwów, CUT i pozycji noża identycznych z ponownie uruchomionym p4_prototype.py (None sweeps=0, Force 2, Joint 2). Wszystkie okresy przeszły verify(); zgodność RMS/CV/max moment/mean i max mimośrodu z tolerancją numeryczną do 9,1e-13. Regresja P4.3: 218/218 OK, 1612/1612 masek zgodnych z P3; 46/47 kolumn identycznych w każdym wierszu, różni się tylko PlanningMs. Surowe raporty poza repozytorium. Nie kwalifikowano PLC, fizycznej prasy ani stanów przejściowych. Następny etap P5A: minimalizacja momentu przy stałych fazach/K; None, Force, Joint zachować jako referencje. Nie wybierać fizycznego układu przed P5D/P6.

