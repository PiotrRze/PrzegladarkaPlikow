using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using PrzegladarkaPlikow.Services;

namespace PrzegladarkaPlikow.Viewers
{
    // Klasa odpowiada za podgląd dokumentów Word.
    // Dziedziczy po klasie abstrakcyjnej FileViewer.
    public class WordViewer : FileViewer
    {
        // Obiekt odpowiedzialny za konwersję Worda do PDF.
        private readonly OfficeConverter officeConverter =
            new OfficeConverter();

        // Przeglądarka odpowiedzialna za wyświetlenie PDF.
        private PdfViewer? pdfViewer;

        // Obiekt przechowujący wynik konwersji
        // oraz informacje o plikach tymczasowych.
        private OfficeConverter.ConvertedDocument?
            convertedDocument;

        // Nadpisanie metody z klasy abstrakcyjnej FileViewer.
        public override async Task<FrameworkElement> OpenFileAsync(
            string filePath,
            CancellationToken cancellationToken = default)
        {
            // Zamknięcie poprzedniego dokumentu.
            CloseFile();

            // Sprawdzenie, czy operacja nie została anulowana.
            cancellationToken.ThrowIfCancellationRequested();

            // Lokalne obiekty używane podczas otwierania dokumentu.
            OfficeConverter.ConvertedDocument? document = null;
            PdfViewer? viewer = null;

            try
            {
                // Konwersja dokumentu Word do tymczasowego PDF.
                document = await officeConverter.ConvertToPdfAsync(
                    filePath,
                    cancellationToken);

                // Sprawdzenie anulowania po zakończeniu konwersji.
                cancellationToken.ThrowIfCancellationRequested();

                // Utworzenie niezależnej przeglądarki PDF.
                viewer = new PdfViewer();

                // Wykorzystanie istniejącego mechanizmu podglądu PDF.
                FrameworkElement preview =
                    await viewer.OpenFileAsync(
                        document.PdfPath,
                        cancellationToken);

                // Sprawdzenie, czy użytkownik nadal chce
                // wyświetlić ten dokument.
                cancellationToken.ThrowIfCancellationRequested();

                // Zachowanie obiektów na czas wyświetlania dokumentu.
                pdfViewer = viewer;
                convertedDocument = document;

                // Zapamiętanie ścieżki oryginalnego dokumentu Word,
                // a nie tymczasowego pliku PDF.
                CurrentFilePath = filePath;

                // Zwrócenie gotowej kontrolki podglądu.
                return preview;
            }
            catch
            {
                // W przypadku błędu zwalniamy zasoby
                // utworzone podczas otwierania dokumentu.
                try
                {
                    viewer?.CloseFile();
                }
                finally
                {
                    document?.Dispose();
                }

                // Przekazanie błędu do głównego okna aplikacji.
                throw;
            }
        }

        // Nadpisanie metody zamykającej dokument.
        public override void CloseFile()
        {
            try
            {
                // Najpierw zamykamy przeglądarkę PDF,
                // aby zwolnić używane przez nią zasoby.
                pdfViewer?.CloseFile();
            }
            finally
            {
                pdfViewer = null;

                try
                {
                    // Następnie usuwamy pliki tymczasowe.
                    convertedDocument?.Dispose();
                }
                finally
                {
                    convertedDocument = null;

                    // Wywołanie metody klasy bazowej.
                    // Usuwa zapamiętaną ścieżkę dokumentu.
                    base.CloseFile();
                }
            }
        }
    }
}