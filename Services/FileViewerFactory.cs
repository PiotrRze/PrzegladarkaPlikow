// Udostępnienie mechanizmów obsługi ścieżek plików.
using System.IO;

// Udostępnienie naszych własnych interfejsów.
using PrzegladarkaPlikow.Interfaces;

// Udostępnienie klas odpowiedzialnych za podgląd plików.
using PrzegladarkaPlikow.Viewers;

// Przestrzeń nazw przeznaczona dla usług programu.
namespace PrzegladarkaPlikow.Services
{
    // Klasa odpowiedzialna za tworzenie odpowiedniej
    // przeglądarki na podstawie rozszerzenia pliku.
    public class FileViewerFactory
    {
        // Metoda tworząca obiekt odpowiedniej przeglądarki.
        // Zwracanym typem jest interfejs IFileViewer.
        // Znak ? oznacza możliwość zwrócenia wartości null,
        // gdy rozszerzenie pliku nie jest obsługiwane.
        public IFileViewer? CreateViewer(string filePath)
        {
            // Pobranie rozszerzenia z pełnej ścieżki pliku.
            string extension = Path.GetExtension(filePath);

            // Zamiana rozszerzenia na małe litery.
            // Dzięki temu TXT i txt będą traktowane jednakowo.
            extension = extension.ToLowerInvariant();

            // Wybór odpowiedniej przeglądarki
            // na podstawie rozszerzenia pliku.
            switch (extension)
            {
                // ==========================================
                // OBSŁUGA PLIKÓW TEKSTOWYCH
                // ==========================================

                // Pliki tekstowe.
                case ".txt":
                case ".log":
                case ".ini":
                case ".md":

                // Pliki zawierające kod źródłowy.
                // Będą wyświetlane jako zwykły tekst.
                case ".cs":
                case ".sql":
                case ".html":
                case ".css":
                case ".js":
                case ".json":
                case ".xml":
                case ".xaml":
                case ".py":

                    // Utworzenie obiektu klasy TextViewer.
                    // Obiekt zostaje zwrócony jako IFileViewer.
                    return new TextViewer();

                // ==========================================
                // OBSŁUGA PLIKÓW GRAFICZNYCH
                // ==========================================

                // Zdjęcia w formacie JPEG.
                case ".jpg":
                case ".jpeg":

                // Obrazy w formacie PNG.
                case ".png":

                // Obrazy bitmapowe.
                case ".bmp":

                // Obrazy GIF.
                // Obecnie wyświetlamy pierwszą klatkę.
                case ".gif":

                // Obrazy TIFF.
                // Obecnie wyświetlamy pierwszą stronę.
                case ".tif":
                case ".tiff":

                // Pliki zawierające ikony.
                case ".ico":

                    // Utworzenie obiektu klasy ImageViewer.
                    // Obiekt zostaje zwrócony jako IFileViewer.
                    return new ImageViewer();

                // ==========================================
                // NOWA CZĘŚĆ - OBSŁUGA DOKUMENTÓW PDF
                // ==========================================

                // Dokumenty w formacie PDF.
                case ".pdf":

                    // Utworzenie obiektu klasy PdfViewer.
                    // Obiekt zostaje zwrócony jako IFileViewer.
                    return new PdfViewer();

                // ==========================================
                // POZOSTAŁE FORMATY PLIKÓW
                // ==========================================

                default:

                    // Brak odpowiedniej przeglądarki.
                    // Kolejne formaty dodamy w przyszłości.
                    return null;
            }
        }
    }
}