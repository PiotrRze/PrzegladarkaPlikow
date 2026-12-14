# Uniwersalna przeglądarka plików

**Autor:** Piotr Sikora  
**Wersja:** 0.08  
**Status:** Wersja rozwojowa – w trakcie rozwoju

## 1. Opis projektu

Uniwersalna przeglądarka plików jest aplikacją desktopową
przeznaczoną do przeglądania zawartości katalogów i plików
w systemie Windows.

Celem projektu jest umożliwienie użytkownikowi szybkiego
podglądu dokumentów bez konieczności uruchamiania osobnych
programów dla każdego formatu pliku.

Aplikacja została zaprojektowana z myślą o przyszłym
wykorzystaniu w środowisku firmowym.

Na obecnym etapie aplikacja posiada zaimplementowaną
obsługę 24 rozszerzeń plików.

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
- Obsługa Word: LibreOffice Headless
- Konwersja dokumentów: System.Diagnostics.Process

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

### Pliki tekstowe i programistyczne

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

Obsługiwane rozszerzenie: PDF.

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

### Dokumenty Microsoft Word

Obsługiwane rozszerzenia: DOC, DOCX.

- Podgląd dokumentów za pomocą LibreOffice.
- Konwersja dokumentów do tymczasowego formatu PDF.
- Wyświetlanie dokumentów wielostronicowych.
- Wyświetlanie tabel, obrazów i formatowanego tekstu
  w zakresie możliwości mechanizmu konwersji.
- Obsługa polskich znaków.
- Powiększanie i pomniejszanie dokumentów.
- Wyszukiwanie tekstu.
- Drukowanie przekonwertowanych dokumentów.
- Odczyt bez modyfikowania oryginalnego dokumentu.
- Asynchroniczna konwersja dokumentów.
- Anulowanie nieaktualnych operacji konwersji.
- Mechanizm usuwania plików tymczasowych.
- Brak konieczności instalowania Microsoft Office.
- Brak konieczności uruchamiania interfejsu LibreOffice.

Dokumenty Word są konwertowane do PDF i wyświetlane
za pomocą istniejącej klasy PdfViewer.

Na obecnym etapie wymagany jest zainstalowany LibreOffice.

Testowana wersja LibreOffice: 26.8.3.1.

Podgląd dokumentów DOCX został potwierdzony
na rzeczywistych dokumentach wielostronicowych.

### Podsumowanie obsługiwanych formatów

| Kategoria | Rozszerzenia | Liczba |
|-----------|--------------|--------|
| Tekstowe i programistyczne | TXT, LOG, INI, MD, CS, SQL, HTML, CSS, JS, JSON, XML, XAML, PY | 13 |
| Graficzne | JPG, JPEG, PNG, BMP, GIF, TIF, TIFF, ICO | 8 |
| Dokumenty PDF | PDF | 1 |
| Dokumenty Word | DOC, DOCX | 2 |
| Łącznie | | 24 |

Nie wszystkie rozszerzenia zostały jeszcze
indywidualnie przetestowane.

## 4. Architektura programu

Projekt wykorzystuje zasady programowania obiektowego.

### Hermetyzacja

Dane i mechanizmy wewnętrzne klas są chronione
za pomocą prywatnych pól i metod.

Dostęp do wybranych danych odbywa się za pomocą
publicznych właściwości i metod.

### Abstrakcja

Interfejs IFileViewer określa wspólny kontrakt
dla przeglądarek poszczególnych formatów.

Klasa abstrakcyjna FileViewer udostępnia wspólne
elementy i zachowania klas pochodnych.

### Dziedziczenie

Klasy TextViewer, ImageViewer, PdfViewer i WordViewer
dziedziczą po klasie abstrakcyjnej FileViewer.

### Polimorfizm

Główne okno aplikacji wykorzystuje wspólny interfejs
IFileViewer do obsługi różnych typów przeglądarek.

Każda przeglądarka posiada własną implementację
metody OpenFileAsync().

Dzięki temu główne okno nie musi znać szczegółów
implementacji poszczególnych przeglądarek.

### Kompozycja

Klasa WordViewer wykorzystuje obiekty klas
OfficeConverter oraz PdfViewer.

OfficeConverter odpowiada za konwersję dokumentu
Word do PDF.

PdfViewer odpowiada za wyświetlenie dokumentu PDF.

Takie rozwiązanie umożliwia ponowne wykorzystanie
istniejącego kodu bez powielania mechanizmu
wyświetlania dokumentów.

### Wzorzec projektowy Simple Factory

Klasa FileViewerFactory odpowiada za tworzenie
odpowiedniego obiektu przeglądarki na podstawie
rozszerzenia wybranego pliku.

Dodanie nowego formatu wymaga utworzenia odpowiedniej
klasy przeglądarki oraz rozszerzenia fabryki.

### Zasada pojedynczej odpowiedzialności (SRP)

Poszczególne klasy posiadają wydzielone zadania.

- FileInformation – informacje o pliku.
- FileExplorer – odczyt dysków, katalogów i plików.
- FileViewerFactory – tworzenie przeglądarek.
- TextViewer – podgląd tekstu.
- ImageViewer – podgląd obrazów.
- PdfViewer – podgląd PDF.
- WordViewer – organizacja podglądu dokumentów Word.
- OfficeConverter – konwersja dokumentów Office.
- MainWindow – obsługa interfejsu użytkownika
  i zarządzanie podglądem.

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
    |   |-- OfficeConverter.cs
    |
    |-- Viewers/
    |   |-- FileViewer.cs
    |   |-- TextViewer.cs
    |   |-- ImageViewer.cs
    |   |-- PdfViewer.cs
    |   |-- WordViewer.cs
    |
    |-- App.xaml
    |-- App.xaml.cs
    |-- AssemblyInfo.cs
    |-- MainWindow.xaml
    |-- MainWindow.xaml.cs
    |-- PrzegladarkaPlikow.csproj
    |-- README.md
    |-- THIRD_PARTY_NOTICES.txt

### Schemat dziedziczenia

    IFileViewer
         |
    FileViewer (klasa abstrakcyjna)
         |
         |-- TextViewer
         |-- ImageViewer
         |-- PdfViewer
         |-- WordViewer

### Schemat podglądu dokumentu Word

    Dokument DOC / DOCX
            |
        WordViewer
            |
      OfficeConverter
            |
    LibreOffice Headless
            |
      Tymczasowy PDF
            |
        PdfViewer
            |
     Podgląd w aplikacji

## 6. Bezpieczeństwo

Aplikacja jest projektowana jako narzędzie
przeznaczone do przeglądania plików.

### Ogólne mechanizmy bezpieczeństwa

- Odczyt plików tekstowych i graficznych bez prawa zapisu.
- Brak uruchamiania wybranych plików wykonywalnych.
- Brak wykonywania wyświetlanego kodu źródłowego.
- Uwzględnianie uprawnień systemu Windows.
- Obsługa wyjątków podczas odczytu plików.
- Anulowanie nieaktualnych operacji podglądu.
- Ograniczenia rozmiaru odczytywanych plików.
- Zwalnianie zasobów po zakończeniu podglądu.

### Bezpieczeństwo dokumentów PDF

- Wstępna kontrola nagłówka dokumentów PDF.
- Ograniczenie zewnętrznej nawigacji w WebView2.
- Blokowanie pobierania plików w WebView2.
- Ukrycie narzędzi zapisywania dokumentów PDF.
- Ograniczenie dostępu do narzędzi deweloperskich.
- Blokowanie wybranych żądań sieciowych.
- Blokowanie otwierania nowych okien przeglądarki.
- Zwalnianie zasobów WebView2 po zakończeniu podglądu.

### Bezpieczeństwo dokumentów Word

- Otwieranie oryginalnego dokumentu tylko do odczytu.
- Tworzenie oddzielnej kopii roboczej dokumentu.
- Tworzenie unikalnego folderu tymczasowego.
- Tworzenie osobnego profilu LibreOffice dla konwersji.
- Konfiguracja profilu mająca blokować wykonywanie makr.
- Konfiguracja ograniczająca aktualizację odnośników.
- Limit rozmiaru dokumentu źródłowego.
- Limit czasu pracy procesu konwersji.
- Obsługa anulowania konwersji.
- Próba zatrzymania procesu podczas anulowania.
- Sprawdzanie kodu zakończenia procesu.
- Sprawdzanie, czy utworzono wynikowy PDF.
- Mechanizm usuwania kopii roboczych i plików
  tymczasowych po zakończeniu podglądu.

Zastosowane mechanizmy ograniczają ryzyko, jednak
nie zapewniają pełnej izolacji procesów od systemu
operacyjnego ani komunikacji sieciowej.

Skuteczność blokowania makr, aktualizacji odnośników
oraz usuwania plików tymczasowych wymaga dalszych testów.

Przed wdrożeniem produkcyjnym wymagane są dalsze
testy bezpieczeństwa i zgodności ze środowiskiem firmy.

## 7. Programowanie asynchroniczne

Aplikacja wykorzystuje mechanizmy:

- async i await
- Task
- Task.Run
- CancellationToken
- CancellationTokenSource
- CreateLinkedTokenSource
- WaitForExitAsync
- CopyToAsync

Mechanizmy te pozwalają ograniczyć blokowanie
interfejsu użytkownika podczas odczytu danych
i konwersji dokumentów.

Konwersja dokumentów Word wykonywana jest
przez zewnętrzny proces LibreOffice.

Zastosowano również IDisposable, using i await using,
które pomagają zarządzać zasobami wykorzystywanymi
podczas odczytu i konwersji dokumentów.

## 8. Wymagania systemowe

- Windows 10 lub Windows 11 w wersji zgodnej z .NET 10.
- Architektura x64 dla wersji dystrybucyjnej.
- Microsoft Edge WebView2 Runtime do obsługi PDF i Word.
- LibreOffice do obsługi dokumentów Word.

Wersja dystrybucyjna 0.07 została opublikowana
w trybie Self-contained.

Przy zachowaniu tego trybu publikacji kolejna wersja
nie będzie wymagała osobnej instalacji środowiska .NET
ani programu Visual Studio.

Microsoft Office oraz Adobe Acrobat Reader
nie są wymagane.

LibreOffice jest obecnie instalowany oddzielnie
w standardowej lokalizacji:

    C:\Program Files\LibreOffice\program

Aplikacja wykorzystuje plik:

    soffice.com

Brak LibreOffice uniemożliwia podgląd dokumentów Word,
ale nie powinien wpływać na obsługę plików tekstowych,
graficznych i PDF.

Docelowo planowane jest przygotowanie instalatora
obsługującego wymagane komponenty.

## 9. Uruchomienie aplikacji

W celu uruchomienia wersji dystrybucyjnej należy
skopiować cały folder opublikowanej aplikacji,
a następnie uruchomić:

    PrzegladarkaPlikow.exe

Nie należy usuwać bibliotek DLL ani pozostałych
plików wymaganych przez aplikację.

Do obsługi dokumentów Word należy zainstalować
LibreOffice.

Oficjalna strona pobierania:

https://www.libreoffice.org/download/

Do obsługi dokumentów PDF oraz Word wymagany
jest również Microsoft Edge WebView2 Runtime.

Oficjalna strona pobierania:

https://developer.microsoft.com/en-us/microsoft-edge/webview2/

## 10. Biblioteki i komponenty zewnętrzne

### Microsoft.Web.WebView2

- Wersja pakietu: 1.0.4370.26
- Producent: Microsoft
- Przeznaczenie: podgląd dokumentów PDF

Dokumentacja:

https://learn.microsoft.com/microsoft-edge/webview2/

Pakiet SDK i środowisko WebView2 Runtime podlegają
odrębnym warunkom licencyjnym.

### LibreOffice

- Producent: The Document Foundation
- Testowana wersja: 26.8.3.1
- Przeznaczenie: konwersja dokumentów Word DOC i DOCX
  do PDF w trybie headless.

LibreOffice jest oprogramowaniem open source
udostępnianym na licencji Mozilla Public License
2.0 (MPL 2.0).

Projekt zawiera również komponenty objęte
innymi licencjami, w tym LGPL i Apache 2.0.

Dopuszczalne jest użytkowanie komercyjne zgodnie
z warunkami odpowiednich licencji.

Oficjalne informacje licencyjne:

https://www.libreoffice.org/licenses/

Oficjalna strona projektu:

https://www.libreoffice.org/

Na obecnym etapie LibreOffice jest instalowany
oddzielnie i uruchamiany jako zewnętrzny proces.

Przed dołączeniem LibreOffice do instalatora aplikacji
należy zweryfikować warunki jego redystrybucji.

Dodatkowe informacje licencyjne znajdują się w pliku:

    THIRD_PARTY_NOTICES.txt

## 11. Aktualne ograniczenia

### Pliki tekstowe

- Maksymalny rozmiar pliku: 2 MiB.
- Brak pełnej obsługi starszych kodowań tekstu.

### Pliki graficzne

- Maksymalny rozmiar pliku: 50 MiB.
- Maksymalna rozdzielczość obrazu: 24 megapiksele.
- GIF: wyświetlanie pierwszej klatki.
- TIFF: wyświetlanie pierwszej strony.

### Dokumenty PDF

- Wymagany Microsoft Edge WebView2 Runtime.
- Brak osobnego narzędzia rączki w podglądzie PDF.

### Dokumenty Word

- Maksymalny rozmiar dokumentu źródłowego: 50 MiB.
- Maksymalny czas oczekiwania na zakończenie
  procesu konwersji: 60 sekund.
- Wymagany LibreOffice.
- Brak możliwości edytowania dokumentu.
- Brak gwarancji identycznego odwzorowania
  wszystkich dokumentów Microsoft Word.
- Wygląd dokumentu może zależeć od dostępnych czcionek.
- Odnośniki względne mogą nie działać po utworzeniu
  kopii roboczej dokumentu.
- Starszy format DOC wymaga dodatkowego potwierdzenia
  poprawności działania.
- Usuwanie plików tymczasowych może się nie powieść,
  jeśli pliki pozostają zablokowane przez system
  lub inny proces.

### Ogólne ograniczenia

- Brak obsługi arkuszy Excel.
- Brak obsługi prezentacji PowerPoint.
- Brak obsługi formatów ODT, ODS i ODP.
- Brak jednoczesnego podglądu dwóch dokumentów.
- Brak zakładek dokumentów.
- Brak wyszukiwania i filtrowania plików przez użytkownika.
- Obsługa dysków sieciowych wymaga dodatkowych testów.
- Brak osobnego interfejsu do wprowadzania ścieżek UNC.
- Brak instalatora aplikacji.
- Brak automatycznej instalacji wymaganych komponentów.

## 12. Plan dalszego rozwoju

### Etap 1 – rozszerzenie obsługiwanych formatów

- Obsługa arkuszy Microsoft Excel: XLS, XLSX, CSV.
- Wyświetlanie danych w postaci tabel.
- Przełączanie pomiędzy arkuszami.
- Obsługa prezentacji PowerPoint: PPT, PPTX.
- Obsługa formatów LibreOffice: ODT, ODS, ODP.
- Rozbudowa obsługiwanych formatów graficznych.

### Etap 2 – rozbudowa interfejsu użytkownika

- Obsługa zakładek dokumentów.
- Otwieranie kilku dokumentów.
- Jednoczesny podgląd dwóch dokumentów obok siebie.
- Możliwość porównywania dokumentów.
- Wyszukiwanie i filtrowanie plików.
- Sortowanie według wybranych kolumn.
- Ulubione katalogi.
- Historia ostatnio otwieranych dokumentów.
- Motywy kolorystyczne.
- Tryb pełnoekranowy.
- Obsługa przeciągania plików.
- Zapamiętywanie ustawień użytkownika.
- Własna ikona aplikacji.

### Etap 3 – dostosowanie do środowiska firmowego

- Rozbudowa obsługi dysków sieciowych.
- Obsługa bezpośrednich ścieżek UNC.
- Testy współpracy z serwerami firmowymi.
- Testy uprawnień dostępu do dokumentów.
- Obsługa utraty połączenia sieciowego.
- Testy jednoczesnej pracy wielu użytkowników.
- Testy otwierania dużych plików przez sieć.
- Dalsze testy bezpieczeństwa i wydajności.
- Dalsza weryfikacja blokowania makr.
- Weryfikacja mechanizmu usuwania plików tymczasowych.
- Przygotowanie instalatora aplikacji.
- Wykrywanie brakujących komponentów.
- Przygotowanie kompletnego pakietu licencyjnego.
- Aktualizacja dokumentacji technicznej.
- Przygotowanie aplikacji do wdrożenia firmowego.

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
| 0.08 | Obsługa Word DOC i DOCX, integracja LibreOffice oraz konwersja do PDF |

## 14. Planowane kolejne wersje

| Wersja | Planowany zakres |
|--------|------------------|
| 0.09 | Obsługa Excel XLS, XLSX, CSV |
| 0.10 | Obsługa PowerPoint PPT, PPTX |
| 0.11 | Obsługa formatów LibreOffice |
| 0.12 | Zakładki dokumentów |
| 0.13 | Jednoczesny podgląd dwóch dokumentów |
| 0.14 | Rozbudowa obsługi sieci firmowej |
| 0.15 | Wyszukiwanie i filtrowanie plików |

Numeracja i kolejność kolejnych wersji mogą
ulec zmianie podczas rozwoju projektu.

## 15. Status projektu

Projekt jest rozwijany etapami.

Wersja 0.07 została skompilowana, opublikowana
i przetestowana na komputerze deweloperskim.

W wersji 0.08 zaimplementowano mechanizm podglądu
dokumentów Microsoft Word za pomocą LibreOffice.

Potwierdzono poprawne wyświetlanie testowanych
dokumentów DOCX, w tym dokumentów wielostronicowych
zawierających tabele i formatowany tekst.

Aktualna wersja posiada cztery klasy przeglądarek
i zaimplementowaną obsługę 24 rozszerzeń plików.

Aktualna wersja jest przeznaczona do testowania,
prezentacji oraz konsultacji technicznych przed
dalszą rozbudową.

Nie jest jeszcze wersją zatwierdzoną do wdrożenia
produkcyjnego.