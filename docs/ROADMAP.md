# Plan rozwoju optymalizatora

Stan: 2026-12-08, po ustaleniach M0. Kolejność M1–M6 jest propozycją do realizacji interaktywnie. Nie implementować przyszłych etapów bez uzgodnienia z użytkownikiem.

## M0 — Analiza i dokumentacja technologiczna

Status: ustalenia A–E zakończone; dokumentacja przygotowana do ręcznego dodania i przeglądu. Brak zmian C# i brak nowego benchmarku. Kryterium zamknięcia: użytkownik akceptuje dokumenty i wykonuje commit.

## M1 — Uzupełnienie twardych ograniczeń i model referencyjny

Cel: model zgodny z pełnymi wymaganiami M0, przed dalszym przyspieszaniem.

Kolejność małych kroków:

1. Odczytać aktualny branch, dokumentację i pliki związane z konfiguracją. Dodać konfigurowalny maksymalny przesuw domyślnie 900 mm (proponowana nazwa `MaxDisplacement`). Sprawdzić kompatybilność istniejącego JSON i wartości wejściowych.
2. Rozszerzyć `ProductionValidator` o twardy limit przesuwu, także cyklicznego; sprawdzić niepuste takty, maski i zakaz samodzielnego cięcia. Dodać regresje graniczne.
3. Wprowadzić ograniczenie maksymalnego przesuwu w pełnym `CpSatReferenceOptimizer` i ścieżce `RefineBalance`, z dolną granicą `ceil(T / Dmax)`. Nie wprowadzać nowych celów balansu. Zweryfikować model na małych instancjach, w tym przez enumerację.
4. Sprawdzić i poprawić uproszczony `CpSatPhaseOptimizer`: aktywne fazy nie mogą pozostać bez operacji, nie można usuwać faz niezbędnych do zachowania limitu przesuwu. Wybrać bezpieczny sposób przypisań lub zachować na razie model referencyjny jako jedyny dokładny model docelowy.
5. Uzupełnić testy geometrii wejściowej, w tym długości i podziałek, przypadków bez operacji, progów P/T i offsetu. Weryfikować geometryczne oczekiwania niezależnie od `BuildRequiredOperations()`.
6. Uruchomić aktualny benchmark i nowe przypadki; zachować raporty oraz konfigurację. Rozdzielić dowód minimum taktów od opcjonalnego balansu.

Kryterium odbioru: wszystkie zwrócone rozwiązania spełniają twarde wymagania, a stwierdzenia optimum mają poprawne uzasadnienie. Brak rozwiązania może być prawidłowym wynikiem, jeśli został udowodniony dla kompletnego modelu. Nie przedstawiać braku dowodu w limicie jako dowodu niewykonalności. Legacy nadal zachować; jeżeli nie spełnia nowych ograniczeń, nie używać jego wyniku jako automatycznego planu produkcyjnego.

## M2 — Analiza matematyczna i prototyp dokładnego algorytmu

Cel: ustalić, czy można uniknąć CP-SAT w ścieżce produkcyjnej lub znacząco ograniczyć jego pracę.

- Zbadać strukturę arytmetyczną faz i pokrycia operacji, sprzężenia STD/SER, cięcia i przesuwów.
- Opracować udowodnione dolne granice i redukcje zachowujące optimum.
- Sprawdzić możliwość dekompozycji, skojarzeń, DP lub branch and bound. Rozróżniać heurystykę od algorytmu dokładnego.
- Przygotować prototyp poza istniejącą ścieżką produkcyjną. Sprawdzić kompletność przeszukiwania na małych instancjach i porównać wynik z poprawionym CP-SAT.

Kryterium odbioru: matematyczne uzasadnienie poprawności, zgodność z referencją na wspólnych testach, pomiar czasu w porównywalnych warunkach. Jeśli prototyp nie daje gwarancji lub nie przyspiesza, pozostajemy przy CP-SAT.

## M3 — Wydajność i udowodnione optimum taktów

- Profilować generowanie operacji, kandydatów, budowę modelu, solve, odtwarzanie przypisań i walidację oddzielnie.
- Porównać poprawione algorytmy na danych reprezentatywnych i trudnych, bez wymagania globalnego optimum balansu.
- Cel wydajnościowy: ok. 2 s lub mniej w typowych przypadkach, mierzyć też maksimum i percentyle. Nie traktować 2 s jako zezwolenia na zwrot nieudowodnionego optimum jako planu produkcyjnego.
- Uzgodnić obsługę przekroczenia budżetu i anulowania. Zachować rozróżnienie nieudowodnionego rozwiązania, niewykonalności i błędu walidacji.

Kryterium odbioru: poprawność oraz dowód minimum dla wszystkich wykonalnych przypadków zestawu odbiorczego; zidentyfikowane przypadki przekraczające cel wydajności i uzgodniona polityka ich obsługi.

## M4 — Opcjonalna poprawa rozkładu obciążenia

- Porównać wskaźniki całkowitego obciążenia taktu i unikania bardzo małych pakietów, a następnie symetrii i centrowania.
- Nie przyjmować progu 8 jako wymogu technologicznego. Nie optymalizować zużycia poszczególnych stempli.
- Preferować tanią poprawę w ustalonych fazach, z zachowaniem możliwości późniejszej zmiany faz.
- Nie zwiększać liczby taktów i nie naruszać twardych ograniczeń. Nie wymagać dowodu optimum balansu.

Kryterium odbioru: mierzalna poprawa uzgodnionych wskaźników w odpowiednio dobranych przypadkach, bez pogorszenia liczby taktów lub dopuszczalności.

## M5 — Integracja z aplikacją i PLC

- Zweryfikować aktualny format danych odbierany przez aplikację główną i PLC; nie zmieniać kontraktu.
- Utworzyć pętlę rozpoczynającą się po cięciu i kończącą cięciem. Zachować cykliczny przesuw także w pierwszym takcie.
- Zastąpić planowanie w `MainWindow` dopiero po odbiorze nowego algorytmu; pozostawić legacy do porównań.
- Nie włączać rozruchu i końca partii do funkcji optymalizacyjnej. Nie zmieniać ich obsługi przez sterownik.
- Zablokować przekazanie harmonogramu z błędem geometrii, przesuwu, cięcia lub bez wymaganego dowodu minimum. Sam komunikat diagnostyczny nie wystarcza.

Kryterium odbioru: kompatybilność kontraktu, poprawność wizualizacji, wyniki testów integracyjnych i odbiór przez użytkownika przed zastosowaniem na maszynie.

## M6 — Regresja, stabilizacja i dokumentacja

- Testy pełnego zakresu technologicznego, oba tryby narzędzi, oba typy detali, przypadki graniczne i wcześniejsze regresje.
- Powtarzalne raporty z konfiguracją, wersją kodu, ustawieniami algorytmu i sprzętem.
- Dokumentacja wybranego algorytmu, ograniczeń, dowodu poprawności oraz diagnostyki.
- Ewentualne wycofanie starych algorytmów tylko po osobnej decyzji użytkownika i zakończeniu weryfikacji.

## Rejestr spraw do rozwiązania

| ID | Sprawa | Etap |
|---|---|---|
| R01 | Maksymalny przesuw 900 mm wraz z przejściem cyklicznym. | M1 |
| R02 | Zachowanie niepustych faz podczas odtwarzania przypisań. | M1 |
| R03 | Niezależne testy geometrii, progów i zakresów wejściowych. | M1 |
| R04 | Zgodność konfiguracji i usunięcie zależności testów od nieaktualnego zakresu gilotyny. | M1 |
| R05 | Udowodnione minimum bez konieczności globalnego balansu. | M1–M3 |
| R06 | Możliwość dokładnego algorytmu bez CP-SAT. | M2 |
| R07 | Polityka obliczeń przekraczających 2 s. | M3 |
| R08 | Wybór wskaźnika balansu, symetrii i kolejności miękkich celów. | M4 |
| R09 | Rotacja pętli, standardowe przesuwy, integracja bez zmian formatu PLC. | M5 |
| R10 | Blokada przekazywania błędnego lub nieudowodnionego harmonogramu. | M5 |
