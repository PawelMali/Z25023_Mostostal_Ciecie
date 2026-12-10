# M4B.2 — porównanie MCF i CP-SAT dla ustalonych faz (2026-12-10)

## Wersja i zakres

Kod [31969b0](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/31969b0cd71a7790982bb27e714b7ef3ee421213), metadane uruchomienia 1.0.0+58c3a5f2518763628ffd16f7ae6c417a7ef27733 (lokalne zmiany przed commitem). Release, OR-Tools 9.15.6755.0, runtime 10.0.10, 8 procesorów logicznych, CP-SAT jeden worker z hintem, schema 1. Dmax 900 mm, skok narzędzi 33,3, rzaz 6, gilotyna 1906–2790, 32 stemple, SER 16/16 i offset +5,55 mm. Jeden Hybrid na etykietę i serię, oba balancery na identycznych fazach/przypisaniach wejściowych, naprzemienna kolejność solverów. Budżet 100 ms miękki dla MCF; CP-SAT limit pozostałego czasu; oba zachowują bazę bez dowodu. Osobne serie Unlimited i 100 ms, 109 etykiet STD i 109 SER w każdej. Bez zmiany produkcyjnego Hybrid/WPF/PLC. Benchmark xUnit pominięty domyślnie.

## Archiwum źródłowe

- [FixedPhaseBenchmark_SER_100ms_20261210_075017_170.csv](FixedPhaseBenchmark_SER_100ms_20261210_075017_170.csv) — blob `2d6d47b851e3d8064a09bcd0f41140d1f4d27e29`
- [FixedPhaseBenchmark_SER_100ms_20261210_075017_170.csv.json](FixedPhaseBenchmark_SER_100ms_20261210_075017_170.csv.json) — blob `b5814c41a80574781e7fe94dddcad4d837367325`
- [FixedPhaseBenchmark_SER_Unlimited_20261210_075010_148.csv](FixedPhaseBenchmark_SER_Unlimited_20261210_075010_148.csv) — blob `56279f4e9908c4bef8a71c81630db55c9b2bf743`
- [FixedPhaseBenchmark_SER_Unlimited_20261210_075010_148.csv.json](FixedPhaseBenchmark_SER_Unlimited_20261210_075010_148.csv.json) — blob `7f9d5bf3b0d0f4544027ad79d2726cc9619302ff`
- [FixedPhaseBenchmark_STD_100ms_20261210_075011_337.csv](FixedPhaseBenchmark_STD_100ms_20261210_075011_337.csv) — blob `125467ed75db6b2c878362975a3364e93e80e005`
- [FixedPhaseBenchmark_STD_100ms_20261210_075011_337.csv.json](FixedPhaseBenchmark_STD_100ms_20261210_075011_337.csv.json) — blob `ed6b10d8bc96ef07666fc13bfb0f1b298d3773df`
- [FixedPhaseBenchmark_STD_Unlimited_20261210_075004_440.csv](FixedPhaseBenchmark_STD_Unlimited_20261210_075004_440.csv) — blob `f535636ef92e9c8790dfee08d0b5faf90ff9349f`
- [FixedPhaseBenchmark_STD_Unlimited_20261210_075004_440.csv.json](FixedPhaseBenchmark_STD_Unlimited_20261210_075004_440.csv.json) — blob `f4c8519447364957cb307617babc979703f5eba1`
Wszystkie osiem SHA zgodne z bajtami oryginałów użytkownika; CSV UTF-8 BOM i CRLF, JSON CRLF.

## Testy i poprawność

Użytkownik potwierdził 5/5 Passed: trzy regresje M4B.1, niezależna enumeracja małej rzeczywistej instancji, konflikt slotu (syntetyczna modyfikacja grafu); sprawdzenie ścieżki LB i fallbacku przy zerowym budżecie oraz porównanie obu modeli w pięciu przypadkach. Nie wykonano osobnej regresji wymuszonego łańcucha przeprzypisań. Test syntetyczny nie jest dowodem geometrii, timeout zerowy nie sprawdza przerwania natywnego Solve.

| Seria | P0/P1 | Zgodne pary B | LowerBoundReached / Optimal na solver | GlobalOptimal na solver |
|---|---:|---:|---:|---:|
| STD Unlimited | 218/218 | 109/109 | 48 / 61 | 81 |
| SER Unlimited | 218/218 | 109/109 | 6 / 103 | 24 |
| STD 100ms | 218/218 | 109/109 | 46 / 63 | 80 |
| SER 100ms | 218/218 | 109/109 | 6 / 103 | 24 |

872/872 P0/P1, FixedPhasesPreserved, CostOK, FixedPhaseOptimal; 436/436 identyczne B w parach; żadnych timeoutów/błędów, żadnego pogorszenia B. Niezależnie z CSV sprawdzono sumy obciążeń i koszty, N/K, nierówności LB, unikalność i zakres faz, cykliczne odstępy 0<D<=900 mm, kongruencję cięcia oraz zakres noża. CSV nie przechowuje pełnych OperationAssignment, nie jest samodzielnym dowodem P0/P1. Między seriami inne fazy w 21/109 STD, 0/109 SER; dla jednakowych faz zgodność B.

## Czas (ms)

BalanceSeconds obejmuje LB, budowę, solve, odtworzenie i wewnętrzną walidację, a także ścieżki pominięcia solvera. EndToEndSeconds = wspólny BaselineSeconds + BalanceSeconds, bez dodatkowej kontroli benchmarkowej i zapisu. P95 liniowy, pojedyncza obserwacja na etykietę.

| Seria | Solver | Średnia | Mediana | P95 | Max | Max EndToEnd |
|---|---|---:|---:|---:|---:|---:|
| STD Unlimited | MCF | 1,148 | 0,375 | 2,706 | 21,234 | 326,131 |
| STD Unlimited | CP-SAT | 4,738 | 2,501 | 20,960 | 34,618 | 331,277 |
| SER Unlimited | MCF | 0,786 | 0,741 | 1,359 | 3,089 | 8,277 |
| SER Unlimited | CP-SAT | 8,479 | 8,087 | 16,818 | 31,475 | 32,505 |
| STD 100ms | MCF | 0,357 | 0,275 | 1,140 | 2,657 | 658,893 |
| STD 100ms | CP-SAT | 5,015 | 2,302 | 21,632 | 34,028 | 661,181 |
| SER 100ms | MCF | 0,798 | 0,739 | 1,627 | 2,407 | 5,271 |
| SER 100ms | CP-SAT | 8,229 | 8,044 | 15,690 | 28,613 | 30,676 |

Seria 100 ms: średnio 0,578 ms MCF vs 6,622 ms CP-SAT, około 11,47×; dla 166 faktycznych optymalizacji około 12,1× (STD 63, SER 103). Średnie MCF tylko Optimal: 0,541 ms STD i 0,823 ms SER. Brak przekroczeń 2 s, ale brak kontrolowanych powtórzeń, cold/warm oraz wielowątkowego CP-SAT; nie gwarantuje przyszłego budżetu. Pierwsze wywołanie MCF 21,234 ms, możliwy koszt inicjalizacji, niepotwierdzony profilowaniem.

## Balans — seria 100 ms, jeden wynik MCF na etykietę

| Tryb | K suma | B przed | B po | LB geo | Poprawione | GlobalOptimal | n=1 przed→po | n≤3 przed→po | n≥29 przed→po |
|---|---:|---:|---:|---:|---:|---:|---|---|---|
| STD | 416 | 63043 | 60073 | 53895 | 42 | 80 | 39→27 | 98→97 | 30→20 |
| SER | 1027 | 292597 | 290871 | 265829 | 74 | 24 | 23→23 | 90→76 | 61→53 |
| Razem | 1443 | 355640 | 350944 | 319724 | 116 | 104 | 62→50 | 188→173 | 91→73 |

Redukcja B 4696 (1,32%), domknięto 13,08% początkowej luki 35916; pozostało 31220 (STD 6178, SER 25042). 114 przypadków bez globalnego dowodu (29 STD, 85 SER), w tym 50 bez poprawy B (21 STD, 29 SER). LB jest relaksacją, nie gwarancją osiągalności. Histogram opisowy dla przedziałów 1–4,5–8,9–12,13–16,17–20,21–24,25–28,29–32: przed 280,239,83,412,217,80,41,91; po 252,251,99,405,215,101,47,73. Nie są to dodatkowe cele optymalizacji.

Przykład STD 1193/30,4/11,1 P/T: 2,2,32,32,32,3, B=3089 vs LB=1769. SER 2500/11,1 T: B=12110 vs LB=10858; P: B=12172 vs LB=10956. Optimum ustalonych faz nie rozwiązuje problemu wyboru faz.

## Decyzja

MCF jako docelowy dokładny balancer ustalonych faz, CP-SAT jako niezależna referencja. M4B.2 zamknięty w zakresie pięciu testów i benchmarku; ograniczenia wyżej pozostają jawne. M4B.3 uzasadniony: analiza geometrii i matematyki alternatywnych faz, filtry pokrycia/slotów, Dmax i cięcia, poprawna baza dla MCF w każdej konfiguracji, zachowanie P0/P1, stop przy globalnej LB. Uzgodnić odrębny budżet eksperymentalny i zachowanie planu wejściowego przed uruchomieniem; nie obiecywać globalnego optimum. Bez zmian produkcyjnych przed M4B.5.
