# Model obciążenia narzędzia — ścieżka P

## Aktualizacja P5C–P6 — 2026-12-13

Wybrany układ 6. Dla AutoTarget 1750: mediana abs(M)=44,40, P95=949,05, maks. 1520,70; 878/1104 taktów z abs(M)<=100, 12 jednostemplowych, 30 z F<=3, 16 z F>=29. Porównanie układów 3/4/6 i progi w [P5C_P6.md](P5C_P6.md). Próg 1750 ma status badawczy; P7 zbadać małe takty i kompromis siły. Model jednostkowy bez noża nie stanowi limitu fizycznego.

---

## Aktualizacja P5B — 2026-12-13

Balanced: P=max(|M|), H=sum(M²), B=sum(F²), F liczba stempli, N=sum(F), K liczba taktów. W kodzie M i P w tickach ramienia, H w tickach², CV²=K*B/N²-1. Peak wybiera najmniejsze (P,H,B) dla ustalonego K; Guarded chroni P,H,CV i liczby taktów F=1,F<=3,F>=29 względem V3 Moment 8. Nie są to limity fizyczne prasy. Model jednostkowej siły bez noża, rzeczywiste wartości siły/momentu wymagają danych mechanicznych. Nie mylić M z C=M/F. P5C: próg badawczy P ma być jawny, koszt dodatkowych taktów porównywany na poziomie detalu; brak osiągnięcia progu musi być raportowany. [P5B.md](P5B.md).

---

**Obowiązuje na gałęzi `Seratacja-Pakiety` od 2026-12-10.** Baza: `Seratacja-BalanceTool`, commit `f9b53c918803240a0fb7d5bc329a9c0e7873e84b`. Etapy M są zamrożone po M4B.2; M4B.3 i dalsze nie są zadaniami tej gałęzi.

## Cele

Poprawność technologiczna bezwzględna. Mechaniczny priorytet: ograniczenie momentu mimośrodowego, koncentracji siły na modułach i zmienności łącznego obciążenia pomiędzy taktami. Liczba taktów jest ograniczeniem ekonomicznym, nie nadrzędnym celem; bez dowodu minimum, bez optymalizacji zużycia stempli. Moment mimośrodowy jest nadrzędnym kryterium mechanicznym (decyzja 2026-12-12); hierarchia maksimum i RMS oraz limity fizyczne do uzgodnienia. Równomierność siły pozostaje uzupełniająca.

## Model względny

Dla każdego aktywnego bitu i używać x_i z GetPhysicalPunchPosition, uwzględniając offset SER. Przyjmujemy fSTD=fSER=1 jako hipotezę porównawczą (siły porównywalne), nie pomiar w N. Dla taktu t: F_t = suma f_i; M_t = suma f_i*x_i; C_t = M_t/F_t (dla F_t>0; dla pustej maski nieokreślone); F_t,j = suma sił w module j; D_t = suma po 4 modułach (F_t,j - F_t/4)^2. D_t mierzy koncentrację między modułami, nie naprężenia. Sam C_t nie odróżnia ciężkiego i lekkiego uderzenia; raportować również M_t. Gilotyna na początku nie jest wliczana, jawnie oznaczyć w raporcie; kwalifikacja wymaga danych o sile i miejscu jej działania, charakterystyce prasy oraz dopuszczalnym mimośrodzie.

Okres: średnia/min/max F, odchylenie populacyjne F i CV=odchylenie/średnia, max |M|, RMS M, średnia i max |C|, średnia D oraz max D (ModuleImbalanceMean/Max), liczba pojedynczych uderzeń. Raportować także sumy sił modułów i liczbę taktów, nie kompensować przeciwnych momentów. Przy zmiennym K nie porównywać samego B=sum(F^2); F i D są zależne od wielkości taktu, więc dodatkowo raportować średnią D/F^2 dla F>0 jako względną koncentrację, bez automatycznego uznawania czterech równych modułów za mechanicznie optymalne. Porównywać kompromisy K, moment, koncentracja, zmienność i wydajność.

## Konfiguracje narzędzia

S=SER, W=STD. Cztery moduły po osiem, nominalne środki -399,6; -133,2; +133,2; +399,6 mm. Dla SER offset +5,55 mm przy założeniu niezmienionej geometrii. Badamy S–S–W–W (obecna), W–W–S–S, S–W–S–W, W–S–W–S, S–W–W–S, W–S–S–W. Dwa symetryczne układy mają geometryczne środki SER +5,55 i STD 0 mm przy pełnym wykorzystaniu obu modułów; nie gwarantuje to symetrycznych rzeczywistych masek. W–S–S–W jest hipotezą preferowaną dla dominującej seratacji, nie wynikiem pomiarów. Sprawdzić wykonalność fizycznego przestawienia, prowadzenie materiału, offset oraz ograniczenia mechaniczne przed rekomendacją zmiany narzędzia. P3/P4 użyją wspólnego mapowania typu stempla, nie dwóch ciągłych zakresów indeksów.

## Budżet liczby taktów i porównanie

K0 = poprawny bazowy plan pakietowy po P0C dla aktualnego narzędzia; Kmax = K0, K0+1, K0+2, K0+3 i K0+floor(p*K0) dla p=10%, 20%, 30% (usunąć powtórzenia). To budżety do eksperymentu, nie zatwierdzone limity produkcyjne. K0 wspólny dla wszystkich układów danego detalu. Porównywać niezdominowane rozwiązania w przestrzeni K i metryk obciążenia. Dla nominalnego czasu 2,01 s wydajność = 3600/(2,01*K) szt./h bez przestojów; używać rzeczywistej wartości CycleTimeSeconds z konfiguracji.

## Realizacja

P0B separacja kodu; P0C wymuszenie limitu cyklicznego; P1 niezależny ToolLoadAnalyzer; P2 pomiar bazowy i WPF; P3 moduły; P4 generator dowolnego układu; P5A–C optymalizacja momentu, faz i budżetu K; P5D porównanie; P6 wybór; P7 dalsze strojenie; P8 walidacja. Szczegóły w ROADMAP. Zachować dokładność 0,01 mm, maski PLC, dokładne wykonanie wszystkich operacji, dodatnie przesuwy <= MaxDisplacement, niepuste takty i dokładnie jedno zsynchronizowane cięcie. Brak planu jawny. Nie rozwijać solverów.

Stan po P0C: kod [d870099](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/d8700991184afb841cda0e79cc6e3543f64b3a5c), 218/218 poprawnych okresów w benchmarku. P1 i P2 zakończone funkcjonalnie, P3 do rozpoczęcia. Analizator niezależny od generatora, na początku stały podział 4×8 dla narzędzia 32-bitowego. P1.1: jedna maska; pusta maska ma F=M=D=0, C i D/F² nieokreślone (null); nie traktować jej jako poprawnego taktu produkcyjnego. P1.2: agregaty wyłącznie niepustych taktów poprawnego okresu, odrzucić pusty okres lub pustą maskę w okresie, nie pomijać niepoprawnych taktów po cichu. Używać rzeczywistych współrzędnych z MachineConfig i nie liczyć gilotyny w modelu względnym. P1.3: wybrane ręcznie sprawdzalne przykłady. Nie zmieniać generatora ani WPF w P1.

## Stan po P2

P1 i P2 zakończone funkcjonalnie, kod [5367852](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/5367852a2e3bff733d7cf814fef88ca271e5e52d). P1: Core/ToolLoadAnalyzer.cs, CycleLoad, PeriodLoad; 8 Passed zgłoszone przez użytkownika. P2: zakładka Obciążenie narzędzia, UI/ToolLoadVisualizerControl, ToolLoadStepControl, RangeGaugeControl, osobne przewijane panele z GridSplitter, numeracja i indywidualne momenty, czerwony STD, zielony SER, niebieski środek nacisku, wskaźniki i wykresy. Użytkownik zaakceptował wizualizację. RunBaseline rozszerzono do schema 3; 109/109 STD i 109/109 SER OK, 488/1124 taktów, maksymalny przesuw 889/508 mm. Asystent odczytał CSV, niezależnie przeliczył RMS z masek (218/218 zgodnych) i sprawdził commit kodu; nie uruchamiał kompilacji. Metadane raportów wskazują 97356ef z lokalnymi zmianami przed pushem.

Decyzja użytkownika 2026-12-10: zmiana kolejności. STD bez seratacji pozostaje bazą, bez optymalizacji na tym etapie. Najpierw konfigurowalny układ modułów, następnie generator dla różnych układów, porównanie sześciu układów, wybór i dopiero optymalizacja SER. Konfiguracja 6 (STD–SER–SER–STD) pierwszym kandydatem, nie zatwierdzonym optimum. Dominująca seratacja: 11948 z 15655 aktywacji (76,32%). Ciągłe SER 8..23 pozwala zachować obecny przeplot; STD 0..7 i 24..31 wymaga uwzględnienia fizycznych przerw. Nie wolno traktować listy 16 dostępnych indeksów jak 16 kolejnych pozycji o skoku 33,3 mm. Zachować fizyczne bity PLC.

D w jednostkach siły względnej do kwadratu, zakres teoretyczny 0..64 dla 4×8; D/F² w zakresie 0..0,75 dla niepustej maski. M w j.s.·mm, C w mm. Skale UI nie są limitami bezpieczeństwa. D nie rozróżnia symetrycznych obciążeń skrajnych od środkowych; nie zastępuje analizy konstrukcji prasy. Przed oceną wariantów utrzymać wspólny model sił i zestaw danych.

## Stan po P3 — 2026-12-11

P3 zakończony 2026-12-11 w [18a0df5](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/18a0df5628431680813dcd057456435372406cfa). MachineConfig.ToolLayout (SerrationModuleLayout, wartości 1–6, domyślnie 1) i IsSerrationPunch rozpoznają fizyczne moduły; GetPunchIndices(bool) i GetSerrationZoneMask udostępniają indeksy i maskę. ProductionLogic deleguje maskę, StepVisualizerControl używa IsSerrationPunch w obu miejscach. GetPhysicalPunchPosition, ProductionValidator i ToolLoadAnalyzer korzystają ze wspólnej klasyfikacji. Bez SER nadal 32 STD; w układzie 1 zachowano starszy SerrationMaxPunches. Dla układów 2–6 generator ma tymczasową blokadę w konstruktorze. OptimizationBenchmark.Run, RunArcCover i RunFixedPhaseComparison mają niezależną blokadę eksperymentów; RunBaseline pozostaje ścieżką aktywną. Użytkownik potwierdził 8/8 MachineConfigTests i zmianę WPF. Nie uruchamiano kompilacji przez asystenta. Regresja P2/P3: porównano rzeczywiste CSV, 109+109 OK, 1612/1612 identycznych masek, 46/47 kolumn identycznych w każdym wierszu, jedyne różnice w PlanningMs. Nowe układy nie są jeszcze obsługiwane przez generator.

Model sił i wszystkie metryki pozostają niezmienione. W P4 mierzyć nowe układy tym samym analizatorem, bez zmiany definicji K0 i bez wprowadzania arbitralnych progów bezpieczeństwa. Konfiguracja 6 nadal hipoteza, nie zmierzony zwycięzca.

## Wnioski P4.0

V3/6/F daje RMS 869,66 i CV 16,81%, V3/6/joint RMS 496,18 i CV 36,59%, bez wyrównania RMS 548,61 i CV 39,98%, wszystkie przy identycznym K=1072. Wyrównanie siły nie oznacza poprawy momentu. Dla ustalonych faz porównywać B=sum(F²), H=sum(M²) osobno, bez arbitralnych wag. Przy ruchu z a do b deltaB=2*(F_b-F_a+1), deltaH=(M_a-x_i)^2-M_a^2+(M_b+x_j)^2-M_b^2; dla tej samej fazy deltaB=0 i deltaH=(M_a-x_i+x_j)^2-M_a^2. Zachować niepustość dawcy. Liczyć momenty tickowo w long przed mnożeniem. Dla V3/6/F maksimum mimośrodu 399,60 mm (P3 349,65), maksymalny moment prawie bez zmian. Nie zatwierdzać fizycznego układu przed P6. W P5 porównać obie reguły i rozkład bez wyrównania; P7 ewentualne dalsze strojenie. Szczegóły P4_0.md.

## P4.1e — potwierdzenie C#

Wyniki P4.0 dla układu 6 odtworzone w C# Release, 327/327 poprawnych okresów i zgodność wszystkich 3216 masek z Python. None/Force/Joint: RMS 548,61/869,66/496,18, CV 39,98/16,81/36,59%, F=1 49/4/26. Nie zmieniać funkcji kosztu przed P5. Force jako proponowany tryb podglądu, nie wybór produkcyjny. Maksimum mimośrodu 399,60 mm; nie stanowi kwalifikacji mechanicznej. Zob. BENCHMARKS.


## Zmiana priorytetu i kolejności P5 — 2026-12-12

Decyzja użytkownika 2026-12-12: moment mimośrodowy nadrzędnym kryterium mechanicznym, równomierność siły uzupełniająca, K ograniczeniem ekonomicznym. Maksymalny |M| i RMS M badać oddzielnie; nie uzgadniano jeszcze ostatecznej hierarchii tych dwóch miar ani limitów mechanicznych. Nie mylić M z mimośrodem C=M/F. None/Force/Joint są referencjami, nie docelowym optimum. P4.2 udostępnić i zweryfikować V3 dla sześciu układów, w tym 1 w odrębnej ścieżce porównawczej; P4.3 regresja. P5A minimalizacja momentu przy stałych fazach/K (np. leksykograficzne deltaH, deltaB; badać także szczyty), P5B zmiana zestawu faz przy stałym K, P5C nowe fazy i grupowe przenoszenie operacji z budżetem dodatkowych taktów, P5D porównanie sześciu konfiguracji i fronty Pareto K/MaxAbsMoment/RmsMoment/CV, P6 wybór układu, P7 dalsze strojenie, P8 kwalifikacja. Zachować wspólną bazę K0 starego układu 1, jawnie raportować także K startowe V3 na układ. Budżety K0, K0+1,+2,+3 oraz +floor(10/20/30% K0) to próby, nie limity produkcyjne. Przy dodawaniu faz nie oceniać samego spadku RMS wskutek zwiększenia mianownika K: raportować też H=sum(M²), maksimum, czas i CV. Bez nowych solverów, nie zmieniać STD. Optymalizacja mechaniczna przed wyborem fizycznego układu, zastępuje wcześniejszą kolejność P5–P7.

## Odbiór P4.2–P4.3 — 2026-12-12

P4.2–P4.3 zakończone 2026-12-12, kod [90eaf55](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/90eaf55ec3efe913f27d32517930a2d19902b9d5). Bez zmian rdzenia PhasePackagePlanner, ProductionLogic, ProductionValidator i OptimizationBenchmark. WPF: Generator SER Auto (STD i SER/1 legacy, SER/2–6 V3) lub V3 (SER/1–6, STD nadal legacy). ShouldUsePhasePackagePlanner wspólna dla wizualizacji i skanera; ToolLayout z JSON, Force nadal domyślny porównawczo, blokady Experimental bez zmian. Użytkownik potwierdził WPF i skaner po próbach P4.2, bez osobnych logów per układ/tryb. Release: 1962/1962 OK, 20721/20721 masek i uporządkowanych faz, przesuwów, CUT i pozycji noża identycznych z ponownie uruchomionym p4_prototype.py (None sweeps=0, Force 2, Joint 2). Wszystkie okresy przeszły verify(); zgodność RMS/CV/max moment/mean i max mimośrodu z tolerancją numeryczną do 9,1e-13. Regresja P4.3: 218/218 OK, 1612/1612 masek zgodnych z P3; 46/47 kolumn identycznych w każdym wierszu, różni się tylko PlanningMs. Surowe raporty poza repozytorium. Nie kwalifikowano PLC, fizycznej prasy ani stanów przejściowych. Następny etap P5A: minimalizacja momentu przy stałych fazach/K; None, Force, Joint zachować jako referencje. Nie wybierać fizycznego układu przed P5D/P6.

Force zwiększa średni RMS względem None we wszystkich 6 układach; Joint zmniejsza średni RMS, ale nie gwarantuje zmniejszenia maksimum. Układ 6 Joint RMS 496,18, max |M| 4218,00; układ 3 Joint RMS 1034,47, max |M| 2525,25. Nie utożsamiać średniego RMS ze szczytem ani modelu jednostkowego z kwalifikacją prasy. Szczegóły BENCHMARKS.

