# Model obciążenia narzędzia — ścieżka P

**Obowiązuje na gałęzi `Seratacja-Pakiety` od 2026-12-10.** Baza: `Seratacja-BalanceTool`, commit `f9b53c918803240a0fb7d5bc329a9c0e7873e84b`. Etapy M są zamrożone po M4B.2; M4B.3 i dalsze nie są zadaniami tej gałęzi.

## Cele

Poprawność technologiczna bezwzględna. Mechaniczny priorytet: ograniczenie momentu mimośrodowego, koncentracji siły na modułach i zmienności łącznego obciążenia pomiędzy taktami. Liczba taktów jest ograniczeniem ekonomicznym, nie nadrzędnym celem; bez dowodu minimum, bez optymalizacji zużycia stempli. Wagi i hierarchia między wskaźnikami mechanicznymi wymagają późniejszego uzgodnienia. Najpierw pomiary.

## Model względny

Dla każdego aktywnego bitu i używać x_i z GetPhysicalPunchPosition, uwzględniając offset SER. Przyjmujemy fSTD=fSER=1 jako hipotezę porównawczą (siły porównywalne), nie pomiar w N. Dla taktu t: F_t = suma f_i; M_t = suma f_i*x_i; C_t = M_t/F_t (dla F_t>0; dla pustej maski nieokreślone); F_t,j = suma sił w module j; D_t = suma po 4 modułach (F_t,j - F_t/4)^2. D_t mierzy koncentrację między modułami, nie naprężenia. Sam C_t nie odróżnia ciężkiego i lekkiego uderzenia; raportować również M_t. Gilotyna na początku nie jest wliczana, jawnie oznaczyć w raporcie; kwalifikacja wymaga danych o sile i miejscu jej działania, charakterystyce prasy oraz dopuszczalnym mimośrodzie.

Okres: średnia/min/max F, odchylenie populacyjne F i CV=odchylenie/średnia, max |M|, RMS M, średnia i max |C|, średnia D oraz max D (ModuleImbalanceMean/Max), liczba pojedynczych uderzeń. Raportować także sumy sił modułów i liczbę taktów, nie kompensować przeciwnych momentów. Przy zmiennym K nie porównywać samego B=sum(F^2); F i D są zależne od wielkości taktu, więc dodatkowo raportować średnią D/F^2 dla F>0 jako względną koncentrację, bez automatycznego uznawania czterech równych modułów za mechanicznie optymalne. Porównywać kompromisy K, moment, koncentracja, zmienność i wydajność.

## Konfiguracje narzędzia

S=SER, W=STD. Cztery moduły po osiem, nominalne środki -399,6; -133,2; +133,2; +399,6 mm. Dla SER offset +5,55 mm przy założeniu niezmienionej geometrii. Badamy S–S–W–W (obecna), W–W–S–S, S–W–S–W, W–S–W–S, S–W–W–S, W–S–S–W. Dwa symetryczne układy mają geometryczne środki SER +5,55 i STD 0 mm przy pełnym wykorzystaniu obu modułów; nie gwarantuje to symetrycznych rzeczywistych masek. W–S–S–W jest hipotezą preferowaną dla dominującej seratacji, nie wynikiem pomiarów. Sprawdzić wykonalność fizycznego przestawienia, prowadzenie materiału, offset oraz ograniczenia mechaniczne przed rekomendacją zmiany narzędzia. P5 użyje wspólnego mapowania typu stempla, nie dwóch ciągłych zakresów indeksów.

## Budżet liczby taktów i porównanie

K0 = poprawny bazowy plan pakietowy po P0C dla aktualnego narzędzia; Kmax = K0, K0+1, K0+2, K0+3 i K0+floor(p*K0) dla p=10%, 20%, 30% (usunąć powtórzenia). To budżety do eksperymentu, nie zatwierdzone limity produkcyjne. K0 wspólny dla wszystkich układów danego detalu. Porównywać niezdominowane rozwiązania w przestrzeni K i metryk obciążenia. Dla nominalnego czasu 2,01 s wydajność = 3600/(2,01*K) szt./h bez przestojów; używać rzeczywistej wartości CycleTimeSeconds z konfiguracji.

## Realizacja

P0B separacja kodu; P0C wymuszenie limitu cyklicznego; P1 niezależny ToolLoadAnalyzer; P2 pomiar bazowy i WPF; P3 przesuwanie pakietów; P4 elastyczne pakiety i budżety; P5 moduły; P6 porównanie; P7 wybór; P8 walidacja. Szczegóły w ROADMAP. Zachować dokładność 0,01 mm, maski PLC, dokładne wykonanie wszystkich operacji, dodatnie przesuwy <= MaxDisplacement, niepuste takty i dokładnie jedno zsynchronizowane cięcie. Brak planu jawny. Nie rozwijać solverów.

Stan po P0C: kod [d870099](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/d8700991184afb841cda0e79cc6e3543f64b3a5c), 218/218 poprawnych okresów w benchmarku. P1 do rozpoczęcia. Analizator niezależny od generatora, na początku stały podział 4×8 dla narzędzia 32-bitowego. P1.1: jedna maska; pusta maska ma F=M=D=0, C i D/F² nieokreślone (null); nie traktować jej jako poprawnego taktu produkcyjnego. P1.2: agregaty wyłącznie niepustych taktów poprawnego okresu, odrzucić pusty okres lub pustą maskę w okresie, nie pomijać niepoprawnych taktów po cichu. Używać rzeczywistych współrzędnych z MachineConfig i nie liczyć gilotyny w modelu względnym. P1.3: wybrane ręcznie sprawdzalne przykłady. Nie zmieniać generatora ani WPF w P1.
