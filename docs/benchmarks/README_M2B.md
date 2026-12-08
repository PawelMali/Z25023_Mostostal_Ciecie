# Archiwum porównawcze M2B — 2026-12-08

Zachowano cztery oryginalne raporty CSV z rozmowy bez zmiany bajtów (UTF-8 BOM, średnik, CRLF). Dwa raporty ArcCover są wynikiem M2B, dwa Phase stanowią bezpośredni punkt odniesienia M1G. Nie są to dane wejściowe do produkcji.

| Raport | Etap / kod | Zakres | Git blob SHA |
|---|---|---|---|
| [ArcCoverBenchmark_STD_20261208_142432_706.csv](ArcCoverBenchmark_STD_20261208_142432_706.csv) | M2B, 685c32e | 109 przypadków STD, 21 kolumn | `37d540245052550a755729f81d60fc05356454bd` |
| [ArcCoverBenchmark_SER_20261208_142440_206.csv](ArcCoverBenchmark_SER_20261208_142440_206.csv) | M2B, 685c32e | 109 przypadków SER, 21 kolumn | `2fc6af766b44300ba12c6bc698903c8f934e2cef` |
| [PhaseBenchmark_STD_20261208_133036_686.csv](PhaseBenchmark_STD_20261208_133036_686.csv) | M1G, 82efb9d | 109 przypadków STD, 37 kolumn | `a2b59820f3ddc5ede5188244de063f969bb99a2a` |
| [PhaseBenchmark_SER_20261208_133049_270.csv](PhaseBenchmark_SER_20261208_133049_270.csv) | M1G, 82efb9d | 109 przypadków SER, 37 kolumn | `f1ba4898c1d455af7b1edcaf9449ae292a9ae787` |

## Porównanie

Łączyć raporty osobno dla STD i SER po pięciu polach: Length, MarginLeft, MarginRight, Pitch, Type. `ArcMinimumCycles` porównać z `Cycles` i `TheoreticalMinimumCycles` z Phase. `PlanningSeconds` porównywać jako czas przygotowania i planowania (różny zakres zadania: relaksacja vs pełny model). `ValidationSeconds` w ArcCover zawiera ponowne generowanie kandydatów i porównanie przypisań. `CoverOK` i `AssignmentsOK` nie oznaczają P0; `DisplacementOK` dotyczy wyłącznie wybranych faz. `TotalSeconds` wyklucza zapis CSV.

Wyniki 109+109: ArcCover 401/1027 taktów pokrycia vs Phase 416/1027 pełne optimum. LB_arc=K* 94/109 STD, 109/109 SER; max(LB_arc, LB_CP)=K* 107/109 STD, 109/109 SER. Dmax 48/109 STD, 109/109 SER. Suma PlanningSeconds ArcCover 0,142921 s, Phase 20,4185745 s. Szczegółowe metryki i ograniczenia: [BENCHMARKS.md](../BENCHMARKS.md#m2b--2026-12-08).

Metadane: brak JSON ArcCover i Phase STD; oryginalny JSON Phase SER dostarczono w rozmowie (Debug, OR-Tools 9.15.6755.0, runtime 10.0.10, 8 procesorów logicznych, Dmax 900 mm, zakres noża 1906–2790 mm). Raporty uzyskane przed odpowiednimi commitami kodu, nie stanowią dowodu identyczności wszystkich parametrów środowiska. Nie archiwizowano tu historycznych przebiegów Reference ani innych prób. Zachowano oryginalne nazwy, nie nadpisywać tych raportów nowymi przebiegami.
