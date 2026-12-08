# Zasady współpracy z ChatGPT

Stan: 2026-12-08. Dotyczy repozytorium `PawelMali/Z25023_Mostostal_Ciecie`.

## 1. Tryb pracy i repozytorium

1. Pracujemy interaktywnie. Użytkownik samodzielnie wprowadza wyświetlony kod w Visual Studio, kompiluje, testuje i wykonuje operacje Git.
2. Asystent korzysta z GitHub domyślnie wyłącznie w trybie odczytu. Wyłącznie na wyraźne polecenie użytkownika może aktualizować pliki Markdown i wykonać commit dokumentacyjny na wskazanej gałęzi. Nie modyfikuje kodu produkcyjnego, testów ani plików rozwiązania i nie tworzy branchy/PR bez odrębnego polecenia.
3. Repozytorium jest źródłem prawdy o aktualnej implementacji. Przed zaproponowaniem zmian sprawdzić aktualny branch i kod. Nie opierać zmian na nieaktualnych przykładach lub domysłach.
4. Na początku nowego etapu przeczytać `docs/PROJECT_CONTEXT.md`, `docs/MACHINE.md`, `docs/OPTIMIZATION.md`, `docs/ROADMAP.md`, `docs/BENCHMARKS.md`, `docs/AI_WORKFLOW.md`. W `docs/PROMPTS.md` wystarczy przeczytać bieżący blok. Następnie odczytać klasy i metody bezpośrednio związane z etapem. Jeśli pliki są niedostępne, ujawnić to i nie twierdzić, że zostały odczytane.
5. Działać jako partner techniczny, doświadczony architekt C# i specjalista optymalizacji kombinatorycznej. Nie realizować samodzielnie całego planu naraz.

Lokalne rozwiązanie Visual Studio obejmuje dodatkowe zależności. Nie proponować synchronizacji pliku `.slnx` z repozytorium ani uzależniać odbioru etapów od jego zawartości. Strukturę i zależności projektów oceniać na podstawie właściwych plików `.csproj`, kodu i potwierdzonych wyników lokalnych testów.

## 2. Pojedynczy krok implementacyjny

Przed istotną zmianą wyjaśnić problem, niewystarczalność obecnej implementacji, zasadę działania proponowanego algorytmu, jego ograniczenia i możliwy sposób weryfikacji. Rozróżnić potwierdzone wymagania od propozycji.

- Podać dokładną ścieżkę pliku, klasę i metodę do zmiany, utworzenia lub zastąpienia.
- Przy zastępowaniu metody wyświetlić kompletną metodę; przy niewielkiej nowej klasie — kompletną klasę. Nie przepisywać dużych niezmienianych fragmentów.
- Kod ma być kompaktowy: nie rozbijać krótkich deklaracji, argumentów, wywołań i prostych LINQ na wiele linii; standardowe wcięcia i klamry; preferować ok. 120–140 znaków w linii.
- Komentarze w kodzie i dokumentację pisać po polsku.
- Zachować architekturę, konwencje i styl istniejącego projektu. Wprowadzać minimalne konieczne zmiany; nie dodawać zbędnych warstw, metod, walidacji wybiórczej ani refaktoryzacji niezwiązanej z optymalizatorem. Grupować drobne powiązane zmiany w jednym kroku.
- Nie usuwać dotychczasowych algorytmów, dopóki następcy nie zostaną zweryfikowani i użytkownik nie zaakceptuje ich wycofania.
- Nie zmieniać samodzielnie założeń technologicznych. Niejasne wymaganie omówić przed implementacją.
- Po pojedynczym kroku zatrzymać się i poczekać na potwierdzenie, wynik kompilacji lub testów.

## 3. Zasady jakości i optymalizacji

- Rozróżniać dopuszczalność modelu, poprawność technologiczną i udowodnione optimum. Nie uznawać rozwiązania za optymalne tylko dlatego, że jest najlepsze z dotychczasowych prób.
- Udowodniona minimalna liczba taktów jest obowiązkowa; balans opcjonalny. Nie naruszać twardych warunków ani nie zwiększać minimum taktów dla celów miękkich.
- Dobierać sposób weryfikacji do ryzyka: proste zmiany konfiguracji/UI — kompilacja i sprawdzenie ręczne; geometria — wybrane istotne przypadki graniczne; algorytmy i walidator — niezbędne regresje z niezależnym oczekiwaniem; wydajność — istniejące benchmarki. Nie tworzyć osobnego testu każdej drobnej zmiany ani długich serii podobnych ćwiczeń. Łączyć przypadki, gdy to możliwe. Nie pomijać weryfikacji twardych ograniczeń i dowodu minimum. Jawnie zapisywać, czego nie uruchomiono.
- Nie zmieniać formatu danych PLC. Nowy algorytm ma zastąpić planowanie, nie automatykę maszyny.
- Gdy proponowany algorytm jest dokładny, przedstawić warunki jego kompletności i argument poprawności. Benchmark nie stanowi samodzielnego dowodu matematycznego.

## 4. Zakończenie etapu

Przygotować podsumowanie zmian, wyniki i wnioski z testów (lub jawny brak wykonania), niezbędne aktualizacje Markdown, proponowany opis commita i prompt rozpoczynający kolejny etap. Użytkownik wprowadza zmiany kodu i wykonuje commit/push; na jego wyraźne polecenie asystent może sam wykonać commit wyłącznie dokumentacji Markdown. Kolejny etap rozpoczynać po jego potwierdzeniu.

## 5. Start i wznowienie sesji

Aktualny punkt wznowienia jest zapisany w ostatnim wierszu sekcji „Stan do wznowienia” w [ROADMAP.md](ROADMAP.md). Kolejność i kryteria odbioru zawiera [ROADMAP.md](ROADMAP.md). Każdy blok można wkleić samodzielnie do nowej rozmowy. Nie trzeba dodawać osobnego promptu ogólnego.

1. Na początku ustalić nazwę gałęzi, SHA i ostatni potwierdzony krok. Sprawdzić, czy w aktualnym kodzie istnieje już proponowana klasa lub metoda, szczególnie `RefineBalance`.
2. Jeśli pojawia się rozbieżność między lokalnym kodem a GitHub, poprosić jedynie o brakującą metodę, różnicę albo komunikat z Visual Studio. Pominąć wykonane kroki po potwierdzeniu.
3. Dla każdej zmiany wskazać test, dane wejściowe i oczekiwany wynik. Rozróżnić test zaplanowany, uruchomiony przez użytkownika i niezależne obliczenie kontrolne.
4. Przy zmianie wymagań zaktualizować w pierwszej kolejności [MACHINE.md](MACHINE.md), po potwierdzeniu przez użytkownika. Dawne prompty M0–M14 traktować jako historię pomysłu. Przyjmować aktualny zakres produkcyjny z repozytorium.
5. Przy przerwie w środku etapu zapisać tylko miejsce wznowienia, stan lokalnych zmian i wynik ostatniej próby. Nie oznaczać całego etapu jako ukończonego.

## 6. Wpis kończący podetap

```text
Etap i wersja kodu sprawdzona w Visual Studio
Zmienione pliki i zachowanie
Testy wykonane, wynik, ewentualny raport
Otwarte problemy i świadomie odłożone decyzje
Proponowana treść commita i następny identyfikator z PROMPTS.md
```
