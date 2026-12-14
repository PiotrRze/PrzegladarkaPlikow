// Udostępnienie podstawowych elementów interfejsu WPF.
using System.Windows;

// Udostępnienie mechanizmu anulowania operacji.
using System.Threading;

// Udostępnienie mechanizmów pracy asynchronicznej.
using System.Threading.Tasks;

// Przestrzeń nazw przeznaczona dla interfejsów programu.
namespace PrzegladarkaPlikow.Interfaces
{
    // Interfejs określający wspólne wymagania
    // dla wszystkich przeglądarek plików.
    public interface IFileViewer
    {
        // Metoda odpowiedzialna za asynchroniczne
        // otwieranie pliku i przygotowanie jego podglądu.
        // Parametr filePath określa pełną ścieżkę do pliku.
        // Parametr cancellationToken umożliwia anulowanie operacji.
        // Metoda zwraca element interfejsu graficznego WPF.
        Task<FrameworkElement> OpenFileAsync(
            string filePath,
            CancellationToken cancellationToken = default);

        // Metoda odpowiedzialna za zamknięcie podglądu
        // oraz zwolnienie zasobów wykorzystywanych przez przeglądarkę.
        void CloseFile();
    }
}