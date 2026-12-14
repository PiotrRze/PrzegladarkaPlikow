// Udostępnienie podstawowych klas platformy .NET,
// między innymi typu DateTime.
using System;

// Przestrzeń nazw przeznaczona dla modeli danych.
namespace PrzegladarkaPlikow.Models
{
    // Klasa reprezentująca informacje o pojedynczym pliku.
    public class FileInformation
    {
        // Prywatne pole przechowujące nazwę pliku.
        private readonly string name;

        // Prywatne pole przechowujące pełną ścieżkę do pliku.
        private readonly string fullPath;

        // Prywatne pole przechowujące rozszerzenie pliku.
        private readonly string extension;

        // Prywatne pole przechowujące rozmiar pliku w bajtach.
        private readonly long size;

        // Prywatne pole przechowujące datę ostatniej modyfikacji.
        private readonly DateTime lastModified;

        // Konstruktor klasy FileInformation.
        // Przyjmuje informacje potrzebne do utworzenia obiektu.
        public FileInformation(
            string name,
            string fullPath,
            string extension,
            long size,
            DateTime lastModified)
        {
            // Przypisanie wartości parametrów do pól obiektu.
            this.name = name;
            this.fullPath = fullPath;
            this.extension = extension;
            this.size = size;
            this.lastModified = lastModified;
        }

        // Właściwość umożliwiająca odczyt nazwy pliku.
        public string Name
        {
            get { return name; }
        }

        // Właściwość umożliwiająca odczyt pełnej ścieżki.
        public string FullPath
        {
            get { return fullPath; }
        }

        // Właściwość umożliwiająca odczyt rozszerzenia pliku.
        public string Extension
        {
            get { return extension; }
        }

        // Właściwość umożliwiająca odczyt rozmiaru w bajtach.
        public long Size
        {
            get { return size; }
        }

        // Właściwość umożliwiająca odczyt daty modyfikacji.
        public DateTime LastModified
        {
            get { return lastModified; }
        }

        // NOWA WŁAŚCIWOŚĆ.
        // Zwraca rozmiar pliku w czytelnej postaci.
        public string SizeDisplay
        {
            get
            {
                return FormatSize(size);
            }
        }

        // NOWA WŁAŚCIWOŚĆ.
        // Zwraca rodzaj pliku na podstawie rozszerzenia.
        public string FileKind
        {
            get
            {
                return GetFileKind();
            }
        }

        // Prywatna metoda odpowiedzialna za przeliczanie
        // rozmiaru pliku na odpowiednią jednostkę.
        private string FormatSize(long bytes)
        {
            // Rozmiar mniejszy niż 1 KB.
            if (bytes < 1000)
            {
                return bytes + " B";
            }

            // Rozmiar mniejszy niż 1 MB.
            if (bytes < 1000000)
            {
                return (bytes / 1000.0).ToString("0.##") + " KB";
            }

            // Rozmiar mniejszy niż 1 GB.
            if (bytes < 1000000000)
            {
                return (bytes / 1000000.0).ToString("0.##") + " MB";
            }

            // Rozmiar mniejszy niż 1 TB.
            if (bytes < 1000000000000L)
            {
                return (bytes / 1000000000.0).ToString("0.##") + " GB";
            }

            // Rozmiar równy lub większy niż 1 TB.
            return (bytes / 1000000000000.0).ToString("0.##") + " TB";
        }

        // Prywatna metoda rozpoznająca kategorię pliku.
        private string GetFileKind()
        {
            // Zamiana rozszerzenia na małe litery.
            // Dzięki temu PDF i pdf będą traktowane jednakowo.
            string fileExtension = extension.ToLowerInvariant();

            // Rozpoznawanie rodzaju pliku.
            switch (fileExtension)
            {
                // Dokumenty PDF.
                case ".pdf":
                    return "PDF";

                // Dokumenty Microsoft Word.
                case ".doc":
                case ".docx":
                case ".odt":
                case ".rtf":
                    return "Word";

                // Arkusze kalkulacyjne.
                // XLSM – skoroszyt Excel z obsługą makr.
                // XLSB – skoroszyt Excel w formacie binarnym.
                // Rozpoznanie kategorii nie powoduje wykonywania makr.
                case ".xls":
                case ".xlsx":
                case ".xlsm":
                case ".xlsb":
                case ".csv":
                case ".ods":
                    return "Excel";

                // Prezentacje.
                case ".ppt":
                case ".pptx":
                case ".odp":
                    return "Presentation";

                // Pliki graficzne.
                case ".jpg":
                case ".jpeg":
                case ".png":
                case ".bmp":
                case ".gif":
                case ".tif":
                case ".tiff":
                case ".webp":
                case ".ico":
                case ".svg":
                    return "Image";

                // Pliki tekstowe.
                case ".txt":
                case ".log":
                case ".ini":
                case ".md":
                    return "Text";

                // Pliki programistyczne.
                case ".cs":
                case ".sql":
                case ".html":
                case ".css":
                case ".js":
                case ".json":
                case ".xml":
                case ".xaml":
                case ".py":
                    return "Code";

                // Archiwa.
                case ".zip":
                case ".rar":
                case ".7z":
                case ".tar":
                case ".gz":
                    return "Archive";

                // Pliki dźwiękowe.
                case ".mp3":
                case ".wav":
                case ".flac":
                case ".ogg":
                case ".m4a":
                    return "Audio";

                // Pliki wideo.
                case ".mp4":
                case ".avi":
                case ".mkv":
                case ".mov":
                case ".wmv":
                    return "Video";

                // Pliki wykonywalne i instalacyjne.
                case ".exe":
                case ".msi":
                case ".bat":
                case ".cmd":
                    return "Executable";

                // Biblioteki systemowe.
                case ".dll":
                case ".sys":
                    return "System";

                // Pozostałe nierozpoznane rozszerzenia.
                default:
                    return "Other";
            }
        }
    }
}