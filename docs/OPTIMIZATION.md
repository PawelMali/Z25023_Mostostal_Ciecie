# Model i algorytmy optymalizacji

Stan: M0, 2026-12-08. Wymagania technologiczne: [MACHINE.md](MACHINE.md). Poniższy model docelowy zawiera warunki, których kod jeszcze nie implementuje.

## 1. Kryterium obowiązkowe i cele opcjonalne

- P0: harmonogram musi być dopuszczalny technologicznie.
- P1: minimalna liczba taktów z dowodem optimum. Czas produkcji jednego detalu w stanie ustalonym to `liczba taktów * CycleTimeSeconds`.
- P2 (propozycja robocza kolejności celów miękkich): regularność mechanicznego obciążenia i unikanie małych pakietów.
- P3 (propozycja robocza): symetria sił i bliskość narzędzi względem środka prasy.

P2 i P3 są opcjonalne, ich wzajemna hierarchia i funkcje celu nie są ustalone. Nie wolno pogorszyć P0 ani P1 dla poprawy balansu. Nie analizujemy zużycia poszczególnych stempli. Próg 8 stempli nie ma podstawy technologicznej. Dowód globalnej optymalności balansu nie jest wymagany.

## 2. Współrzędne i powtarzalny okres

Stosujemy `PositionMath` z `Scale = 100` (1 tick = 0,01 mm). Przeliczenie współrzędnych na ticki odrzuca wartości poza siatką z uwzględnieniem wyłącznie tolerancji numerycznej konwersji, nie tolerancji wykonania.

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
- Suma cyklicznych przesuwów wynosi T. `Dmax` pochodzi z konfiguracji; domyślnie 900 mm.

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

### Wariant modelowania maksymalnego przesuwu do zbadania w M1

Dla `T > Dmax`, każda aktywna faza musi mieć co najmniej jedną inną aktywną fazę w kierunku podawania w otwarto-domkniętym cyklicznym przedziale `(f, f + Dmax]`. Gdy `T <= Dmax`, pojedyncza faza jest dopuszczalna z punktu widzenia przesuwu. Warunek lokalnego następcy jest równoważny ograniczeniu kolejnych odstępów na okręgu, jeżeli fazy są unikalne, wybrano co najmniej jedną i odległości liczy się cyklicznie. Alternatywa: model pokrycia okien. Zweryfikować równoważność oraz wydajność testami małych instancji, zwłaszcza dla przejścia przez zero. Nie jest to jeszcze implementacja.

## 4. Aktualne algorytmy

| Algorytm | Stan i ograniczenia |
|---|---|
| `ProductionLogic` legacy | Pakiety, przeploty z wykryciem stosunku wymiernego, szukanie gilotyny przez zwiększanie liczby pakietów, globalne sortowanie i łączenie masek. Heurystyka, bez ogólnego dowodu optimum. |
| `TryOptimizePasses` | Przesuwanie całych pakietów w strefach i kojarzenie STD–SER o wspólnej fazie; zachowuje poprawę tylko po określonych kontrolach. Nie przeszukuje wszystkich harmonogramów. |
| `CycleCandidateGenerator` | Enumeracja faz i przypisań z zachowaniem typów narzędzi. Nie rozstrzyga dopuszczalności pełnego harmonogramu. |
| `CpSatReferenceOptimizer.Optimize` | Model boolowski faz, cięcia i przypisań, dokładnie jedno przypisanie każdej operacji. Dwa etapy, limity 10 s na każdy solve w aktualnym kodzie. Nie uwzględnia jeszcze maksymalnego przesuwu. |
| `CpSatPhaseOptimizer` | Model pokrycia zbioru operacji przez fazy; sprawdza brak konfliktów stempli, odtwarza przypisania zachłannie, zaczynając od fazy cięcia. Limit pierwszego solve domyślnie 1,5 s i budżet dalszych etapów 1,8 s lub tryb `unlimited`. |
| `FixedPhaseBalancer` | Zmienia przypisania, zachowuje wszystkie fazy, liczbę taktów i fazę cięcia. Optimum lokalne względem ustalonych faz. |
| `CpSatReferenceOptimizer.RefineBalance` | Zmienia fazy i przypisania przy ustalonej minimalnej liczbie taktów, z ograniczeniem pogorszenia funkcji balansu. |

Aktualna funkcja balansu to `(MaxPunches + 1) * suma kar za małe samodzielne pakiety + rozpiętość STD + rozpiętość SER`. Progi wynoszą połowę pojemności strefy zaokrągloną w górę. Rozpiętości liczone są tylko dla niezerowych pakietów danej strefy. Wynik nie mierzy wprost sił, ich momentów ani zużycia poszczególnych narzędzi. Zachować funkcję jako historyczny punkt odniesienia, nie jako docelowy wymóg.

## 5. Krytyczna uwaga o uproszczonym modelu faz

Samo pokrycie wszystkich operacji przez aktywne fazy nie gwarantuje, że każda aktywna faza otrzyma odrębną operację. Obecny kod przypisuje operacje zachłannie i pomija fazy, które pozostają puste. Przy samym pokryciu i minimalizacji liczby faz pewne redundantne fazy mogą być usunięte. Po wprowadzeniu limitu przesuwu nie wolno tego robić bez sprawdzenia wszystkich warunków: faza może być potrzebna do ograniczenia odstępu, mimo że nie jest potrzebna do pokrycia operacji.

Dla wybranego zbioru faz, przy potwierdzonym braku konfliktów fizycznego stempla w fazie, dopuszczalność przypisań z niepustymi fazami można sprawdzić przez skojarzenie dwudzielne: każda faza otrzymuje różną reprezentatywną operację, a każda pozostała operacja jest przypisywana do jednej dostępnej fazy. Wymagane są zarówno pokrycie wszystkich operacji, jak i skojarzenie nasycające wszystkie aktywne fazy. Nie wystarczy zachłanne usuwanie pustych faz. Jeżeli konflikty stempli są możliwe, należy uwzględnić je w pełnym modelu przypisań.

Model referencyjny, również w `RefineBalance`, musi otrzymać identyczne twarde ograniczenia przesuwów. Balancer ustalonych faz nie zmienia odległości, ale jego wejście i wynik muszą być prawidłowe.

## 6. Alternatywa bez CP-SAT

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

`Feasible` oznacza rozwiązanie modelu, a nie potwierdzenie prawidłowości procesu. Niezależna walidacja technologiczna jest obowiązkowa. `CycleCountOptimal` oznacza dowód minimalnej liczby taktów dla właściwego kompletnego modelu (status solvera albo osiągnięcie udowodnionej granicy). `FixedPhaseBalanceOptimal` nie jest dowodem globalnego optimum balansu. Obecne `OptimizationStatus.Optimal` łączy dowody liczby taktów i balansu; docelowo raport musi rozdzielać te właściwości, nie uzależniać dopuszczenia planu od globalnego balansu.

Wersja produkcyjna wymaga poprawnego harmonogramu i dowodu P1. Jeżeli limit obliczeń zostanie osiągnięty bez dowodu, nie wolno przedstawiać wyniku jako optimum ani automatycznie dopuszczać go do produkcji. Dokładna polityka komunikatu, ewentualnego dalszego obliczania i anulowania pozostaje do uzgodnienia przed integracją. Cel ok. 2 s jest celem wydajności, nie bezwzględnym timeoutem pozwalającym pominąć dowód.
