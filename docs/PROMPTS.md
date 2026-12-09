# Prompty do pracy w Visual Studio

**Aktualny punkt wznowienia:** M2C i M2 zakończone (kod 813a409, 37 testów M2 Passed, 218/218 P0/P1, 157/218 bez CP-SAT). Niezależny audyt wykonano i zarchiwizowano. Skopiuj blok [M3A.1](#m3a-1) — kontrakt dowodu P1 i LB. Nie synchronizujemy pliku .slnx z lokalnym rozwiązaniem Visual Studio. Każdy blok jest samodzielny. W tym samym czacie po sprawdzeniu kroku wystarczy wpisać „dalej” albo wkleić komunikat kompilatora lub wynik testu. Przy powrocie po przerwie przydatny jest [prompt wznowienia](#wznowienie).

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

Po niezależnym audycie M2C ([Audyt M2C z 9 grudnia 2026](audits/AUDIT_M2C_20261209.md)) zaczynamy od [M3A.1](#m3a-1), następnie [M3A.2](#m3a-2), [M3A.3](#m3a-3), [M3A.4](#m3a-4). Każdy blok jest samodzielny.

<a id="m3a-1"></a>

### M3A.1 — Kontrakt dowodu P1 i LB

Odbiór: D03: 900→2, 901→1; brak fałszywego P1 starego planu i możliwości przekazania arbitralnej LB przez produkcyjne API. Regresja 218 przypadków bez zmiany K.

```text
Repozytorium PawelMali/Z25023_Mostostal_Ciecie, branch Seratacja-Optimizer-v3. GitHub tylko do odczytu. Sam edytuję kod w Visual Studio. Sprawdź bieżący SHA; przeczytaj docs/PROJECT_CONTEXT.md, MACHINE.md, OPTIMIZATION.md, ROADMAP.md, BENCHMARKS.md, AI_WORKFLOW.md i odpowiedni blok PROMPTS.md oraz docs/audits/AUDIT_M2C_20261209.md. Kod M2C: 813a409, audyt stanu b0b0df9. Uwzględnij wykonane wcześniej podetapy. P0 i udowodnione P1 są obowiązkowe, cel pełnego planowania <2 s pozostaje bez zmian. Nie modyfikuj .slnx, PLC, produkcyjnego WPF ani MachineConfig.Load bez uzgodnienia; nie wykonuj niepotrzebnych refaktoryzacji. Kompaktowy C#, komentarze po polsku, dokładne ścieżki i pełne zmieniane metody. Jeden logiczny krok naraz, poczekaj na mój wynik. Zmiany dokumentacji i commit tylko na moje polecenie.

Zacznij od jednego testu RefineBalance dla D03: STD, L=895, ML=MP=420, pitch=33,3, rzaz 6. Przy Dmax=900 minimum 2, po zmianie na 901 minimum 1. Stary plan nadal P0, ale przy zerowym budżecie nie wolno przenosić jego P1. Przeczytaj istniejące testy, zwłaszcza odwrotny kierunek Dmax. Pokaż tylko pierwszy test i oczekiwany błąd przed naprawą. Potem wybierz najmniejszą zmianę kontraktu, bez rozbudowanych certyfikatów/hashowania, jeśli można zachować dowód w ramach jednej instancji. Zamknij arbitralne arcMinimumCycles, sprawdź kompletność i zgodność wejścia. Reference w testach różnicowych zawsze bez LB_arc.

Po odbiorze przygotuj opis wykonanej pracy, testów i proponowany commit; dokumentację aktualizuj wyłącznie po moim poleceniu. Następny podetap: M3A.2.
```

<a id="m3a-2"></a>

### M3A.2 — Kwalifikacja danych i wspólna walidacja

Odbiór: L=300, ML=-1, MP=300, pitch=33,3: oś 301 odrzucona jako błąd danych. Stary JSON bez Dmax nadal działa; błędna konfiguracja nie jest cicho uznawana za prawidłowe wejście produkcyjne. Nieprawidłowy okres, faza, indeks stempla, maska, cięcie lub przesuw nie przechodzą kwalifikacji.

```text
Repozytorium PawelMali/Z25023_Mostostal_Ciecie, branch Seratacja-Optimizer-v3. GitHub tylko do odczytu. Sam edytuję kod w Visual Studio. Sprawdź bieżący SHA; przeczytaj docs/PROJECT_CONTEXT.md, MACHINE.md, OPTIMIZATION.md, ROADMAP.md, BENCHMARKS.md, AI_WORKFLOW.md i odpowiedni blok PROMPTS.md oraz docs/audits/AUDIT_M2C_20261209.md. Kod M2C: 813a409, audyt stanu b0b0df9. Uwzględnij wykonane wcześniej podetapy. P0 i udowodnione P1 są obowiązkowe, cel pełnego planowania <2 s pozostaje bez zmian. Nie modyfikuj .slnx, PLC, produkcyjnego WPF ani MachineConfig.Load bez uzgodnienia; nie wykonuj niepotrzebnych refaktoryzacji. Kompaktowy C#, komentarze po polsku, dokładne ścieżki i pełne zmieniane metody. Jeden logiczny krok naraz, poczekaj na mój wynik. Zmiany dokumentacji i commit tylko na moje polecenie.

Zacznij od kontrprzykładu STD: L=300, ML=-1, MP=300, pitch=33,3. Oś 301 mm jest w rzazie, mimo że maska, nóż i przesuw mogą się zgadzać. Odrzuć jako błąd wejścia przed solverem. Ustal minimalny zakres zgodny z MACHINE.md, bez arbitralnych progów marginesów. Zachowaj starszy JSON bez Dmax i istniejące Load(); nie ukrywaj błędu konfiguracji przy kwalifikacji produkcyjnej. Wspólna kontrola wyników wykorzystuje istniejące IsValidIncumbent i ProductionValidator, sprawdza fazy/okres/indeksy przed maską oraz geometrię fizyczną. Odróżnij błąd danych, brak operacji i niewykonalność. Pokaż pierwszy test i poczekaj.

Po odbiorze przygotuj opis wykonanej pracy, testów i proponowany commit; dokumentację aktualizuj wyłącznie po moim poleceniu. Następny podetap: M3A.3.
```

<a id="m3a-3"></a>

### M3A.3 — Rozszerzone testy różnicowe

Odbiór: Zero niewyjaśnionych rozbieżności P0, K i wykonalności w rozstrzygniętych przypadkach; małe instancje rozstrzygnięte dokładnie. Każde Unknown/ERROR odrębnie z odtwarzalnym wejściem, nie jest dowodem niewykonalności ani zgodności.

```text
Repozytorium PawelMali/Z25023_Mostostal_Ciecie, branch Seratacja-Optimizer-v3. GitHub tylko do odczytu. Sam edytuję kod w Visual Studio. Sprawdź bieżący SHA; przeczytaj docs/PROJECT_CONTEXT.md, MACHINE.md, OPTIMIZATION.md, ROADMAP.md, BENCHMARKS.md, AI_WORKFLOW.md i odpowiedni blok PROMPTS.md oraz docs/audits/AUDIT_M2C_20261209.md. Kod M2C: 813a409, audyt stanu b0b0df9. Uwzględnij wykonane wcześniej podetapy. P0 i udowodnione P1 są obowiązkowe, cel pełnego planowania <2 s pozostaje bez zmian. Nie modyfikuj .slnx, PLC, produkcyjnego WPF ani MachineConfig.Load bez uzgodnienia; nie wykonuj niepotrzebnych refaktoryzacji. Kompaktowy C#, komentarze po polsku, dokładne ścieżki i pełne zmieniane metody. Jeden logiczny krok naraz, poczekaj na mój wynik. Zmiany dokumentacji i commit tylko na moje polecenie.

Zaprojektuj pierwszy niezależny test różnicowy małej instancji. Enumeruj fizyczne przypisania w tickach i sprawdzaj maski, cięcie, niepustość faz oraz Dmax przez zero. Porównaj Hybrid z pełnym Reference bez arcMinimumCycles (allowCutOnly=false). Potem 10 000 lekkich prób geometrii, asymetryczne marginesy, progi SER ±1 tick, krawędzie, offset, skrajne długości, mały/duży NWD, granice noża i Dmax, bit 31, D01–D04, konflikty i Halla, błędy/timeout/fallback. Oddziel sztuczne grafy od realnej geometrii i małą enumerację od większych porównań. Porównuj K i P0, nie identyczność faz. Zapisuj seed i pełne rozbieżne wejście. Unknown nie zaliczaj jako zgodność.

Po odbiorze przygotuj opis wykonanej pracy, testów i proponowany commit; dokumentację aktualizuj wyłącznie po moim poleceniu. Następny podetap: M3A.4.
```

<a id="m3a-4"></a>

### M3A.4 — Profilowanie i benchmark Release

Odbiór: Surowe CSV+JSON, SHA, definicje czasów, mediana/P95/P99 z odpowiednią próbą, maksimum, liczba >2 s, P0/P1 i nierozstrzygnięcia. Wymuszony pełny fallback. Wskazany rzeczywisty najdroższy etap.

```text
Repozytorium PawelMali/Z25023_Mostostal_Ciecie, branch Seratacja-Optimizer-v3. GitHub tylko do odczytu. Sam edytuję kod w Visual Studio. Sprawdź bieżący SHA; przeczytaj docs/PROJECT_CONTEXT.md, MACHINE.md, OPTIMIZATION.md, ROADMAP.md, BENCHMARKS.md, AI_WORKFLOW.md i odpowiedni blok PROMPTS.md oraz docs/audits/AUDIT_M2C_20261209.md. Kod M2C: 813a409, audyt stanu b0b0df9. Uwzględnij wykonane wcześniej podetapy. P0 i udowodnione P1 są obowiązkowe, cel pełnego planowania <2 s pozostaje bez zmian. Nie modyfikuj .slnx, PLC, produkcyjnego WPF ani MachineConfig.Load bez uzgodnienia; nie wykonuj niepotrzebnych refaktoryzacji. Kompaktowy C#, komentarze po polsku, dokładne ścieżki i pełne zmieniane metody. Jeden logiczny krok naraz, poczekaj na mój wynik. Zmiany dokumentacji i commit tylko na moje polecenie.

Zacznij od telemetrii czasu pełnego planowania: operacje/kandydaci, Arc/cięcie, LB, rekonstrukcja, model i solve Phase, Reference, P0, a także powód fallbacku, K, F, A i źródło dowodu. Zachowaj znaczenie PlanningSeconds/TotalSeconds. Uruchom x64 Release bez debuggera na tym samym sprzęcie, kontrolowane ustawienia workerów/seed, cold start osobno i warm-up. Powtórzenia dostosuj do kosztu; dla wiarygodnego P99 pojedynczej instancji potrzeba odpowiednio dużej próby, raportuj metodę i liczebność. Osobno 55 unikalnych STD i 109 SER, 61 STD solverowych, wymuszony Reference i trudne instancje. Zapisz CSV+JSON, medianę, P95/P99, maksimum, wszystkie >2 s i nierozstrzygnięcia. Mierz zarządzane alokacje, natywne szczegółowo tylko przy potrzebie. Nie zmieniaj algorytmu przed pomiarami.

Po odbiorze przygotuj opis wykonanej pracy, testów i proponowany commit; dokumentację aktualizuj wyłącznie po moim poleceniu. Następny podetap: M3B.1.
```

<a id="m3b"></a>

## M3B — Budżet i wybór docelowej implementacji

Po M3A.4: [M3B.1](#m3b-1), następnie [M3B.2](#m3b-2). Bez złagodzenia P0/P1 ani celu czasu.

<a id="m3b-1"></a>

### M3B.1 — Wspólny budżet czasu i anulowanie

Odbiór: Wymuszony fallback/anulowanie respektuje uzgodnioną politykę; brak dowodu P1 nie kwalifikuje receptury. Brak fałszywych P1 i Infeasible; zachowanie poprawnego planu roboczego tylko jako diagnostyki tej samej instancji. Raport wszystkich przekroczeń 2 s.

```text
Repozytorium PawelMali/Z25023_Mostostal_Ciecie, branch Seratacja-Optimizer-v3. GitHub tylko do odczytu. Sam edytuję kod w Visual Studio. Sprawdź bieżący SHA; przeczytaj docs/PROJECT_CONTEXT.md, MACHINE.md, OPTIMIZATION.md, ROADMAP.md, BENCHMARKS.md, AI_WORKFLOW.md i odpowiedni blok PROMPTS.md oraz docs/audits/AUDIT_M2C_20261209.md. Kod M2C: 813a409, audyt stanu b0b0df9. Uwzględnij wykonane wcześniej podetapy. P0 i udowodnione P1 są obowiązkowe, cel pełnego planowania <2 s pozostaje bez zmian. Nie modyfikuj .slnx, PLC, produkcyjnego WPF ani MachineConfig.Load bez uzgodnienia; nie wykonuj niepotrzebnych refaktoryzacji. Kompaktowy C#, komentarze po polsku, dokładne ścieżki i pełne zmieniane metody. Jeden logiczny krok naraz, poczekaj na mój wynik. Zmiany dokumentacji i commit tylko na moje polecenie.

Przeczytaj wyniki M3A.4. Zacznij od jednego testu wymuszonego fallbacku i upływu budżetu; zaprojektuj jeden termin całego żądania, kontrolę przed i po budowie modeli, pozostały czas solverów, rezerwę na końcowe P0 oraz anulowanie. Osobno rozstrzygnij z użytkownikiem możliwość jawnej dłuższej analizy po 2 s. Brak dowodu pozostaje nierozstrzygnięty, nie wydaje receptury. Nie deklaruj ścisłego czasu UI na podstawie limitu natywnego solve. Odróżnij plan roboczy od statusu fallbacku, ModelInvalid, wyjątku, anulowania i niewykonalności. Zachowuj tylko aktualny plan tej samej instancji.

Po odbiorze przygotuj opis wykonanej pracy, testów i proponowany commit; dokumentację aktualizuj wyłącznie po moim poleceniu. Następny podetap: M3B.2.
```

<a id="m3b-2"></a>

### M3B.2 — Wybór docelowej implementacji

Odbiór: Decyzja oparta na kontrolowanym Release, zerze rozbieżności P0/P1 i powtarzalnej korzyści ponad rozrzut. Nie pogarszać poprawności ani celu <2 s. Jeśli wyniki spełniają wymagania, zachować prostszą wersję.

```text
Repozytorium PawelMali/Z25023_Mostostal_Ciecie, branch Seratacja-Optimizer-v3. GitHub tylko do odczytu. Sam edytuję kod w Visual Studio. Sprawdź bieżący SHA; przeczytaj docs/PROJECT_CONTEXT.md, MACHINE.md, OPTIMIZATION.md, ROADMAP.md, BENCHMARKS.md, AI_WORKFLOW.md i odpowiedni blok PROMPTS.md oraz docs/audits/AUDIT_M2C_20261209.md. Kod M2C: 813a409, audyt stanu b0b0df9. Uwzględnij wykonane wcześniej podetapy. P0 i udowodnione P1 są obowiązkowe, cel pełnego planowania <2 s pozostaje bez zmian. Nie modyfikuj .slnx, PLC, produkcyjnego WPF ani MachineConfig.Load bez uzgodnienia; nie wykonuj niepotrzebnych refaktoryzacji. Kompaktowy C#, komentarze po polsku, dokładne ścieżki i pełne zmieniane metody. Jeden logiczny krok naraz, poczekaj na mój wynik. Zmiany dokumentacji i commit tylko na moje polecenie.

Na podstawie Release i M3B.1 oceń Hybrid jako docelowy silnik. Nie przepisywać LINQ ani eliminować CP-SAT bez zmierzonej potrzeby. Porównaj pojedynczo, jeśli uzasadnione: Phase z/bez poprawnej LB, uproszczenie dowodu dla K=LB_arc po pełnym P0, generowanie tylko wybranych fizycznych przypisań, pełny graf dopiero w fallbacku, ograniczona próba innego minimum dla 46 STD. Zachować wszystkie fizyczne alternatywy po zawijaniu, nie liczyć LB komponentów pełnego problemu na okrojonej liście. 15 STD wymaga K>LB_arc. Sprawdź P0/P1 niezależnie i porównaj te same wejścia, nie akceptuj zysku poniżej rozrzutu. Jeśli nie ma istotnej korzyści, wybierz obecną prostszą implementację. Po odbiorze wskaż M4A.

Po odbiorze przygotuj opis wykonanej pracy, testów i proponowany commit; dokumentację aktualizuj wyłącznie po moim poleceniu. Następny podetap: M4A.
```

<a id="m4a"></a>

## M4A — Wybór miary obciążenia

Zatwierdzono kryteria miękkie i kolejność ich oceny lub świadomie odłożono balans.

```text
Pracujemy na GitHub w PawelMali/Z25023_Mostostal_Ciecie, gałąź Seratacja-Optimizer-v3. Etap M4A.
GitHub tylko do odczytu. Sprawdź bieżący commit i przeczytaj w docs/ pliki PROJECT_CONTEXT.md, MACHINE.md, OPTIMIZATION.md, ROADMAP.md, BENCHMARKS.md i AI_WORKFLOW.md oraz kod związany z tym etapem. Uwzględnij wykonane już zmiany.

Przeanalizuj FixedPhaseBalancer oraz obie postacie funkcji balansu w modelu referencyjnym. Zacznij od porównania taktów (16,16), (16,0), (0,16) w dotychczasowej punktacji i według całkowitej liczby stempli. Omów równomierność, unikanie małych obciążeń, symetrię i odległość od środka. Siły STD i SER są porównywalne. Nie wprowadzaj twardego minimum 8 ani celu zużycia narzędzi. Przed napisaniem kodu uzgodnij ze mną wskaźnik i kolejność celów.

Ja wprowadzam zmiany w Visual Studio. Prowadź mnie po polsku, jeden krok naraz. Przy zmianie kodu podaj ścieżkę i pełną metodę albo małą klasę, kompaktowy C# i sposób weryfikacji. Poczekaj na mój wynik. Po odbiorze M4A przygotuj podsumowanie, poprawki do dokumentacji i opis commita oraz wskaż kolejny blok M4B.
```

<a id="m4b"></a>

## M4B — Opcjonalne równoważenie

Po poprawie K pozostaje stałe, P0 jest ponownie sprawdzone, a błąd lub limit czasu zachowuje poprzedni poprawny plan.

```text
Pracujemy na GitHub w PawelMali/Z25023_Mostostal_Ciecie, gałąź Seratacja-Optimizer-v3. Etap M4B.
GitHub tylko do odczytu. Sprawdź bieżący commit i przeczytaj w docs/ pliki PROJECT_CONTEXT.md, MACHINE.md, OPTIMIZATION.md, ROADMAP.md, BENCHMARKS.md i AI_WORKFLOW.md oraz kod związany z tym etapem. Uwzględnij wykonane już zmiany.

Sprawdź istniejące FixedPhaseBalancer, CpSatReferenceOptimizer.RefineBalance i CalculateTheoreticalMinimumBalance. Zacznij od niezależnego testu nowego miernika. Ujednolić trzeba funkcję celu, obliczanie wyniku i jego dolne granice. Nie przenoś starej granicy do nowej metryki bez dowodu. Najpierw zbadaj tani balans ustalonych faz. Globalną poprawę z istniejącego RefineBalance uruchamiaj opcjonalnie przy K stałym i pełnym Dmax. Oddziel optimum dla wybranych faz od globalnego. Nie twórz drugiej klasy do tego samego celu bez uzasadnienia.

Ja wprowadzam zmiany w Visual Studio. Prowadź mnie po polsku, jeden krok naraz. Przy zmianie kodu podaj ścieżkę i pełną metodę albo małą klasę, kompaktowy C# i sposób weryfikacji. Poczekaj na mój wynik. Po odbiorze M4B przygotuj podsumowanie, poprawki do dokumentacji i opis commita oraz wskaż kolejny blok M5A.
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
