# P5C–P6 — wybór receptury i układu narzędzia

Stan: 2026-12-13. Kod P5C: [22ceca2](https://github.com/PawelMali/Z25023_Mostostal_Ciecie/commit/22ceca21befb4dd78b8c4fe191813d77f3955b3f). Poprzedni odbiór: [P5B.md](P5B.md).

## P5C — implementacja i odbiór
BalancedRecipeSelection i SelectRecipe w Core/BalancedPhasePlanner.cs: z istniejących kandydatów Peak i Guarded przy K…K+3 wybieramy najmniejsze K spełniające P<=próg, następnie najmniejsze (P,H,B). Guarded dodawany pierwszy, więc przy pełnym remisie w obrębie tego samego budżetu ma pierwszeństwo. Opcjonalny guardedOnly. Gdy brak wariantu spełniającego próg, zwracamy najmniejsze (P,K,H,B) z TargetReached=false; brak wszystkich kandydatów daje null. Brak osiągnięcia progu nie jest dowodem niewykonalności. K pochodzi z V3 Moment8, nie jest dowiedzionym minimum globalnym. Rdzeń generowania nie zmieniony.
WPF: Balanced / Automatyczny (AutoTarget), edytowalny próg 1750 w XAML (decyzja użytkownika; poprzednia wartość badawcza 1748,25), automatyczne generowanie pełnej puli do +3, informacja o osiągniętym P i K. Jeżeli TargetReached=false, komunikat z najlepszym P i budżetem, bez akceptacji receptury w trybie automatycznym. Tryby ręczne Peak/Guarded i +0…+3 zachowane. Auto generatora SER nadal działa jak przed P5C; Balanced oraz AutoTarget nie stały się domyślne. STD, PLC, MachineConfig i Experimental bez zmian. Użytkownik potwierdził 25/25 Passed i działanie WPF. Na GitHub sprawdzono diff czterech plików; asystent nie kompilował. P5C.2 to analiza offline, nie nowy pomiar czasu C#.

## P5D — porównanie sześciu układów
Źródło: BalancedPhaseBenchmark.zip (6 CSV + 6 JSON, dane P5B). Ponownie odczytano wszystkie 5886 wierszy: 654 Moment8, 2616 Peak i 2307 Guarded OK, 309 Guarded NOT_FOUND. 67553 taktów, 822975 operacji w poprawnych okresach. Odtworzono selektor z kodu, w tym kolejność remisu. Jedna sztuka każdego z 109 detali; brak rzeczywistych wag zamówień. Liczby taktów dla niespełnionych progów obejmują najlepsze warianty diagnostyczne, nie zaakceptowane receptury.

| Układ | Suma K | Maks. P | Średni RMS | Średni CV % | Detale ponad 1750 |
|---:|---:|---:|---:|---:|---:|
| 1 | 1345 | 3663,00 | 1035,34 | 32,16 | 13 |
| 2 | 1312 | 3829,50 | 1159,44 | 30,04 | 34 |
| 3 | 1193 | 1554,00 | 422,64 | 24,06 | 0 |
| 4 | 1171 | 1720,50 | 481,69 | 23,36 | 0 |
| 5 | 1336 | 2114,55 | 694,28 | 29,96 | 1 |
| 6 | 1104 | 1520,70 | 239,29 | 27,66 | 0 |

Układy 3,4,6 spełniają próg we wszystkich geometriach. Każdy wykonuje 15655 operacji. Niezależnie przeliczono F i M z wszystkich 3468 wybranych masek tych trzech układów, pełna zgodność z CSV (ramię w tickach 3330*i-51615+555 dla SER, bez offsetu dla STD, fizyczne bity 0…31).

| Wskaźnik | Układ 3 | Układ 4 | Układ 6 |
|---|---:|---:|---:|
| H [mln jednostek modelowych²] | 276,0888 | 365,6258 | 138,0563 |
| Mediana abs(M) | 122,10 | 194,25 | 44,40 |
| P75 | 371,85 | 480,08 | 88,80 |
| P90 | 915,75 | 1065,60 | 657,12 |
| P95 | 1132,20 | 1265,40 | 949,05 |
| P99 | 1554,00 | 1709,40 | 1332,00 |
| abs(M)<=100 | 520 | 483 | 878 |
| abs(M)>1000 | 114 | 138 | 53 |
| abs(M)>1500 | 33 | 40 | 2 |
| F=1 | 6 | 0 | 12 |
| F<=3 | 16 | 5 | 30 |
| F>=29 | 20 | 23 | 16 |

Percentyle liniowo interpolowane po wszystkich taktach, średni RMS i CV po detalach. Układ 6: 79,53% taktów z abs(M)<=100, 87,05% z F=8…24 (961/1104); 93 detale K, 8 K+1, 0 K+2, 8 K+3. Wadą względem 4 są małe takty. Najwyższe P: L994/p11,1/T 1520,70 i P 1492,95 (oba +3), L300/p22,2/P 1437,45 i T 1370,85 (oba +0), L300/p11,1/P i T 1332,00 (+3). Nie mylić maksimum w wybranym okresie z najlepszym możliwym przy dowolnym K.

### Progi w obecnym C# (układ 6, K…K+3)
| Próg | Suma K | Maks. P | Niespełnione detale |
|---:|---:|---:|---:|
| 3000 | 1080 | 2630,70 | 0 |
| 2500 | 1087 | 2419,80 | 0 |
| 2000 | 1102 | 1998,00 | 0 |
| 1750 | 1104 | 1520,70 | 0 |
| 1500 | 1104 | 1520,70 | 1 |
| 1250 | 1114 | 1520,70 | 4 |
| 1000 | 1121 | 1520,70 | 4 |
| 950 | 1122 | 1520,70 | 4 |

Porównanie z P3: PackageBenchmark_SER_20261212_213826_045.csv, 109 detali, 1124 takty, maksimum 4245,75, średni RMS 2479,90. Wybór AutoTarget 1750: 1104 takty (-1,78%), P -64,18%, średni RMS -90,35%. To porównanie odmiennych układów fizycznych i generatorów, przy jednakowej wadze geometrii oraz stałym czasie taktu, nie pomiar rzeczywistego czasu produkcji. Nie mieszać z wyborem offline przy pełnym budżecie 1124 z P5B.

### P5D.3 — rozszerzenie budżetu (badanie, nie implementacja)
W rozmowie przedstawiono próbę rozszerzenia prototypu Python do K+6 dla 16 wybranych geometrii i wyniki mieszane C#/Python: przy progu 1250 zgłoszono 1122 takty i P=1243,20, przy 950 — 1134 i P=949,05. Przykład krótkiego detalu L300/p11,1/P wskazywał wzrost liczby bardzo małych taktów przy obniżaniu P. Zachowujemy to jako hipotezę i kierunek dalszych badań: poprawa może wymagać kilku dodatkowych taktów, nie przerywać po pojedynczym kroku bez poprawy. Surowe wyniki rozszerzonego eksperymentu nie zostały utrwalone w dostępnym archiwum benchmarku C# i nie były ponownie odtworzone przy tym odbiorze. Nie traktować tych liczb jako zweryfikowanego wyniku implementacji, ani jako dowodu optimum. Przed wykorzystaniem w decyzji P7.2 odtworzyć eksperyment z zapisem danych i walidacją. Obecny GenerateCandidates nadal odrzuca maxExtraCycles>3.

## P6 — decyzja użytkownika 2026-12-13
Wybrany układ 6, StdSerSerStd, fizyczne pozycje 1–8 STD, 9–24 SER, 25–32 STD (bity 8…23 SER, maska 0x00FFFF00). Docelowy kierunek: ProductionLogic dla STD, BalancedPhasePlanner z AutoTarget dla SER. Wszystkie sześć konfiguracji pozostaje w kodzie; nie zmieniamy jeszcze domyślnego generatora ani JSON. Wybór konstrukcyjny oparty na dotychczasowych wynikach względnych, bez kwalifikacji fizycznej prasy. Układy 3/4 zachowujemy jako porównawcze, a Experimental zamrażamy.

## P7 — następne kroki
P7.1: przenieść domyślną wartość badawczą 1750 do MachineConfig/machine_config.json z zachowaniem kompatybilności starych plików; nadal edytowalna w WPF; nie zmieniać algorytmu. P7.2: opcjonalny konfigurowalny limit dodatkowych taktów (proponowane MaxExtraCycles), adaptacyjne rozszerzenie tylko dla trudnych przypadków, domyślnie +3; najpierw odtworzyć badanie, rozszerzyć pule składowych i przetestować jawne ograniczenie końca, nie zakładać monotoniczności wyników. Użytkownik odłożył rozszerzenie powyżej +3 jako opcję; przed wdrożeniem uzgodnić. P7.3: zbadać takty jednostemplowe/małe w krótkich detalach. P7.4: kompromis P/H/CV i skrajne siły bez arbitralnych wag i bez utożsamiania progu badawczego z limitem prasy. P7.5: końcowy benchmark układu 6. P8: regresja STD, kwalifikacja PLC, mechaniki, końcowa decyzja o domyślnym generatorze i ewentualne wydzielenie Experimental. Bez nowych solverów i bez zmian .slnx.
