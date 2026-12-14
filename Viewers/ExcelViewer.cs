using System;
using System.IO;
using System.Data;
using System.Text;
using System.Globalization;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Data;
using ExcelDataReader;
using PrzegladarkaPlikow.Services;

// Wskazanie typu VerticalAlignment z biblioteki WPF,
// aby uniknąć konfliktu nazw z ExcelDataReader.
using VerticalAlignment = System.Windows.VerticalAlignment;

namespace PrzegladarkaPlikow.Viewers
{
    // Klasa odpowiada za podgląd arkuszy kalkulacyjnych.
    // Dziedziczy po klasie abstrakcyjnej FileViewer.
    public class ExcelViewer : FileViewer
    {
        // Maksymalny rozmiar pliku: 50 MiB.
        private const long MaxFileSize = 50L * 1024 * 1024;

        // Limity podglądu chroniące przed nadmiernym
        // zużyciem pamięci przez duże arkusze.
        private const int MaxRows = 5000;
        private const int MaxColumns = 100;
        private const int MaxSheets = 20;
        private const int MaxTotalCells = 300000;

        // Minimalne i maksymalne powiększenie arkusza.
        private const double MinZoom = 0.5;
        private const double MaxZoom = 2.5;

        // Zmiana powiększenia o 10 punktów procentowych.
        private const double ZoomStep = 0.1;

        // Obiekt odpowiedzialny za konwersję Excel do PDF.
        private readonly OfficeConverter officeConverter =
            new OfficeConverter();

        // Akcja zamykająca aktualny podgląd
        // i zwalniająca wykorzystywane zasoby.
        private Action? closePreview;

        // Nadpisanie metody otwierającej dokument.
        public override async Task<FrameworkElement> OpenFileAsync(
            string filePath,
            CancellationToken cancellationToken = default)
        {
            // Zamknięcie poprzedniego dokumentu.
            CloseFile();

            cancellationToken.ThrowIfCancellationRequested();

            // Rejestracja starszych kodowań znaków.
            // Jest potrzebna między innymi dla plików XLS.
            Encoding.RegisterProvider(
                CodePagesEncodingProvider.Instance);

            // Odczyt danych w osobnym wątku,
            // aby nie blokować interfejsu użytkownika.
            WorkbookData workbook = await Task.Run(
                () => ReadWorkbook(filePath, cancellationToken),
                cancellationToken);

            cancellationToken.ThrowIfCancellationRequested();

            // Utworzenie graficznego podglądu arkuszy
            // oraz przełącznika podglądu wydruku.
            FrameworkElement preview =
                CreatePreview(workbook, filePath);

            // Zapamiętanie ścieżki otwartego dokumentu.
            CurrentFilePath = filePath;

            return preview;
        }

        // Nadpisanie metody zamykającej dokument.
        public override void CloseFile()
        {
            Action? cleanup = closePreview;

            closePreview = null;

            try
            {
                // Anulowanie konwersji oraz zwolnienie
                // zasobów podglądu wydruku.
                cleanup?.Invoke();
            }
            finally
            {
                // Wywołanie metody klasy bazowej.
                base.CloseFile();
            }
        }

        // Odczytuje zawartość skoroszytu lub pliku CSV.
        private static WorkbookData ReadWorkbook(
            string filePath,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Plik otwieramy wyłącznie do odczytu.
            using FileStream stream = new FileStream(
                filePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read);

            // Sprawdzenie rozmiaru dokumentu.
            if (stream.Length == 0)
            {
                throw new IOException(
                    "Plik arkusza jest pusty.");
            }

            if (stream.Length > MaxFileSize)
            {
                throw new IOException(
                    "Plik przekracza limit 50 MiB.");
            }

            // Pobranie rozszerzenia pliku.
            string extension = Path.GetExtension(filePath)
                .ToLowerInvariant();

            // Konfiguracja biblioteki ExcelDataReader.
            ExcelReaderConfiguration configuration =
                new ExcelReaderConfiguration
                {
                    // Domyślne kodowanie starszych polskich plików.
                    FallbackEncoding = Encoding.GetEncoding(1250),

                    // Możliwe separatory danych w plikach CSV.
                    AutodetectSeparators = new char[]
                    {
                        ';', ',', '\t', '|'
                    },

                    // Zachowanie spacji w danych CSV.
                    TrimWhiteSpace = false
                };

            // Wybór odpowiedniego sposobu odczytu.
            // ExcelDataReader odczytuje dane XLSM i XLSB
            // bez wykonywania kodu VBA.
            using IExcelDataReader reader = extension switch
            {
                ".csv" => ExcelReaderFactory.CreateCsvReader(
                    stream, configuration),

                ".xls" or ".xlsx" or ".xlsm" or ".xlsb" =>
                    ExcelReaderFactory.CreateReader(
                        stream, configuration),

                _ => throw new NotSupportedException(
                    "Nieobsługiwany format arkusza.")
            };

            // Obiekt przechowujący odczytane arkusze.
            WorkbookData workbook = new WorkbookData();

            // Łączna liczba wczytanych komórek.
            int totalCells = 0;

            // Każda iteracja obsługuje jeden arkusz.
            do
            {
                cancellationToken.ThrowIfCancellationRequested();

                // Kontrola liczby arkuszy i komórek.
                if (workbook.Sheets.Count >= MaxSheets ||
                    totalCells >= MaxTotalCells)
                {
                    workbook.IsLimited = true;
                    break;
                }

                // Pobranie nazwy arkusza.
                string sheetName = reader.Name;

                if (string.IsNullOrWhiteSpace(sheetName))
                {
                    sheetName = extension == ".csv"
                        ? "CSV"
                        : "Arkusz " + (workbook.Sheets.Count + 1);
                }

                // Określenie liczby wyświetlanych kolumn.
                int columnCount = Math.Min(
                    reader.FieldCount, MaxColumns);

                if (reader.FieldCount > MaxColumns)
                {
                    workbook.IsLimited = true;
                }

                // DataTable przechowuje dane tabelaryczne.
                DataTable table = new DataTable();

                // Pierwsza kolumna zawiera numer wiersza.
                table.Columns.Add("Nr", typeof(int));

                // Tworzenie kolumn A, B, C, ..., AA, AB itd.
                for (int column = 0;
                    column < columnCount;
                    column++)
                {
                    table.Columns.Add(
                        GetColumnName(column),
                        typeof(string));
                }

                int rowNumber = 0;

                // Odczytywanie kolejnych wierszy arkusza.
                while (reader.Read())
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    // Kontrola limitu wierszy i komórek.
                    int rowCost = Math.Max(1, columnCount);

                    if (rowNumber >= MaxRows ||
                        totalCells + rowCost > MaxTotalCells)
                    {
                        workbook.IsLimited = true;
                        break;
                    }

                    rowNumber++;

                    // Tablica przechowująca jeden wiersz.
                    // Dodatkowe miejsce jest przeznaczone
                    // na numer wiersza.
                    object[] values =
                        new object[columnCount + 1];

                    values[0] = rowNumber;

                    // Odczyt wartości poszczególnych komórek.
                    for (int column = 0;
                        column < columnCount;
                        column++)
                    {
                        object? value = reader.GetValue(column);

                        values[column + 1] =
                            FormatCellValue(value);
                    }

                    // Dodanie kompletnego wiersza do tabeli.
                    table.Rows.Add(values);

                    totalCells += rowCost;
                }

                // Zachowanie odczytanego arkusza.
                workbook.Sheets.Add(
                    new SheetData(sheetName, table));

                cancellationToken.ThrowIfCancellationRequested();

                // Przejście do kolejnego arkusza.
            } while (reader.NextResult());

            return workbook;
        }

        // Zamienia wartość komórki na tekst.
        private static string FormatCellValue(object? value)
        {
            // Puste komórki pozostają puste.
            if (value == null || value == DBNull.Value)
            {
                return string.Empty;
            }

            // Wykorzystanie ustawień regionalnych systemu.
            // W polskim systemie liczby mogą być wyświetlane
            // z przecinkiem dziesiętnym.
            return Convert.ToString(
                value,
                CultureInfo.CurrentCulture)
                ?? string.Empty;
        }

        // Zamienia indeks kolumny na oznaczenie Excela.
        // Przykłady:
        // 0 = A, 1 = B, 25 = Z, 26 = AA.
        private static string GetColumnName(int index)
        {
            string result = string.Empty;

            index++;

            while (index > 0)
            {
                index--;

                char letter = (char)('A' + index % 26);

                result = letter + result;

                index /= 26;
            }

            return result;
        }

        // Tworzy główny interfejs z możliwością
        // przełączania arkusza i podglądu wydruku.
        private FrameworkElement CreatePreview(
            WorkbookData workbook,
            string filePath)
        {
            // Główny kontener obu trybów podglądu.
            DockPanel container = new DockPanel
            {
                Background = Brushes.White,
                LastChildFill = true
            };

            // Pasek wyboru trybu wyświetlania.
            WrapPanel modeToolbar = new WrapPanel
            {
                Background = new SolidColorBrush(
                    Color.FromRgb(38, 52, 73)),

                Orientation = Orientation.Horizontal
            };

            // Przycisk zwykłego podglądu arkusza.
            Button sheetButton = CreateToolbarButton(
                "Arkusz",
                "Wyświetl dane w postaci tabeli");

            // Przycisk podglądu wydruku.
            Button printButton = CreateToolbarButton(
                "Podgląd wydruku",
                "Wyświetl dokument z formatowaniem");

            modeToolbar.Children.Add(sheetButton);
            modeToolbar.Children.Add(printButton);

            // Pobranie rozszerzenia dokumentu.
            string extension = Path.GetExtension(filePath)
                .ToLowerInvariant();

            // Podgląd wydruku obsługuje XLS i XLSX oraz testowo XLSM.
            // Dla plików CSV i XLSB pozostawiamy widok tabelaryczny.
            bool supportsPrintPreview =
                extension == ".xls" ||
                extension == ".xlsx" ||
                extension == ".xlsm";

            // Konwersja XLSM jest funkcją testową, ponieważ
            // skuteczność zabezpieczeń makr nie jest jeszcze potwierdzona.
            bool isExperimentalPrint = extension == ".xlsm";

            printButton.IsEnabled = supportsPrintPreview;

            if (!supportsPrintPreview)
            {
                printButton.ToolTip =
                    "Ten format obsługuje tylko widok tabelaryczny.";

                ToolTipService.SetShowOnDisabled(printButton, true);
            }

            // Krótka informacja o sposobie obsługi.
            TextBlock modeInformation = new TextBlock
            {
                Text = isExperimentalPrint
                    ? "XLSM – wydruk testowy"
                    : supportsPrintPreview
                        ? "Dwa tryby podglądu"
                        : "Widok tabelaryczny",

                Foreground = Brushes.White,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(10, 4, 8, 4),
                FontSize = 12
            };

            modeToolbar.Children.Add(modeInformation);

            DockPanel.SetDock(modeToolbar, Dock.Top);

            container.Children.Add(modeToolbar);

            // Tworzenie widoku tabelarycznego tylko jeden raz.
            // Dzięki temu zachowujemy stan arkuszy podczas
            // przełączania pomiędzy trybami.
            FrameworkElement sheetPreview =
                CreateWorkbookPreview(workbook);

            // Kontrolka przechowująca aktualny widok.
            ContentControl contentHost = new ContentControl
            {
                HorizontalContentAlignment =
                    System.Windows.HorizontalAlignment.Stretch,

                VerticalContentAlignment =
                    VerticalAlignment.Stretch,

                Content = sheetPreview
            };

            container.Children.Add(contentHost);

            // Obiekt aktualnie wyświetlanego PDF.
            PdfViewer? printViewer = null;

            // Wynik konwersji i informacje o plikach tymczasowych.
            OfficeConverter.ConvertedDocument?
                printDocument = null;

            // Mechanizm anulowania aktualnej konwersji.
            CancellationTokenSource? printRequest = null;

            // Informacja, czy dokument został zamknięty.
            bool isClosed = false;

            // Kolory przycisków aktywnego trybu.
            // Jasne tło i ciemny tekst zachowują czytelność
            // również przy standardowym efekcie najechania WPF.
            SolidColorBrush activeBrush =
                new SolidColorBrush(
                    Color.FromRgb(220, 245, 229));

            SolidColorBrush activeBorder =
                new SolidColorBrush(
                    Color.FromRgb(33, 115, 70));

            // Aktualizacja wyglądu przycisków.
            // Aktywnego przycisku nie wyłączamy, aby WPF
            // nie wyświetlał go jako wyszarzonego elementu.
            void SetActiveMode(bool printMode)
            {
                sheetButton.Background = printMode
                    ? Brushes.White
                    : activeBrush;

                printButton.Background = printMode
                    ? activeBrush
                    : Brushes.White;

                sheetButton.Foreground = Brushes.Black;
                printButton.Foreground = Brushes.Black;

                sheetButton.FontWeight = printMode
                    ? FontWeights.Normal : FontWeights.Bold;

                printButton.FontWeight = printMode
                    ? FontWeights.Bold : FontWeights.Normal;

                sheetButton.BorderBrush = printMode
                    ? Brushes.LightGray : activeBorder;

                printButton.BorderBrush = printMode
                    ? activeBorder : Brushes.LightGray;
            }

            // Anulowanie trwającej konwersji.
            void CancelPrintRequest()
            {
                CancellationTokenSource? request =
                    printRequest;

                // Najpierw usuwamy odwołanie do żądania.
                // Nieaktualna operacja nie zmieni już widoku.
                printRequest = null;

                // Źródło anulowania zostanie zwolnione
                // przez operację, która je utworzyła.
                request?.Cancel();
            }

            // Zwalnianie zasobów PDF i plików tymczasowych.
            void ReleasePrintPreview()
            {
                PdfViewer? viewer = printViewer;

                OfficeConverter.ConvertedDocument?
                    document = printDocument;

                printViewer = null;
                printDocument = null;

                ReleasePrintResources(viewer, document);
            }

            // Powrót do zwykłego podglądu arkusza.
            void ShowSheet()
            {
                // Ponowne kliknięcie aktywnego arkusza nic nie zmienia.
                if (isClosed || ReferenceEquals(contentHost.Content, sheetPreview))
                {
                    return;
                }

                // Anulowanie ewentualnej konwersji.
                CancelPrintRequest();

                // Przywrócenie istniejącego widoku tabeli.
                contentHost.Content = sheetPreview;

                // Zamknięcie PDF i zwolnienie jego zasobów.
                ReleasePrintPreview();

                SetActiveMode(false);
            }

            // Asynchroniczne otwieranie podglądu wydruku.
            async Task ShowPrintAsync()
            {
                // Kolejne kliknięcie nie uruchamia drugiej konwersji.
                if (isClosed ||
                    !supportsPrintPreview ||
                    printRequest != null ||
                    printViewer != null)
                {
                    return;
                }

                // Przed testową konwersją XLSM informujemy użytkownika,
                // że blokowanie makr nie zostało jeszcze zweryfikowane.
                // Komunikat nie jest zabezpieczeniem procesu LibreOffice.
                if (isExperimentalPrint)
                {
                    MessageBoxResult answer = MessageBox.Show(
                        "Podgląd wydruku XLSM jest funkcją testową.\n\n"
                        + "Skuteczność blokowania makr w LibreOffice "
                        + "nie została jeszcze potwierdzona.\n\n"
                        + "Kontynuuj tylko na zaufanym, nieszkodliwym "
                        + "dokumencie testowym.\n\n"
                        + "Czy przygotować podgląd wydruku?",
                        "Testowy podgląd XLSM",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning,
                        MessageBoxResult.No);

                    if (answer != MessageBoxResult.Yes || isClosed)
                    {
                        return;
                    }
                }

                // Tworzenie niezależnego żądania konwersji.
                CancellationTokenSource request =
                    new CancellationTokenSource();

                printRequest = request;

                // Lokalne obiekty używane podczas konwersji.
                OfficeConverter.ConvertedDocument?
                    document = null;

                PdfViewer? viewer = null;

                // Sprawdzenie, czy operacja jest nadal aktualna.
                bool IsCurrentRequest()
                {
                    return !isClosed &&
                        ReferenceEquals(printRequest, request) &&
                        !request.IsCancellationRequested;
                }

                try
                {
                    // Aktualizacja wyglądu interfejsu.
                    SetActiveMode(true);

                    // Informacja podczas konwersji.
                    contentHost.Content = CreateMessage(
                        "Przygotowywanie podglądu wydruku...\n"
                        + "Możesz wrócić do widoku arkusza.",
                        Brushes.DimGray);

                    // Konwersja dokumentu Excel do PDF.
                    document =
                        await officeConverter.ConvertToPdfAsync(
                            filePath,
                            request.Token);

                    // Sprawdzenie aktualności żądania.
                    if (!IsCurrentRequest())
                    {
                        return;
                    }

                    // Wykorzystanie istniejącej przeglądarki PDF.
                    viewer = new PdfViewer();

                    FrameworkElement pdfPreview =
                        await viewer.OpenFileAsync(
                            document.PdfPath,
                            request.Token);

                    if (!IsCurrentRequest())
                    {
                        return;
                    }

                    // Wyświetlenie gotowego podglądu.
                    contentHost.Content = pdfPreview;

                    // Przeniesienie odpowiedzialności za zasoby
                    // do aktualnego podglądu dokumentu.
                    printViewer = viewer;
                    printDocument = document;

                    // Obiekty nie zostaną już zwolnione
                    // w bloku finally tej operacji.
                    viewer = null;
                    document = null;
                }
                catch (OperationCanceledException)
                {
                    // Anulowanie jest normalnym zachowaniem,
                    // np. po wybraniu innego dokumentu.
                    if (IsCurrentRequest())
                    {
                        contentHost.Content = CreateMessage(
                            "Konwersja została anulowana.",
                            Brushes.DimGray);
                    }
                }
                catch (Exception exception)
                {
                    // Komunikat wyświetlamy tylko wtedy,
                    // gdy użytkownik nadal oczekuje na wynik.
                    if (IsCurrentRequest())
                    {
                        contentHost.Content = CreateMessage(
                            "Nie udało się przygotować "
                            + "podglądu wydruku.\n\n"
                            + exception.Message
                            + "\n\nMożesz wrócić do arkusza "
                            + "lub ponowić próbę.",
                            Brushes.DarkRed);
                    }
                }
                finally
                {
                    // Zwalnianie zasobów nieukończonej
                    // lub anulowanej konwersji.
                    ReleasePrintResources(viewer, document);

                    if (ReferenceEquals(printRequest, request))
                    {
                        printRequest = null;
                    }

                    request.Dispose();
                }
            }

            // Obsługa przycisku widoku arkusza.
            sheetButton.Click += (sender, args) =>
            {
                ShowSheet();
            };

            // Obsługa przycisku podglądu wydruku.
            printButton.Click += async (sender, args) =>
            {
                await ShowPrintAsync();
            };

            // Akcja wykonywana przez CloseFile().
            closePreview = () =>
            {
                isClosed = true;

                try
                {
                    // Anulowanie aktualnej konwersji.
                    CancelPrintRequest();
                }
                finally
                {
                    // Usunięcie podglądu z interfejsu.
                    contentHost.Content = null;

                    // Zamknięcie PDF i usunięcie plików
                    // tymczasowych w miarę możliwości.
                    ReleasePrintPreview();
                }
            };

            // Domyślnie wyświetlamy zwykły arkusz.
            SetActiveMode(false);

            return container;
        }

        // Zwalnia zasoby podglądu wydruku.
        // Najpierw zamykamy przeglądarkę PDF,
        // a dopiero później usuwamy pliki tymczasowe.
        private static void ReleasePrintResources(
            PdfViewer? viewer,
            OfficeConverter.ConvertedDocument? document)
        {
            try
            {
                viewer?.CloseFile();
            }
            catch (Exception exception)
            {
                // Błąd zwalniania zasobów nie powinien
                // powodować zamknięcia całej aplikacji.
                System.Diagnostics.Debug.WriteLine(
                    exception.Message);
            }

            try
            {
                document?.Dispose();
            }
            catch (Exception exception)
            {
                System.Diagnostics.Debug.WriteLine(
                    exception.Message);
            }
        }

        // Tworzy komunikat informacyjny lub komunikat błędu.
        private static FrameworkElement CreateMessage(
            string message,
            Brush foreground)
        {
            Grid container = new Grid
            {
                Background = Brushes.White
            };

            TextBlock text = new TextBlock
            {
                Text = message,

                Foreground = foreground,
                FontSize = 15,

                TextWrapping = TextWrapping.Wrap,
                TextAlignment = TextAlignment.Center,

                HorizontalAlignment =
                    System.Windows.HorizontalAlignment.Center,

                VerticalAlignment =
                    VerticalAlignment.Center,

                Margin = new Thickness(20)
            };

            container.Children.Add(text);

            return container;
        }

        // Tworzy główny interfejs podglądu skoroszytu.
        private static FrameworkElement CreateWorkbookPreview(
            WorkbookData workbook)
        {
            DockPanel container = new DockPanel
            {
                Background = Brushes.White,
                LastChildFill = true
            };

            // Informacja wyświetlana nad arkuszem.
            TextBlock information = new TextBlock
            {
                Text = "Arkusze: " + workbook.Sheets.Count
                    + " | Tryb tylko do odczytu",

                Foreground = Brushes.White,

                Background = new SolidColorBrush(
                    Color.FromRgb(33, 115, 70)),

                Padding = new Thickness(10),
                TextWrapping = TextWrapping.Wrap,
                FontSize = 13
            };

            // Komunikat o ograniczonym zakresie podglądu.
            if (workbook.IsLimited)
            {
                information.Text +=
                    "\nPodgląd ograniczony — nie wczytano "
                    + "wszystkich danych.";
            }

            DockPanel.SetDock(information, Dock.Top);

            container.Children.Add(information);

            // Zakładki pozwalające przełączać arkusze.
            TabControl tabs = new TabControl
            {
                TabStripPlacement = Dock.Bottom,
                Background = Brushes.White,
                BorderThickness = new Thickness(0)
            };

            // Tworzenie osobnej zakładki dla każdego arkusza.
            foreach (SheetData sheet in workbook.Sheets)
            {
                TabItem tab = new TabItem
                {
                    Header = sheet.Name,
                    Content = CreateSheetPreview(sheet)
                };

                tabs.Items.Add(tab);
            }

            // Automatyczne wybranie pierwszego arkusza.
            if (tabs.Items.Count > 0)
            {
                tabs.SelectedIndex = 0;
            }

            container.Children.Add(tabs);

            return container;
        }

        // Tworzy podgląd pojedynczego arkusza.
        private static FrameworkElement CreateSheetPreview(
            SheetData sheet)
        {
            DockPanel panel = new DockPanel
            {
                LastChildFill = true,
                ClipToBounds = true
            };

            // Informacja o liczbie wyświetlanych danych.
            TextBlock details = new TextBlock
            {
                Text = "Wiersze: " + sheet.Table.Rows.Count
                    + " | Kolumny: "
                    + (sheet.Table.Columns.Count - 1),

                Background = Brushes.WhiteSmoke,
                Foreground = Brushes.Black,
                Padding = new Thickness(8),
                FontSize = 12
            };

            DockPanel.SetDock(details, Dock.Top);

            panel.Children.Add(details);

            // Aktualne powiększenie danego arkusza.
            // Każda zakładka posiada własną wartość zoomu.
            double zoom = 1.0;

            // Transformacja odpowiedzialna za zmianę
            // rzeczywistej skali wyświetlanego arkusza.
            ScaleTransform scaleTransform =
                new ScaleTransform(1.0, 1.0);

            // DataGrid jest kontrolką WPF przeznaczoną
            // do wyświetlania danych w postaci tabeli.
            DataGrid dataGrid = new DataGrid
            {
                // Automatyczne tworzenie kolumn.
                AutoGenerateColumns = true,

                // Uniemożliwienie edytowania danych.
                IsReadOnly = true,
                CanUserAddRows = false,
                CanUserDeleteRows = false,

                // Możliwość zmiany szerokości kolumn.
                CanUserResizeColumns = true,
                CanUserReorderColumns = false,

                // Zachowanie oryginalnej kolejności wierszy.
                CanUserSortColumns = false,

                // Zaznaczanie pojedynczych i wielu komórek.
                SelectionUnit = DataGridSelectionUnit.Cell,
                SelectionMode = DataGridSelectionMode.Extended,

                // Kopiowanie zaznaczonych danych.
                ClipboardCopyMode =
                    DataGridClipboardCopyMode.ExcludeHeader,

                // Wyświetlanie nagłówków kolumn.
                HeadersVisibility =
                    DataGridHeadersVisibility.Column,

                // Linie siatki pomiędzy komórkami.
                GridLinesVisibility =
                    DataGridGridLinesVisibility.All,

                HorizontalGridLinesBrush = Brushes.LightGray,
                VerticalGridLinesBrush = Brushes.LightGray,

                Background = Brushes.White,
                RowBackground = Brushes.White,
                AlternatingRowBackground = Brushes.WhiteSmoke,

                Foreground = Brushes.Black,
                FontSize = 13,

                // Automatyczne dopasowanie szerokości kolumn.
                ColumnWidth = DataGridLength.Auto,

                MinColumnWidth = 45,
                MaxColumnWidth = 450,

                RowHeight = 25,

                // Wirtualizacja ogranicza liczbę
                // jednocześnie tworzonych kontrolek.
                EnableRowVirtualization = true,
                EnableColumnVirtualization = true,

                BorderThickness = new Thickness(0),

                // Powiększenie obejmuje tekst, komórki
                // i nagłówki, a nie tylko samą czcionkę.
                LayoutTransform = scaleTransform
            };

            // Styl wyświetlania tekstu w komórkach.
            Style cellTextStyle = new Style(
                typeof(TextBlock),
                DataGridTextColumn.DefaultElementStyle);

            // Jeżeli tekst nie mieści się w komórce,
            // na jego końcu pojawią się trzy kropki.
            cellTextStyle.Setters.Add(
                new Setter(
                    TextBlock.TextTrimmingProperty,
                    TextTrimming.CharacterEllipsis));

            cellTextStyle.Setters.Add(
                new Setter(
                    TextBlock.VerticalAlignmentProperty,
                    VerticalAlignment.Center));

            // Podpowiedź pobiera tekst bezpośrednio
            // z kontrolki wyświetlającej daną komórkę.
            Binding tooltipBinding = new Binding("Text")
            {
                RelativeSource = new RelativeSource(
                    RelativeSourceMode.Self)
            };

            cellTextStyle.Setters.Add(
                new Setter(
                    FrameworkElement.ToolTipProperty,
                    tooltipBinding));

            // Podpowiedź może pozostawać widoczna przez 30 sekund.
            cellTextStyle.Setters.Add(
                new Setter(
                    ToolTipService.ShowDurationProperty,
                    30000));

            // Konfiguracja automatycznie tworzonych kolumn.
            dataGrid.AutoGeneratingColumn += (sender, args) =>
            {
                if (args.Column is DataGridTextColumn textColumn)
                {
                    // Przypisanie stylu komórki.
                    textColumn.ElementStyle = cellTextStyle;
                }

                if (args.PropertyName == "Nr")
                {
                    // Kolumna numerów wierszy jest węższa
                    // i posiada stałą szerokość.
                    args.Column.Width = new DataGridLength(55);
                    args.Column.CanUserResize = false;
                }
                else
                {
                    // Pozostałe kolumny dopasowują się
                    // do wyświetlanej zawartości.
                    args.Column.Width = DataGridLength.Auto;
                }
            };

            // Zablokowanie pierwszej kolumny
            // po wygenerowaniu wszystkich kolumn.
            dataGrid.AutoGeneratedColumns += (sender, args) =>
            {
                dataGrid.FrozenColumnCount =
                    dataGrid.Columns.Count > 0 ? 1 : 0;
            };

            // Podłączenie danych po skonfigurowaniu zdarzeń.
            dataGrid.ItemsSource = sheet.Table.DefaultView;

            // Włączenie pasków przewijania.
            ScrollViewer.SetHorizontalScrollBarVisibility(
                dataGrid, ScrollBarVisibility.Auto);

            ScrollViewer.SetVerticalScrollBarVisibility(
                dataGrid, ScrollBarVisibility.Auto);

            // Pasek narzędzi powiększania.
            WrapPanel toolbar = new WrapPanel
            {
                Background = new SolidColorBrush(
                    Color.FromRgb(232, 240, 235)),

                Margin = new Thickness(0),
                Orientation = Orientation.Horizontal
            };

            // Informacja o aktualnej wartości powiększenia.
            TextBlock zoomLabel = new TextBlock
            {
                Text = "100%",
                Foreground = Brushes.Black,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 8, 0),
                MinWidth = 45,
                TextAlignment = TextAlignment.Center
            };

            // Przycisk zmniejszania powiększenia.
            Button zoomOutButton = CreateToolbarButton(
                "−", "Pomniejsz arkusz");

            // Przycisk zwiększania powiększenia.
            Button zoomInButton = CreateToolbarButton(
                "+", "Powiększ arkusz");

            // Przycisk przywracający skalę początkową.
            Button resetZoomButton = CreateToolbarButton(
                "100%", "Przywróć powiększenie 100%");

            // Lokalna metoda aktualizująca powiększenie.
            void ChangeZoom(double newZoom)
            {
                // Ograniczenie powiększenia do zakresu 50–250%.
                zoom = Math.Clamp(
                    newZoom,
                    MinZoom,
                    MaxZoom);

                // Zaokrąglenie wartości powiększenia.
                zoom = Math.Round(zoom, 2);

                // Zmiana skali całej kontrolki DataGrid.
                scaleTransform.ScaleX = zoom;
                scaleTransform.ScaleY = zoom;

                // Aktualizacja wartości procentowej.
                zoomLabel.Text =
                    Math.Round(zoom * 100) + "%";

                // Blokowanie przycisków po osiągnięciu limitu.
                zoomOutButton.IsEnabled = zoom > MinZoom;
                zoomInButton.IsEnabled = zoom < MaxZoom;
            }

            // Obsługa kliknięcia przycisku pomniejszania.
            zoomOutButton.Click += (sender, args) =>
            {
                ChangeZoom(zoom - ZoomStep);
            };

            // Obsługa kliknięcia przycisku powiększania.
            zoomInButton.Click += (sender, args) =>
            {
                ChangeZoom(zoom + ZoomStep);
            };

            // Przywrócenie początkowej skali.
            resetZoomButton.Click += (sender, args) =>
            {
                ChangeZoom(1.0);
            };

            // Obsługa rolki myszy.
            // Zwykła rolka przewija arkusz.
            // Ctrl + rolka zmienia jego powiększenie.
            dataGrid.PreviewMouseWheel += (sender, args) =>
            {
                if ((Keyboard.Modifiers &
                    ModifierKeys.Control) == ModifierKeys.Control)
                {
                    // Uwzględnienie kierunku i wielkości
                    // ruchu rolki myszy.
                    double wheelSteps = args.Delta / 120.0;

                    ChangeZoom(
                        zoom + wheelSteps * ZoomStep);

                    // Zatrzymanie standardowego przewijania,
                    // gdy użytkownik zmienia powiększenie.
                    args.Handled = true;
                }
            };

            // Dodanie przycisków do paska narzędzi.
            toolbar.Children.Add(zoomOutButton);
            toolbar.Children.Add(zoomLabel);
            toolbar.Children.Add(zoomInButton);
            toolbar.Children.Add(resetZoomButton);

            // Krótka instrukcja dla użytkownika.
            toolbar.Children.Add(new TextBlock
            {
                Text = "Ctrl + rolka: zoom",

                Foreground = Brushes.DimGray,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(10, 4, 8, 4),
                FontSize = 12
            });

            // Umieszczenie paska narzędzi nad tabelą.
            DockPanel.SetDock(toolbar, Dock.Top);

            panel.Children.Add(toolbar);

            // Tabela zajmuje pozostałą część panelu.
            panel.Children.Add(dataGrid);

            return panel;
        }

        // Tworzy przycisk paska narzędzi.
        // Wspólna metoda pozwala uniknąć powielania kodu.
        private static Button CreateToolbarButton(
            string content,
            string tooltip)
        {
            return new Button
            {
                Content = content,
                ToolTip = tooltip,

                MinWidth = 34,
                Height = 28,

                Padding = new Thickness(8, 2, 8, 2),
                Margin = new Thickness(4),

                Background = Brushes.White,
                Foreground = Brushes.Black,

                BorderBrush = Brushes.LightGray,
                BorderThickness = new Thickness(1),

                Cursor = Cursors.Hand,
                FontSize = 13
            };
        }

        // Prywatna klasa przechowująca dane całego skoroszytu.
        private sealed class WorkbookData
        {
            // Lista odczytanych arkuszy.
            public List<SheetData> Sheets { get; } =
                new List<SheetData>();

            // Informacja o przekroczeniu limitów podglądu.
            public bool IsLimited { get; set; }
        }

        // Prywatna klasa reprezentująca pojedynczy arkusz.
        private sealed class SheetData
        {
            // Nazwa arkusza.
            public string Name { get; }

            // Dane przechowywane w tabeli.
            public DataTable Table { get; }

            // Konstruktor klasy.
            public SheetData(string name, DataTable table)
            {
                Name = name;
                Table = table;
            }
        }
    }
}
