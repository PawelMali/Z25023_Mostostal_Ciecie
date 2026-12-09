# M4 — matematyczne balansowanie obciążenia (plan badawczy)

Stan 2026-12-09: jeszcze nie rozpoczęto implementacji. M3A.4 zakończony w ograniczonym zakresie: [bazowy Release](benchmarks/README_M3A4.md), [commit archiwum 7eb3397](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/7eb339707c17f3253c4565131ff6a46c885e68e5). 436/436 P0/P1, 218/218 zgodnych K, brak przekroczeń 2 s; Hybrid maks. 235,328 ms STD i 3,682 ms SER, 157/218 przypadków bez CP-SAT. Pojedyncze serie, nie gwarancja wydajności. Kod produkcyjny bez zmian.

Uzgodniona kolejność: M3A.4 (bazowy Release, zakończony) → M4A.1 → M4A.2 → M4B.1–M4B.5 → M3B.1 → M3B.2 → M5A/M5B → M6. Szczegółowe profilowanie, powtórzenia i decyzje wydajnościowe po wdrożeniu balansu; nie rozwijać minimalizacji K bez zmierzonej potrzeby. Przed M4B uzgodnić eksperymentalny ograniczony budżet balansu i zachowanie planu bazowego, produkcyjny wspólny termin/anulowanie w M3B.1. Cel całego procesu <2 s bez zmian; P0/P1 obowiązkowe, dowód optimum balansu opcjonalny.

## Cel technologiczny i kontrakt

Hybrid najpierw znajduje wykonalny harmonogram o udowodnionej minimalnej liczbie taktów K. Balansowanie optymalizuje wyłącznie harmonogramy tej samej instancji z dokładnie K niepustymi taktami, każdym wymaganym otworem raz, poprawnymi fizycznymi stemplami, cyklicznym Dmax i dokładnie jednym prawidłowym cięciem. P0 musi zostać sprawdzone ponownie; zachowanie K w tej samej instancji zachowuje dowód P1. Timeout, brak poprawy lub nieprawidłowy wynik etapu opcjonalnego nie zastępuje poprawnego planu bazowego; błędy są raportowane, nie mylone z niewykonalnością. Bez P1 nie wydawać receptury. Brak dowodu balansu nie blokuje produkcji.

Siły STD/SER przyjmujemy jako porównywalne; liczba aktywnych stempli jest przybliżeniem obciążenia, nie obliczeniem naprężeń prasy. Nie stosować celu zużycia stempli ani arbitralnego minimum 8. Najważniejsze równomierność łącznego obciążenia STD+SER oraz unikanie małych taktów; centrowanie sił drugorzędne. Kolejność/definicja dodatkowych miar do uzgodnienia w M4A.1. Nie zmieniać wymagań technologicznych na podstawie samej matematyki.

## M4A.1 — funkcja kosztu

Kandydat na główną miarę B=Σ n_i², gdzie n_i=STD_i+SER_i. Przy N=Σ n_i i stałym K minimalizuje wariancję; równoważne minimalizacji Σ(K*n_i−N)². Przeniesienie jednej operacji z obciążenia a do b daje zmianę kosztu 2(b−a+1). Nie gwarantuje maksymalizacji najmniejszego taktu przy dowolnych ograniczeniach, więc raportować minimum, rozstęp, liczbę taktów jednostemplowych i ≤3 tylko diagnostycznie; ustalić czy potrzebne jest osobne kryterium najlżejszego taktu. Symetrię badać osobno, np. bezwzględny moment sumy pozycji aktywnych stempli względem środka (z fizycznym offsetem SER), nie traktować jej automatycznie jako separowalnego kosztu przepływu. Uzgodnić leksykograficzną kolejność celów przed zmianą kodu.

Dotychczasowe FixedPhaseBalancer i CpSatReferenceOptimizer korzystają z innej punktacji (osobne rozstępy rodzajów i kary za małe samodzielne pakiety). Zachować je historycznie jako punkt odniesienia; do porównania dokładności MCF z CP-SAT stworzyć spójny model nowego celu, nie porównywać różnych funkcji ani starych pól BalanceScore/MinimumBalance bez jawnej definicji. Nie deklarować starego BalanceOptimal jako dowodu nowego celu.

## M4A.2 — dolne granice

Dla N operacji i K taktów q=floor(N/K), r=N mod K. LB(N,K)=(K−r)q²+r(q+1)². Jest to dolna granica globalna, niezależna od geometrii: jeśli a>=b+2, transfer 1 zmniejsza sumę kwadratów. Osiągnięcie LB przez wykonalny plan o K dowodzi optimum B; nie dowodzi optimum pozostałych kryteriów.

Dla operacji o danej klasie reszty r0=(operationX+firstPhysicalPunchX) mod gcd(T,h) wszystkie dopuszczalne fazy należą do tej klasy. Uwaga: fizyczny offset SER musi być uwzględniony. Dekompozycja może być dodatkowo wzmocniona komponentami grafu operacje–kandydaci. Przy ustalonych fazach i k_r przypisanych każdej klasie, koszt i przypisania rozdzielają się; Σ LB(N_r,k_r) jest dolną granicą dla tego podziału, nie zawsze globalną. Aby otrzymać globalną granicę dla K, zminimalizować sumę po wszystkich dopuszczalnych liczbach k_r, Σ k_r=K, b_r<=k_r<=N_r, gdzie b_r jest udowodnioną dolną granicą (np. pokrycie łuków, pojemność); prosty DP po klasach i liczbie taktów. Nie wymuszać podziału z aktualnego rozwiązania w dowodzie globalnym; pominięcie Dmax/cięcia daje relaksację, nie dowód wykonalności. Wzmocnić tylko uzasadnionymi ograniczeniami. Porównać granice na 218 etykietach i małych enumeracjach.

## M4B.1 — Minimum Cost Flow dla ustalonych faz

Model dokładny dla B przy ustalonych fazach. Węzły: źródło → każda operacja (1) → dostępny slot (faza, fizyczny PunchIndex) → takt → ujście. Łuki operacja–slot pochodzą z rzeczywistych OperationAssignment wraz z CycleOffset; pojemność slotu 1 zapobiega konfliktom. Strefy STD/SER i pozycje narzędzi wynikają z legalnych kandydatów; dla każdego taktu 1<=n<=MaxPunches. Wymusić całkowity przepływ N, całkowitoliczbowe pojemności. Dolna granica jednego przepływu na takt jest obowiązkowa; zastosować standardową transformację dolnych ograniczeń na bilanse węzłów, np. ustawić pierwszy łuk kosztu 1 jako obowiązkowy i uwzględnić koszt stały K, pozostałe jednostkowe łuki mają koszty 3,5,...,2C−1. Koszt pierwszych n jednostek wynosi n². Nie zastępować dolnej granicy przypadkowym układem przepływu. Dopuszczalny oryginalny plan zapewnia istnienie przepływu; jeśli algorytm nie znajdzie go, zgłosić problem. OR-Tools MinCostFlow C# (zweryfikować API z bieżącą wersją) albo własny prosty algorytm, jeśli uzasadnione. Nie używa CP-SAT. Odtworzyć pełne przypisania i walidować P0 oraz K. Zachować fazy, IsCutActive i położenie noża. Rozwiązywać niezależne komponenty jeśli daje korzyść. Dowód optimum tylko dla ustalonych faz; globalny dowód B wyłącznie po osiągnięciu poprawnej globalnej LB albo pełnym dowodzie.

## M4B.2 — testy i benchmark MCF

Małe niezależne enumeracje, w tym konflikt slotu, niepustość, łańcuch przeprzypisań, SER i wrap. CP-SAT z identycznym nowym celem B, tymi samymi ustalonymi fazami i ograniczeniami jako referencja: porównać B, P0, K i dowód optimum, osobno timeouty. Raportować 218 etykiet STD/SER, procent osiągnięcia LB globalnej/klasowej i optimum ustalonych faz, poprawę B, min/max obciążenia, liczbę taktów 1 i ≤3, czasy i źródła dowodu. Bazowe raporty [README_M3A4](benchmarks/README_M3A4.md). Nie twierdzić, że MCF będzie szybsze, zanim zmierzymy. Jeśli brak korzyści — uprościć, nie mnożyć silników.

## M4B.3 — alternatywne fazy bez CP-SAT

Roboczo ModularPhaseSearch: ruch jednego taktu w klasie reszty o indeks modularny (skok 33,3 mm z wrap) lub zamiana na inny dopuszczalny punkt. Weryfikować unikalność faz, pokrycie wszystkich operacji, niepuste takty, Dmax w fizycznej kolejności cyklicznej i istnienie cięcia (w razie potrzeby wybór innego taktu/noża). Używać szybkich filtrów pokrycia/łuków i LB przed MCF. MCF dokładnie równoważy każde wykonalne rozpatrzone ustawienie. Zachowywać najlepszy plan, nie pogarszać uzgodnionych miar. Lokalna zmiana faz to heurystyka; może utknąć w minimum lokalnym lub nie obejmować zmiany k_r. Jeżeli osiągnięto globalną LB, przerwać. Ograniczony budżet, unikać pełnego kosztownego przeglądu bez potrzeby. Dalsze warianty, np. zamiany dwóch faz lub zmiana podziału k_r, tylko gdy analiza pokaże sens.

## M4B.4 — programowanie dynamiczne (warunkowy eksperyment)

Sprawdzić własność uporządkowanych bloków operacji w liniowym przypadku równych długości łuków, oddzielnie STD/SER. Potencjalny stan: liczba obsłużonych operacji obu typów, takty, ostatnia faza. Dowód wymiany wymaga m.in. odpowiedniego uporządkowania przedziałów i braku dodatkowych konfliktów slotów. Wrap, różne długości, współistnienie wielu klas, Dmax w fizycznym (nie modularnym) porządku, cięcie i niepustość mogą uniemożliwić prosty DP. Nie deklarować dokładności przed dowodem i enumeracją. Podetap można świadomie pominąć po MCF i lokalnym przeszukiwaniu, gdy brak mierzalnej potrzeby.

## M4B.5 — integracja

Hybrid → poprawny plan K/P1 → granice B → MCF → stop jeśli dowiedzione optimum B; inaczej ograniczone przeszukiwanie faz → opcjonalny globalny CP-SAT z nowym celem, pełnym Dmax i K, tylko przy uzasadnionej korzyści i czasie → ponowna walidacja P0. Jeżeli balans wyłączony, zachować bieżącą ścieżkę. Rozdzielić flagi dowodu K, optimum B przy ustalonych fazach, globalnego optimum B i dodatkowych kryteriów; nie wykorzystywać starych flag bez aktualizacji kontraktu. Ostateczny budżet, profil i polityka anulowania M3B.1/2 po M4. Zachować prosty wariant bazowy i pełną referencję. Nie modyfikować PLC/WPF produkcyjnego przed M5.

## Kryteria decyzji

Dla każdego podetapu: rzeczywiste dane, jawne ograniczenia dowodu, pojedynczy logiczny krok w VS, testy przed kolejnym. Nie obiecujemy odsetka przypadków bez CP-SAT ani globalnego optimum B, zanim pomiary/dowody to potwierdzą. Cel: znacząco ograniczyć użycie CP-SAT przy balansowaniu, ale nie kosztem P0/P1 i całkowitego czasu <2 s.
