# Uniwersalna przeglądarka plików

**Autor:** Piotr Sikora  
**Wersja:** 0.07  
**Status:** Wersja demonstracyjna – w trakcie rozwoju

## 1. Opis projektu

Uniwersalna przeglądarka plików jest aplikacją desktopową
przeznaczoną do przeglądania zawartości katalogów i plików
w systemie Windows.

Celem projektu jest umożliwienie użytkownikowi szybkiego
podglądu dokumentów bez konieczności uruchamiania osobnych
programów dla każdego formatu pliku.

Aplikacja została zaprojektowana z myślą o przyszłym
wykorzystaniu w środowisku firmowym.

## 2. Zastosowane technologie

- Język programowania: C#
- Platforma: .NET 10
- Interfejs graficzny: WPF
- Definiowanie interfejsu: XAML
- Środowisko programistyczne: Visual Studio
- Kontrola wersji: Git
- Repozytorium: GitHub
- Zarządzanie pakietami: NuGet
- Obsługa PDF: Microsoft WebView2

## 3. Aktualne funkcjonalności

### Eksplorator plików

- Wyświetlanie dostępnych dysków.
- Hierarchiczne drzewo katalogów.
- Asynchroniczne wczytywanie katalogów i plików.
- Filtrowanie plików i katalogów ukrytych oraz systemowych.
- Obsługa braku uprawnień do katalogów.
- Sortowanie alfabetyczne.
- Wyświetlanie nazw, rozszerzeń, rozmiarów i dat modyfikacji.
- Kolorowe ikony kategorii plików.
- Regulowana szerokość paneli aplikacji.
- Automatyczny podgląd po wybraniu pliku.

### Pliki tekstowe

Obsługiwane rozszerzenia:

TXT, LOG, INI, MD, CS, SQL, HTML, CSS, JS, JSON,
XML, XAML, PY.

- Wyświetlanie zawartości tekstowej.
- Tryb tylko do odczytu.
- Obsługa kodowania UTF-8 i kodowań rozpoznawanych przez BOM.
- Zaznaczanie i kopiowanie tekstu.
- Przewijanie pionowe i poziome.
- Wyświetlanie kodu źródłowego bez jego wykonywania.

### Pliki graficzne

Obsługiwane rozszerzenia:

JPG, JPEG, PNG, BMP, GIF, TIF, TIFF, ICO.

- Automatyczne dopasowanie obrazu do panelu.
- Zachowanie proporcji obrazu.
- Powiększanie i pomniejszanie.
- Powiększanie za pomocą Ctrl i rolki myszy.
- Przesuwanie obrazu za pomocą myszy.
- Obracanie obrazu o 90 stopni.
- Przywracanie początkowego widoku.
- Wyświetlanie rozdzielczości obrazu.

### Dokumenty PDF

- Wyświetlanie dokumentów wielostronicowych.
- Przechodzenie pomiędzy stronami.
- Powiększanie i pomniejszanie.
- Obracanie stron.
- Dopasowanie dokumentu do panelu.
- Wyszukiwanie tekstu.
- Przesuwanie środkowym przyciskiem myszy.
- Drukowanie.
- Wyświetlanie właściwości dokumentu.
- Obsługa lokalnych dokumentów bez dostępu do internetu.

## 4. Architektura programu

Projekt wykorzystuje zasady programowania obiektowego.

### Hermetyzacja

Dane i mechanizmy wewnętrzne klas są chronione
za pomocą prywatnych pól i metod.

### Abstrakcja

Interfejs IFileViewer określa wspólny kontrakt
dla przeglądarek poszczególnych formatów.

Klasa abstrakcyjna FileViewer udostępnia wspólne
elementy i zachowania klas pochodnych.

### Dziedziczenie

Klasy TextViewer, ImageViewer i PdfViewer
dziedziczą po klasie abstrakcyjnej FileViewer.

### Polimorfizm

Główne okno aplikacji wykorzystuje wspólny interfejs
IFileViewer do obsługi różnych typów przeglądarek.

Każda przeglądarka posiada własną implementację
metody OpenFileAsync().

### Wzorzec projektowy Simple Factory

Klasa FileViewerFactory odpowiada za tworzenie
odpowiedniego obiektu przeglądarki na podstawie
rozszerzenia wybranego pliku.

## 5. Struktura projektu

    PrzegladarkaPlikow/
    |
    |-- Interfaces/
    |   |-- IFileViewer.cs
    |
    |-- Models/
    |   |-- FileInformation.cs
    |
    |-- Services/
    |   |-- FileExplorer.cs
    |   |-- FileViewerFactory.cs
    |
    |-- Viewers/
    |   |-- FileViewer.cs
    |   |-- TextViewer.cs
    |   |-- ImageViewer.cs
    |   |-- PdfViewer.cs
    |
    |-- App.xaml
    |-- App.xaml.cs
    |-- AssemblyInfo.cs
    |-- MainWindow.xaml
    |-- MainWindow.xaml.cs
    |-- PrzegladarkaPlikow.csproj
    |-- README.md

## 6. Bezpieczeństwo

Aplikacja jest projektowana jako narzędzie
przeznaczone do przeglądania plików.

Zastosowane mechanizmy:

- Odczyt plików tekstowych i graficznych bez prawa zapisu.
- Brak uruchamiania plików wykonywalnych.
- Brak wykonywania wyświetlanego kodu źródłowego.
- Uwzględnianie uprawnień systemu Windows.
- Obsługa wyjątków podczas odczytu plików.
- Anulowanie nieaktualnych operacji podglądu.
- Ograniczenia rozmiaru odczytywanych plików.
- Wstępna kontrola nagłówka dokumentów PDF.
- Blokowanie zewnętrznej nawigacji w WebView2.
- Blokowanie pobierania plików w WebView2.
- Ukrycie narzędzi zapisywania dokumentów PDF.
- Zwalnianie zasobów po zakończeniu podglądu.

Przed wdrożeniem produkcyjnym wymagane są dalsze
testy bezpieczeństwa i zgodności ze środowiskiem firmy.

## 7. Programowanie asynchroniczne

Aplikacja wykorzystuje mechanizmy:

- async i await
- Task
- Task.Run
- CancellationToken
- CancellationTokenSource

Mechanizmy te pozwalają ograniczyć blokowanie
interfejsu użytkownika podczas odczytu danych.

## 8. Wymagania systemowe

- Windows 10 lub Windows 11 zgodny z .NET 10.
- Architektura x64 dla opublikowanej wersji programu.
- Microsoft Edge WebView2 Runtime do obsługi PDF.

Wersja dystrybucyjna została opublikowana w trybie
Self-contained, dlatego nie wymaga osobnej instalacji
środowiska .NET ani programu Visual Studio.

## 9. Uruchomienie aplikacji

W celu uruchomienia wersji dystrybucyjnej należy
skopiować cały folder opublikowanej aplikacji,
a następnie uruchomić:

    PrzegladarkaPlikow.exe

Nie należy usuwać bibliotek DLL ani pozostałych
plików wymaganych przez aplikację.

## 10. Biblioteki zewnętrzne

Microsoft.Web.WebView2

- Wersja pakietu: 1.0.4370.26
- Producent: Microsoft
- Przeznaczenie: podgląd dokumentów PDF

Dokumentacja:

https://learn.microsoft.com/microsoft-edge/webview2/

Pakiet SDK i środowisko WebView2 Runtime podlegają
odrębnym warunkom licencyjnym.

## 11. Aktualne ograniczenia

- Maksymalny rozmiar pliku tekstowego: 2 MiB.
- Maksymalny rozmiar pliku graficznego: 50 MiB.
- Maksymalna rozdzielczość obrazu: 24 megapiksele.
- GIF: wyświetlanie pierwszej klatki.
- TIFF: wyświetlanie pierwszej strony.
- Brak pełnej obsługi starszych kodowań tekstu.
- Brak osobnego narzędzia rączki w podglądzie PDF.
- Brak obsługi dokumentów Word, Excel i PowerPoint.

## 12. Plan dalszego rozwoju

- Obsługa dokumentów Word.
- Obsługa arkuszy Excel.
- Obsługa prezentacji PowerPoint.
- Wyszukiwanie i filtrowanie plików.
- Sortowanie według wybranych kolumn.
- Ulubione katalogi.
- Historia ostatnio otwieranych dokumentów.
- Obsługa kart dokumentów.
- Motywy kolorystyczne.
- Zapamiętywanie ustawień użytkownika.
- Rozbudowa obsługi dysków sieciowych.
- Instalator aplikacji.
- Dalsze testy bezpieczeństwa i wydajności.

## 13. Historia wersji

| Wersja | Zakres zmian |
|--------|--------------|
| 0.01 | Podstawowy interfejs aplikacji |
| 0.02 | Eksplorator dysków i katalogów |
| 0.03 | Ikony i filtrowanie katalogów |
| 0.04 | Lista plików i informacje o plikach |
| 0.05 | Architektura obiektowa i podgląd tekstu |
| 0.06 | Podgląd obrazów i narzędzia graficzne |
| 0.07 | Obsługa PDF i wersja demonstracyjna |

## 14. Status projektu

Projekt jest rozwijany etapami.

Wersja 0.07 została skompilowana, opublikowana
i przetestowana na komputerze deweloperskim.

Aktualna wersja jest przeznaczona do prezentacji
oraz konsultacji technicznej przed dalszą rozbudową.

Nie jest jeszcze wersją zatwierdzoną do wdrożenia
produkcyjnego.