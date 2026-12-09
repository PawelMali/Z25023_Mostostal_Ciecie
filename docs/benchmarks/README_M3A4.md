# M3A.4 — bazowy benchmark Release przed balansowaniem (2026-12-09)

Wersja aplikacji 1.0.0+9d3debb6ba084fe36557f051f484dc6558ec9e93, Release, OR-Tools 9.15.6755.0, runtime 10.0.10, 8 procesorów logicznych. Schema 3. Wszystkie opcje balansu oraz unlimited wyłączone. Dmax=900 mm, skok narzędzi 33,3 mm, rzaz 6 mm, gilotyna 1906–2790 mm, 32 stemple; w SER podział 16/16, skok SER 11,1 mm, offset +5,55 mm. Konfiguracje różnią się trybem seratacji. Cztery pojedyncze przebiegi w kolejności Phase STD, Phase SER, Hybrid STD, Hybrid SER; brak kontrolowanej serii cold/warm, informacji o CPU poza liczbą procesorów logicznych i jawnie ustalonych seed/workerach. Nie jest to dowód gwarancji <2 s.

## Pliki źródłowe
- [PhaseBenchmark_STD_20261209_124946_731.csv](PhaseBenchmark_STD_20261209_124946_731.csv) — blob `4a2d01147651e71e88bbfafa2b0df90bb57c985f`; [JSON](PhaseBenchmark_STD_20261209_124946_731.csv.json) — blob `92c73633707355b50d9e3e9a086aec94f32ebeae`.
- [PhaseBenchmark_SER_20261209_124959_675.csv](PhaseBenchmark_SER_20261209_124959_675.csv) — blob `2c6c2f4e1e6e42b580a82b13f2734e3f5970b0fe`; [JSON](PhaseBenchmark_SER_20261209_124959_675.csv.json) — blob `869caedb75ee21acbd5f56c3237d311801019a3d`.
- [HybridBenchmark_STD_20261209_125023_039.csv](HybridBenchmark_STD_20261209_125023_039.csv) — blob `6b2d9fa4e7663f2f971937e17771aee101489e27`; [JSON](HybridBenchmark_STD_20261209_125023_039.csv.json) — blob `080a49b74924058f162e747ad8ab4a0b93a26e26`.
- [HybridBenchmark_SER_20261209_125032_773.csv](HybridBenchmark_SER_20261209_125032_773.csv) — blob `44eaa00b4d3e27a2a99b954c6599f337e6eda1d7`; [JSON](HybridBenchmark_SER_20261209_125032_773.csv.json) — blob `878603003acdeb43da104edc812a75272a26d112`.
Wszystkie identyfikatory Git blob zgodne z bajtami oryginałów użytkownika (CSV UTF-8 BOM i CRLF, JSON CRLF). Nie modyfikowano danych.

## Wyniki
Każda seria: 109 etykiet; STD ma 109 unikalnych pełnych etykiet P/T, 55 geometrii bez P/T. SER 109 pełnych etykiet. P0/P1/CoverageOK True, Classification OK dla 436/436 wierszy; żadnych przekroczeń 2 s, błędów ani fallbacków Reference. Porównanie 218 par po pełnym wejściu: jednakowe K, N, liczba kandydatów i okres. STD: suma K=416, N=3707; SER: K=1027, N=15655. Zweryfikowano raportowane fazy, cykliczne odstępy 0<D<=900 mm, minimum/maksimum odstępu, zakres noża, kongruencję cięcia, liczby obciążeń i sumy operacji. CSV nie zawiera pełnych przypisań/masek — nie jest niezależnym dowodem wszystkich fizycznych operacji ani P1 dla dowolnego wejścia.

| Tryb | Suma Total [s] | Średnia [ms] | Mediana [ms] | P95 [ms] | P99 [ms] | Max [ms] | Suma Planning [s] | Suma Validation [s] | Suma Solver [s] |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Phase STD | 9.0268322 | 82.815 | 59.074 | 208.912 | 240.763 | 252.865 | 9.0003509 | 0.0264813 | 8.250983 |
| Phase SER | 15.3517823 | 140.842 | 88.148 | 477.261 | 601.279 | 702.491 | 15.3416556 | 0.0101267 | 14.8334277 |
| Hybrid STD | 3.7414160 | 34.325 | 14.920 | 128.862 | 180.618 | 235.328 | 3.7374453 | 0.0039707 | 3.5124829 |
| Hybrid SER | 0.0945717 | 0.868 | 0.702 | 2.023 | 3.050 | 3.682 | 0.0848735 | 0.0096982 | 0 |

Kwantyle liniowe, n=109 na serię (nie rozkład wielokrotnych pomiarów jednej instancji). TotalSeconds obejmuje benchmarkową walidację, PlanningSeconds Hybrid od M3A.2 również wewnętrzną P0. Łącznie Phase 24.3786145 s, Hybrid 3.8359877 s (6.355×); STD 2.413×, SER 162.330×. Maksimum Hybrid STD: L=2500, ML=MP=30.4, P=55.5, typ P; SER: L=2500, ML=MP=30.4, P=11.1, typ P. Pozostały orientacyjny budżet do 2 s w zmierzonym maksimum: 1764.6725 ms STD, 1996.318 ms SER — nie gwarancja. Hybrid: 48/109 STD i 109/109 SER ścieżka łukowa, 61 STD Phase, 0 Reference.

## Obciążenie przed balansowaniem

Dla każdego taktu n=StandardLoads+SerrationLoads. Sumy kosztu B=Σn² i dolnej granicy idealnie równego rozkładu liczone per detal i następnie sumowane. Dla N=qK+r: LB=(K-r)q²+r(q+1)². Granica nie uwzględnia ograniczeń geometrii, nie przesądza osiągalności. Stary BalanceScore ma inną definicję i nie jest porównywalny.

| Tryb | Takty | n=1 | n≤3 | Detale z n=1 | Detale z rozstępem ≤1 | Suma B | Suma LB |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Phase STD | 416 | 31 | 94 | 25 | 46 | 58937 | 53819 |
| Phase SER | 1027 | 13 | 70 | 8 | 3 | 288137 | 262313 |
| Hybrid STD | 416 | 38 | 108 | 28 | 47 | 63069 | 53819 |
| Hybrid SER | 1027 | 23 | 90 | 16 | 6 | 292597 | 262313 |
| Hybrid razem | 1443 | 61 | 198 | 44 | 53 | 355666 | 316132 |

Histogram Hybrid (przedziały tylko opisowe): 1–4:279; 5–8:238; 9–12:84; 13–16:413; 17–20:214; 21–24:83; 25–28:42; 29–32:90. Przykłady: STD 993/30.3/30.3/33.3 T: [28,1], K=2, N=29. STD 1193/30.4/30.4/11.1 P/T: [2,2,32,32,32,3], K=6, N=103. SER 1193/30.4/30.4/11.1 T: STD [0,0,0,3,2,2,16,16,16,16,16,16], SER [16,16,16,3,0,0,16,16,16,3,2,0], K=12, N=207. Wyrównanie idealne jest tylko granicą, nie potwierdzonym harmonogramem.

## Decyzja
M3A.4 zamknięty w uzgodnionym ograniczonym zakresie: bazowe przebiegi Release bez zmian kodu. Nie wykonywano szczegółowej telemetrii, powtórzeń, pomiarów alokacji, celowego fallbacku w benchmarku ani badania czasu anulowania. Te prace przeniesione na kompletny algorytm po M4. Następny etap M4A.1. Balans ma zachować P0 i udowodnione K; dowód balansu opcjonalny. Nie deklarujemy jeszcze skuteczności MCF, zmiany faz ani DP.
