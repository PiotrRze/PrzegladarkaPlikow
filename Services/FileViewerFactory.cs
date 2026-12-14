using System.IO;
using PrzegladarkaPlikow.Interfaces;
using PrzegladarkaPlikow.Viewers;

namespace PrzegladarkaPlikow.Services
{
    // Klasa fabryki odpowiada za tworzenie odpowiedniej
    // przeglądarki na podstawie rozszerzenia pliku.
    public class FileViewerFactory
    {
        // Metoda zwraca obiekt implementujący interfejs
        // IFileViewer lub null, gdy format nie jest obsługiwany.
        public IFileViewer? CreateViewer(string filePath)
        {
            // Pobranie rozszerzenia pliku i zamiana
            // wszystkich liter na małe.
            string extension = Path.GetExtension(filePath)
                .ToLowerInvariant();

            // Wybór odpowiedniej klasy przeglądarki.
            return extension switch
            {
                // Pliki tekstowe i programistyczne.
                ".txt" or
                ".log" or
                ".ini" or
                ".md" or
                ".cs" or
                ".sql" or
                ".html" or
                ".css" or
                ".js" or
                ".json" or
                ".xml" or
                ".xaml" or
                ".py" => new TextViewer(),

                // Pliki graficzne.
                ".jpg" or
                ".jpeg" or
                ".png" or
                ".bmp" or
                ".gif" or
                ".tif" or
                ".tiff" or
                ".ico" => new ImageViewer(),

                // Dokumenty PDF.
                ".pdf" => new PdfViewer(),

                // Dokumenty Microsoft Word.
                // Obsługa poprzez LibreOffice i PdfViewer.
                ".doc" or
                ".docx" => new WordViewer(),

                // Arkusze Microsoft Excel oraz pliki CSV.
                // XLSM i XLSB odczytujemy bez wykonywania makr.
                ".xls" or
                ".xlsx" or
                ".xlsm" or
                ".xlsb" or
                ".csv" => new ExcelViewer(),

                // Nieobsługiwane rozszerzenia.
                // Fabryka nie tworzy obiektu przeglądarki.
                _ => null
            };
        }
    }
}