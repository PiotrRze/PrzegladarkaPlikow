// Udostępnienie podstawowych elementów WPF.
using System.Windows;

// Udostępnienie kontrolek, między innymi TextBox.
using System.Windows.Controls;

// Udostępnienie mechanizmów obsługi plików.
using System.IO;

// Udostępnienie mechanizmów kodowania tekstu.
using System.Text;

// Udostępnienie mechanizmów obsługi kolorów i czcionek.
using System.Windows.Media;

// Udostępnienie mechanizmu anulowania operacji.
using System.Threading;

// Udostępnienie mechanizmów pracy asynchronicznej.
using System.Threading.Tasks;

// Przestrzeń nazw przeznaczona dla przeglądarek plików.
namespace PrzegladarkaPlikow.Viewers
{
    // Klasa odpowiedzialna za otwieranie plików tekstowych.
    // Dziedziczy po abstrakcyjnej klasie FileViewer.
    public class TextViewer : FileViewer
    {
        // Maksymalny rozmiar pliku tekstowego
        // obsługiwany przez obecną wersję przeglądarki.
        // Wartość wynosi 2 MiB.
        private const long MaxFileSize = 2 * 1024 * 1024;

        // Nadpisanie metody abstrakcyjnej z klasy bazowej.
        // Metoda przygotowuje podgląd pliku tekstowego.
        public override async Task<FrameworkElement> OpenFileAsync(
            string filePath,
            CancellationToken cancellationToken = default)
        {
            // Wyczyszczenie informacji o poprzednim pliku.
            CloseFile();

            // Sprawdzenie, czy operacja nie została anulowana.
            cancellationToken.ThrowIfCancellationRequested();

            // Odczyt tekstu poza głównym wątkiem interfejsu.
            string content = await Task.Run(
                () => ReadTextAsync(filePath, cancellationToken),
                cancellationToken);

            // Ponowne sprawdzenie, czy użytkownik
            // nie anulował otwierania pliku.
            cancellationToken.ThrowIfCancellationRequested();

            // Utworzenie kontrolki wyświetlającej tekst.
            TextBox textBox = new TextBox();

            // Przekazanie odczytanej zawartości pliku.
            textBox.Text = content;

            // Zablokowanie możliwości edycji tekstu.
            textBox.IsReadOnly = true;

            // Obsługa tekstu wielowierszowego.
            textBox.AcceptsReturn = true;

            // Wyłączenie automatycznego zawijania tekstu.
            textBox.TextWrapping = TextWrapping.NoWrap;

            // Automatyczne wyświetlanie pasków przewijania.
            textBox.VerticalScrollBarVisibility =
                ScrollBarVisibility.Auto;

            textBox.HorizontalScrollBarVisibility =
                ScrollBarVisibility.Auto;

            // Ustawienie czcionki.
            textBox.FontFamily = new FontFamily("Consolas");

            // Ustawienie rozmiaru czcionki.
            textBox.FontSize = 14;

            // Ustawienie kolorystyki podglądu.
            textBox.Background = Brushes.White;
            textBox.Foreground = Brushes.Black;

            // Usunięcie obramowania kontrolki.
            textBox.BorderThickness = new Thickness(0);

            // Ustawienie wewnętrznego odstępu tekstu.
            textBox.Padding = new Thickness(10);

            // Zapamiętanie ścieżki otwartego pliku.
            // Właściwość pochodzi z klasy bazowej FileViewer.
            CurrentFilePath = filePath;

            // Zwrócenie gotowej kontrolki z podglądem.
            return textBox;
        }

        // Prywatna metoda odpowiedzialna za odczyt tekstu.
        private async Task<string> ReadTextAsync(
            string filePath,
            CancellationToken cancellationToken)
        {
            // Otwarcie pliku wyłącznie do odczytu.
            using FileStream stream = new FileStream(
                filePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                4096,
                useAsync: true);

            // Sprawdzenie rozmiaru pliku.
            // Chroni program przed wczytywaniem
            // bardzo dużych plików tekstowych do pamięci.
            if (stream.Length > MaxFileSize)
            {
                throw new IOException(
                    "Plik tekstowy jest zbyt duży do podglądu.");
            }

            // Utworzenie obiektu odczytującego tekst.
            // Domyślne kodowanie to UTF-8.
            // Włączono wykrywanie kodowania na podstawie BOM.
            using StreamReader reader = new StreamReader(
                stream,
                Encoding.UTF8,
                detectEncodingFromByteOrderMarks: true);

            // Asynchroniczny odczyt całej zawartości pliku.
            string content =
                await reader.ReadToEndAsync(cancellationToken);

            // Zwrócenie odczytanego tekstu.
            return content;
        }
    }
}