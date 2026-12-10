# M4B.1 — dokładny Minimum Cost Flow (2026-12-09)

## Zakres i wersja

M4B.1 zakończony w zakresie implementacji i trzech regresji, kod [1dab317](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/1dab3170b88a756534f3ddf60a7dd91e657719e7), HEAD po merge [363c956](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/363c956ce69777a5addc1711bd49bef3ba10c9fd). Użytkownik potwierdził 3/3 Passed: B 785→421, 637→625, 386→384; optimum ustalonych faz we wszystkich, globalne w A i C. Szczegóły: niniejszy raport.
Dodano wyłącznie MinCostFlowBalancer.cs i MinCostFlowBalancerTests.cs. Bez integracji z HybridOptimizer, bez zmian PLC/WPF, geometrii, istniejących solverów i .slnx. OR-Tools 9.15.6755 (wersja pakietu projektu).

## Model

B=Σ(STD_i+SER_i)². Źródło→operacja→slot (PhaseTicks, PunchIndex)→takt→ujście. Przepływ całkowity N, slot pojemności 1; kompletne OperationAssignment zachowane. Bilanse +N w źródle, −1 w każdym takcie, −(N−K) w ujściu wymuszają niepustość. Łuki jednostkowe o kosztach 3,5,… i koszt stały K dają dokładnie B. Fazy, cięcie, nóż i K niezmienne. Dowód optimum MCF wyłącznie dla ustalonych faz; globalny przy osiągnięciu poprawnej globalnej LB. Wymagany poprawny wejściowy P0/P1 i komplet kandydatów z tej samej instancji. LowerBoundReached omija solver; Optimal oznacza dowód ustalonych faz. Przy błędzie lub przekroczeniu budżetu zachowanie bazy i odrębny status. Stare flagi nie reprezentują nowego celu.

## Regresje

| Przypadek | N/K | PhaseTicks | CutPhaseTicks | KnifePositionTicks | B przed | B po | LB | GlobalOptimal |
|---|---|---|---:|---:|---:|---:|---:|---|
| STD 993/30,3/33,3 T | 29/2 | 4695,14685 | 4695 | 204795 | 785 | 421 | 421 | true |
| STD 1193/30,4/33,3 T | 35/2 | 1355,38005 | 1355 | 241455 | 637 | 625 | 613 | false |
| SER 300/30,4/11,1 P | 48/6 | 875,1985,26405,27515,28625,30365 | 1985 | 216485 | 386 | 384 | 384 | true |

Użytkownik potwierdził 3/3 Passed lokalnie. Testy odtwarzają archiwalne fazy i obciążenia M3A.4 przez pomocniczy model CP-SAT (CSV nie przechowuje pełnych przypisań); Hybrid potwierdza K, MCF samodzielnie balansuje, sprawdzane są koszty, P0/P1, pokrycie, fazy i nóż. Nie uruchamiano testów niezależnie od użytkownika. Nie ma pomiarów czasu ani raportu całej solucji.

## Budżet i ograniczenia

Uzgodniono 100 ms miękkiego budżetu pojedynczego MCF (LB, graf, solve, odtworzenie i walidacja); brak udostępnionego limitu/anulowania natywnego Solve() w C# v9.15. Trzy regresje używają PositiveInfinity, nie potwierdzają wydajności ani fallbacku. Osobne testy konfliktów slotu, niepustości, łańcuchów, wrap, mała enumeracja, ścieżka LB i timeout/fallback oraz porównanie CP-SAT z identycznym B i 218 przypadków pozostają M4B.2. Cel <2 s całości niezweryfikowany dla balansu.

M4B.2 zakończony w zakresie testów i benchmarku: [README_M4B2.md](README_M4B2.md). M4B.3 jest uzasadniony zmierzoną pozostałą luką.
