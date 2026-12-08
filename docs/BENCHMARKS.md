# Benchmarki, testy i kryteria odbioru

Stan: M0, 2026-12-08. Dokument opisuje metodę odczytaną z kodu oraz przyszły plan testów. Nie zawiera wymyślonych wyników pomiarów. Nowych benchmarków podczas M0 nie uruchamiano.

## 1. Aktualny zestaw benchmarkowy

`OptimizationBenchmark.BuildTestCases()` generuje 109 unikalnych przypadków:

- Długości: 300, 993, 994, 1193, 1492,5, 2500 mm.
- Podziałki: 11,1; 22,2; 33,3; 44,4; 55,5; 66,6; 77,7; 88,8; 99,9 mm.
- Typy: P oraz T.
- Marginesy: standardowo 30,4 mm po obu stronach.
- Dodatkowy przypadek: 993 mm, marginesy 30,3 mm, podziałka 33,3 mm, typ T.
- Przypadek 1193 mm, marginesy 30,4 mm, podziałka 33,3 mm, typ T jest również dodawany wprost jako regresja, lecz usuwany jako duplikat przez `Distinct()`.

Liczba przypadków: 6 * 9 * 2 + 1 = 109. Nie jest to pełne pokrycie zakresu technologicznego. Aktualny przycisk benchmarku wymusza aktywną seratację.

## 2. Tryby i obecna metodologia

- `RunBaseline(reportPath, optimizePackages: false/true)`: legacy bez/z optymalizacją pakietów. Symulacja czterech detali i wydzielenie okresu między kolejnymi cięciami; walidacja okresu.
- `Run(reportPath, phaseOnly: false)`: pełny model referencyjny, aktualnie także drugi etap balansu, jeśli potrzebny.
- `phaseOnly: true`: model fazowy; opcjonalne `balanceFixedPhases` i `refineGlobalBalance`.
- `MainWindow.RunFuzzTestButton_Click`: `phaseOnly: true`, `balanceFixedPhases: true`, `refineGlobalBalance: true`, `unlimited: true`; zapis CSV oraz towarzyszącego JSON konfiguracji.
- Próg klasyfikacji `SLOW`: ponad 2 s. Obecny stoper pojedynczego przypadku obejmuje generowanie operacji, kandydatów i optymalizację, lecz zatrzymuje się przed końcową walidacją i zapisem raportu.
- W trybie fazowym z limitem za optimum uznaje się `CycleCountOptimal`; w trybie `unlimited` oraz pełnym modelu aktualna klasyfikacja wymaga również `BalanceOptimal`. Docelowo wymaganiem odbioru jest tylko udowodnione optimum taktów i poprawność technologiczna.

Raport CP-SAT zapisuje m.in. parametry detalu, liczbę operacji i kandydatów, liczbę taktów, takty wspólne, pozycję gilotyny, statusy, wynik balansu, czasy, pokrycie operacji, klasyfikację, błędy oraz liczby STD/SER w kolejnych taktach. Raport legacy zawiera także minimalny/maksymalny przesuw oraz osobne wyniki walidacji. Ścieżka błędu w aktualnym raporcie CP-SAT nie uzupełnia wszystkich końcowych kolumn — do ujednolicenia przy kolejnej rewizji benchmarku.

## 3. Historyczne wyniki i ograniczenia porównania

W poprzednich pracach powstawały raporty fazowe, balansu ustalonych faz, globalnego balansu i trybu bez limitu z 2026-12-07. Raportów CSV nie udało się odczytać w bieżącym etapie, dlatego nie wpisujemy liczbowych statystyk czasowych ani liczby uzyskanych optimum. W szczególności nie twierdzimy, że osiągnięto 109/109 optimum.

Wyniki sprzed wprowadzenia limitu przesuwu 900 mm odnoszą się do niepełnego modelu technologicznego i nie są dowodem optimum dla nowego modelu. Mogą stanowić materiał porównawczy po oznaczeniu wersji modelu i konfiguracji. Po M1 należy utworzyć nowy punkt odniesienia.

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

Zbiorczo raportować liczbę poprawnych harmonogramów, udowodnionych minimów, niewykonalności, przypadków nierozstrzygniętych i błędów; medianę, P95, maksimum i liczbę przypadków ponad 2 s. Wyniki porównywać przy identycznej konfiguracji i wymaganiach, nie mylić czasu obliczeń z czasem produkcji.

## 6. Kryteria odbioru

- Żaden niepoprawny technologicznie harmonogram nie może zostać zaakceptowany.
- Każdy akceptowany plan produkcyjny musi mieć udowodnioną minimalną liczbę taktów.
- Opcjonalny balans może pozostać nieoptymalny, ale nie może pogorszyć dopuszczalności ani liczby taktów.
- Niewykonalność musi być udowodniona, jeśli jest tak klasyfikowana; w przeciwnym razie raportować brak rozstrzygnięcia.
- Cel wydajnościowy ok. 2 s nie jest wymogiem odrzucenia dłużej liczonego udowodnionego optimum. Politykę czasu oczekiwania uzgodnić przed wdrożeniem.
- Nie wycofywać algorytmu referencyjnego przed weryfikacją następcy na tych samych wymaganiach.
