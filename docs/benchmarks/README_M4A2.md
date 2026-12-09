# M4A.1–M4A.2 — funkcja celu i dolne granice (2026-12-09)

## Zakres

Zatwierdzono B=Σ(STD_i+SER_i)², równoważne minimalizacji wariancji przy stałych N i K. P0/P1 obowiązkowe; balans opcjonalny, bez zwiększania K, bez osobnego celu minimum, wag i progów; symetria odłożona. Stare pola BalanceScore/MinimumBalance/BalanceOptimal odnoszą się do starej punktacji. Kod [1757073](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/175707382e9b63b251589d8e01ec6110c082718b) (commit „start balanced”): BalanceLowerBoundCalculator, 5 testów regresyjnych, 4 kolumny w OptimizationBenchmark.Run i zmiana schema 3→4 w metadanych benchmarku WPF. Użytkownik potwierdził 5/5 Passed. Brak nowej implementacji MCF i brak zmian w HybridOptimizer lub produkcyjnej ścieżce PLC/WPF.

## Surowe wyniki

| Tryb | CSV | JSON |
|---|---|---|
| Hybrid STD | [CSV](HybridBenchmark_STD_20261209_141123_129.csv) | [JSON](HybridBenchmark_STD_20261209_141123_129.csv.json) |
| Hybrid SER | [CSV](HybridBenchmark_SER_20261209_141135_546.csv) | [JSON](HybridBenchmark_SER_20261209_141135_546.csv.json) |

Pliki identyczne bajtowo z dostarczonymi załącznikami (zgodność Git blob SHA). Metadane: Release, .NET 10.0.10, OR-Tools 9.15.6755.0, 8 procesorów logicznych wg raportu, schema 4, Hybrid=true, wszystkie flagi balansu false. Wersja aplikacji w JSON wskazuje 4fb83dbc2c88b481cac4cd2b852b9d4df4e93116, czyli HEAD przed pushem lokalnych zmian. Nie oznacza to przebudowania i ponownego pomiaru z czystego commitu 1757073. Konfiguracja: Dmax 900 mm, nóż 1906–2790 mm, skok 33,3 mm, 32 stemple, SER 16/16, offset 5,55 mm; pozostałe parametry w JSON.

## Wyniki

| Wskaźnik | STD | SER | Razem |
|---|---:|---:|---:|
| Etykiety benchmarku | 109 | 109 | 218 |
| P0 i P1 | 109 | 109 | 218 |
| LB_ideal ≤ LB_geo ≤ B | 109 | 109 | 218 |
| LB_geo > LB_ideal | 12 | 47 | 59 |
| B = LB_ideal | 46 | 6 | 52 |
| B = LB_geo | 48 | 6 | 54 |
| Bez dowodu globalnego B | 61 | 103 | 164 |

59/218 (27,1%) uzyskuje silniejszą granicę, 54/218 (24,8%) już osiąga globalne optimum B bez dodatkowego balansu. Pozostałe 164 wymagają dalszej optymalizacji lub dowodu; nie oznacza to, że wszystkie są suboptymalne. W porównaniu z M3A.4 mogą zmienić się fazy i B pomimo identycznego zadania, dlatego regresje przypisań odtwarzają archiwalne fazy.

| Czas granic [ms] | STD | SER |
|---|---:|---:|
| Min | 0,046 | 0,032 |
| Mediana | 0,187 | 0,137 |
| Średnia | 0,620 | 0,188 |
| Maks | 16,854 | 1,520 |
| Suma | 67,585 | 20,541 |
| Maks czasu całkowitego z granicami (per wiersz) | 203,785 | 3,654 |

BalanceLowerBoundSeconds mierzy sam kalkulator po dotychczasowym zatrzymaniu TotalSeconds; nie obejmuje obliczenia B, zapisu raportu ani pełnego przyszłego balansu. Ostatni wiersz tabeli to max(TotalSeconds + BalanceLowerBoundSeconds) per przypadek, nie suma niezależnych maksimów. Pojedyncza seria; brak kontrolowanych powtórzeń, cold/warm, niezależnej kompilacji/testu całej solucji i odbioru na maszynie. Brak przekroczeń 2 s w tej serii nie jest gwarancją dla pełnego balansu. Szczegółowe profilowanie M3B.2.

## Dowód i ograniczenia

Komponenty grafu operacje–kandydaci wyznaczone przez Union-Find na pełnym zbiorze kandydatów. Pojemności to maksymalne liczby różnych operacji w pojedynczej fazie (łącznie, STD, SER); b_j jest maksimum odpowiednich dolnych ograniczeń liczby taktów. DP minimalizuje Σ LB(N_j,k_j) po wszystkich k_j, Σk_j=K i b_j≤k_j≤N_j. Pominięcie konfliktów slotów, Dmax, cięcia i LB_arc per grupa osłabia granicę, nie daje dowodu wykonalności. Osiągnięcie LB przez poprawny plan z udowodnionym K dowodzi globalnego optimum B, nie dodatkowych kryteriów. Przykład SER 1492,5/33,3 T: N=174, K=9, grupy 87/44/43 wymagające min. po 3 takty, LB_ideal=3366, LB_geo=3786; bazowy B=3830 w M3A.4. Przykład STD 1193/44,4 T: LB 136→146.

Testy 5/5: STD 993/33,3 T 421/421; STD 1193/33,3 T 613/613; STD 1193/44,4 T 136/146; SER 300/11,1 P 384/384; SER 1492,5/33,3 T 3366/3786. Regresje przyszłego MCF z archiwum M3A.4: [BALANCING.md](../BALANCING.md#m4b1--minimum-cost-flow-dla-ustalonych-faz-następny-etap). Niezależny przepływ maksymalny potwierdził ich wykonalność; nie jest to pomiar MCF C# ani dowód osiągalności wszystkich LB. Pełnej małej enumeracji nowego celu jeszcze nie wykonano — M4B.2.

Następny: M4B.1 — dokładny przepływ o minimalnym koszcie dla ustalonych faz, zachowanie K, cięcia, noża i przypisań fizycznych; koszty marginalne 1,3,5,…, dolne ograniczenie 1/takt i pojemność slotu 1. Uzgodnić eksperymentalny budżet, zachować plan bazowy.
