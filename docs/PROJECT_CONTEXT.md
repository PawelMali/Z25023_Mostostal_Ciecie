# Z25023 Mostostal — optymalizacja cięcia

**Stan na 8 grudnia 2026 r.** M0 zapisano w [commicie 1505788](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/1505788dc62fc77383e609056163171e30d6216b). Następny krok to [M1A](PROMPTS.md#m1a). Aktualizacja obejmuje dokumentację i niezależną kontrolę obliczeniową. Kod C# pozostaje w stanie z M0.

## Cel projektu

Aplikacja planuje powtarzalną produkcję płaskowników na prasie z podajnikiem materiału, wykonując wykrawanie standardowe (STD), opcjonalną seratację (SER) i zsynchronizowane cięcie (CUT). Celem jest harmonogram dopuszczalny technologicznie o **udowodnionej minimalnej liczbie taktów na detal**. Poprawa regularności i symetrii obciążenia jest opcjonalna i nie może zwiększać liczby taktów.

Przy stałym czasie cyklu maszyny minimalizacja taktów oznacza minimalizację czasu produkcji w stanie ustalonym. Rozruch i zakończenie partii nie są przedmiotem optymalizacji: materiał z tych odcinków jest odrzucany. Optymalizator zwraca jedynie standardowe przesuwy produkcyjne.

## Repozytorium i środowisko

- Repozytorium: `PawelMali/Z25023_Mostostal_Ciecie`.
- Branch roboczy na etapie M0: `Seratacja-Optimizer-v3`.
- Technologie: C#, .NET 10, WPF, Google OR-Tools CP-SAT.
- Repozytorium jest źródłem prawdy o aktualnym kodzie. Dokumentacja M0 opisuje wymagania docelowe, nie oznacza ich implementacji.
- Użytkownik samodzielnie wprowadza zmiany w Visual Studio. Asystent korzysta z GitHub wyłącznie w trybie odczytu.

## Aktualna struktura kodu

Ścieżki względem katalogu projektu `Z25023_Mostostal_Cięcie/`:

| Plik | Odpowiedzialność |
|---|---|
| `Core/MachineConfig.cs` | Konfiguracja maszyny i rzeczywiste położenia narzędzi. |
| `Core/DetailConfig.cs` | Długość, marginesy, podziałka, typ detalu. |
| `Core/ProductionLogic.cs` | Geometria produktu, generator operacji, legacy: pakiety, przeploty i synchronizacja. |
| `Core/ProductionValidator.cs` | Kontrola geometrii, przesuwów i cięcia na podstawie masek PLC. |
| `Optimization/PositionMath.cs` | Współrzędne całkowitoliczbowe w jednostkach 0,01 mm. |
| `Optimization/CycleCandidateGenerator.cs` | Fazy i dopuszczalne przypisania operacji do narzędzi. |
| `Optimization/CpSatPhaseOptimizer.cs` | Uproszczony model wyboru faz, odtwarzanie przypisań. |
| `Optimization/Reference/CpSatReferenceOptimizer.cs` | Model z przypisaniami i cięciem. `Optimize` i `RefineBalance` wymagają uzupełnienia warunku przesuwu. |
| `Optimization/FixedPhaseBalancer.cs` | Optymalizacja przypisań w ustalonych fazach. |
| `Optimization/OptimizationBenchmark.cs` | Benchmarki, raporty CSV i walidacja harmonogramów. |
| `MainWindow.xaml.cs` | Symulacja WPF, prezentacja pętli, wizualizacje i uruchamianie benchmarków. |

Normalna symulacja WPF nadal korzysta z algorytmu legacy. Nowe algorytmy działają w ścieżce benchmarkowej. Nie usuwać legacy ani solverów referencyjnych przed zweryfikowaniem następców. Nie zmieniać formatu danych PLC.

## Stan po M0

- Potwierdzono geometrię produktu i maszyny, warunki sterowania oraz hierarchię celów.
- Zidentyfikowano brak twardego ograniczenia przesuwu do 900 mm w obecnych optymalizatorach i walidatorze.
- Obecny próg kary za mały pakiet (8 przy 16 narzędziach) nie ma uzasadnienia technologicznego; docelowa funkcja balansu nie jest jeszcze ustalona.
- Wymagany dowód minimalnej liczby taktów, a nie globalnego optimum balansu. CP-SAT nie jest obowiązkową technologią algorytmu produkcyjnego.
- Docelowy czas obliczeń: około 2 s lub mniej (cel wydajnościowy, nie uzasadnienie zwrócenia nieudowodnionego optimum).
- Globalna poprawa balansu już istnieje w `CpSatReferenceOptimizer.RefineBalance`. Przed tworzeniem osobnej klasy sprawdzić, czy wystarczy dostosować tę metodę.
- W niezależnej analizie w Pythonie dla 109 przypadków z SER znaleziono plany spełniające limit i osiągające dolną granicę. To dane porównawcze, a uruchomienie C# i OR-Tools w Visual Studio pozostaje zadaniem M1. Zobacz [metodę i ograniczenia](BENCHMARKS.md#7-niezależna-kontrola-po-m0).
- Algorytm przedziałowy będzie badany jako źródło dolnej granicy i kandydata na harmonogram. Jeśli po odtworzeniu przypisań i sprawdzeniu wszystkich warunków P0 plan osiąga tę granicę, mamy dowód minimum.

## Jak rozpocząć pracę

Obowiązuje numeracja etapów M0–M6 z tego repozytorium. [Mapa etapów](ROADMAP.md) wiąże ją z pierwotną propozycją M0–M14. Skopiuj do nowego czatu jeden blok z [PROMPTS.md](PROMPTS.md). Jeśli kod w Visual Studio wyprzedza GitHub, wklej lokalną różnicę dotyczącą danego kroku. Po zakończeniu podetapu zapisz wynik testów, identyfikator sprawdzonej wersji i następny krok.

## Dokumentacja

- [MACHINE.md](MACHINE.md) — wymagania produktu, maszyny i PLC.
- [OPTIMIZATION.md](OPTIMIZATION.md) — model matematyczny, algorytmy i dowód optimum.
- [ROADMAP.md](ROADMAP.md) — plan etapów oraz kryteria odbioru.
- [BENCHMARKS.md](BENCHMARKS.md) — metodologia i plan regresji.
- [AI_WORKFLOW.md](AI_WORKFLOW.md) — zasady współpracy i kontynuacji.
- [PROMPTS.md](PROMPTS.md) — samodzielne prompty kolejnych podetapów.
