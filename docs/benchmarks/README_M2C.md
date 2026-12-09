# M2C — benchmark pełnego optymalizatora hybrydowego (2026-12-09)

Kod po pomiarach: [813a409](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/813a4098005e00ea8f134d05720d31f71ad4dc2b). Osiem plików źródłowych dostarczonych przez użytkownika; zachowane nazwy i treść. CSV mają 39 kolumn, 109 przypadków na plik. Metadane JSON schema 3 są zapisane obok odpowiednich CSV. Nie nadpisywać tych raportów nowymi pomiarami.

| CSV | Metadane | Git blob SHA CSV |
|---|---|---|
| [HybridBenchmark_STD_20261209_072620_192.csv](HybridBenchmark_STD_20261209_072620_192.csv) | [JSON](HybridBenchmark_STD_20261209_072620_192.csv.json) | `135d27d36cedc2b54afe4a81704e907996515190` |
| [HybridBenchmark_SER_20261209_072629_725.csv](HybridBenchmark_SER_20261209_072629_725.csv) | [JSON](HybridBenchmark_SER_20261209_072629_725.csv.json) | `a2a1523d53df55b6f494725f7a24b476da89b0c9` |
| [PhaseBenchmark_STD_20261209_072536_463.csv](PhaseBenchmark_STD_20261209_072536_463.csv) | [JSON](PhaseBenchmark_STD_20261209_072536_463.csv.json) | `d3f42f31c4888a7c2bd7bd4ea04cb25257a2f883` |
| [PhaseBenchmark_SER_20261209_072553_132.csv](PhaseBenchmark_SER_20261209_072553_132.csv) | [JSON](PhaseBenchmark_SER_20261209_072553_132.csv.json) | `e68dabbd776167ebaa2813094c6958ea20645cd3` |

## Wyniki

| Metryka | Phase STD | Hybrid STD | Phase SER | Hybrid SER |
|---|---:|---:|---:|---:|
| Przypadki | 109 | 109 | 109 | 109 |
| P0OK / P1OK | 109/109 | 109/109 | 109/109 | 109/109 |
| Suma taktów | 416 | 416 | 1027 | 1027 |
| Suma operacji | 3707 | 3707 | 15655 | 15655 |
| ArcSolutionUsed=True | nie dotyczy | 48 | nie dotyczy | 109 |
| ReferenceFallbackUsed=True | 0 | 0 | 0 | 0 |
| TheoreticalMinimumCycles=Cycles | 79 | 107 | 37 | 109 |
| Suma PlanningSeconds [s] | 10,8471787 | 4,3038453 | 15,8187948 | 0,1851071 |
| Suma TotalSeconds [s] | 10,8803002 | 4,3108722 | 15,8360398 | 0,2035177 |
| Max PlanningSeconds [ms] | 1274,0436 | 238,5686 | 779,0401 | 5,9977 |
| Max TotalSeconds [ms] | 1295,8041 | 238,6605 | 779,3832 | 6,2730 |
| Suma BalanceScore | 117659 | 119383 | 16492 | 18981 |

Łącznie: Hybrid 218/218 P0 i P1, 157/218 przypadków bez CP-SAT (72,0%), 61 ścieżek Phase, żadnego fallbacku referencyjnego. Zgodność K w 218/218 parach Hybrid–Phase, bez błędów klasyfikacji i przekroczeń 2 s w tej serii. Suma PlanningSeconds 26,6659735 s Phase vs 4,4889524 s Hybrid (5,94x); STD 2,52x, SER 85,46x. LB_arc równe K w 203/218; po połączeniu granic 216/218. Pozostałe przypadki STD L=1193, pitch=77,7, P/T: LB=3, K=4. Balans nieoptymalizowany: suma wyniku Hybrid wyższa o ok. 1,5% STD i 15,1% SER, co nie narusza P0/P1.

## Metodyka i ograniczenia

Łączenie po Length, MarginLeft, MarginRight, Pitch, Type osobno dla STD i SER. PlanningSeconds obejmuje przygotowanie operacji i pełnych kandydatów oraz pełną ścieżkę optymalizacji; TotalSeconds także walidację, bez zapisu CSV. Sumy wierszy to nie czas całego uruchomienia z narzutem I/O. ArcMinimumCycles oznacza dolną granicę relaksacji, ArcSolutionUsed oznacza wybór ścieżki bez CP-SAT; P1OK wymaga P0OK. W trybie Phase oba dodatkowe pola są puste. Niezależnie odczytano cztery CSV z obiektów Git, przeliczono sumy, P0/P1, zgodność K, długość wierszy, cykliczne odstępy, limit Dmax i kongruencję cięcia/zakres noża; brak wykrytych niezgodności w tych kontrolach. CSV nie zawiera pełnych indywidualnych przypisań, więc nie zastępuje walidacji geometrii.

JSON: Debug, .NET 10.0.10, OR-Tools 9.15.6755.0, 8 procesorów logicznych, Dmax=900 mm, ShearMin=1906 mm, ShearMax=2790 mm, BladeWidth=6 mm, Pitch=33,3 mm, offset SER=5,55 mm, balans wyłączony. ApplicationVersion wskazuje c93f971 (bazę lokalnych zmian), nie końcowy commit 813a409; nie należy przypisywać pomiarom czystego stanu c93f971. Jednorazowe przebiegi, bez kontrolowanego warm-up i powtórzeń; różnica czasu nie jest gwarancją dla całej przestrzeni produkcyjnej ani dowodem, że sam LB powoduje przyspieszenie. W M3 potrzebne Release, powtórzenia, trudne instancje, profilowanie i jawny budżet fallbacku.

Porównanie wcześniejsze: [README_M2B.md](README_M2B.md). Metodyka i stan prac: [BENCHMARKS.md](../BENCHMARKS.md), [ROADMAP.md](../ROADMAP.md).
